using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using Dapper;
using System.Text.Json;
using System.Globalization;

namespace ZaidimuPortalasMVC.Controllers;

public partial class GamesController
{
    private static string? RawText(JsonElement x, string name) =>
        x.ValueKind == JsonValueKind.Object &&
        x.TryGetProperty(name, out var v) &&
        v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;

    private static IEnumerable<JsonElement> RawArray(
        JsonElement x, string name) =>
        x.ValueKind == JsonValueKind.Object &&
        x.TryGetProperty(name, out var v) &&
        v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().ToArray()
            : Array.Empty<JsonElement>();

    private static string Limit(string? s) =>
        string.IsNullOrWhiteSpace(s)
            ? "-"
            : s.Length <= 255 ? s : s[..255];

    private static List<string> Names(JsonElement g, string field)
    {
        var names = RawArray(g, field)
            .Select(x => Limit(RawText(x, "name")))
            .Where(x => x != "-")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (names.Count == 0)
            names.Add("-");

        return names;
    }

    private static bool HasPc(JsonElement game)
    {
        return RawArray(game, "platforms")
            .Concat(RawArray(game, "parent_platforms"))
            .Any(wrapper =>
                wrapper.TryGetProperty("platform", out var p) &&
                (string.Equals(RawText(p, "name"), "PC", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(RawText(p, "slug"), "pc", StringComparison.OrdinalIgnoreCase)))
            || RawArray(game, "platforms").Any(wrapper =>
                wrapper.TryGetProperty("platform", out var p) &&
                p.TryGetProperty("id", out var id) &&
                id.ValueKind == JsonValueKind.Number &&
                id.TryGetInt32(out var value) && value == 4);
    }

    private static int EnsurePc(System.Data.IDbConnection c, System.Data.IDbTransaction tx)
    {
        var pcId = c.QueryFirstOrDefault<int>(
            "SELECT id_Platforma FROM Platformos WHERE pavadinimas='PC' ORDER BY id_Platforma LIMIT 1", transaction: tx);
        if (pcId != 0) return pcId;
        c.Execute(@"INSERT INTO Platformos (pavadinimas, gamintojas, isleidimoData)
                    VALUES ('PC', '-', '1981-08-12')", transaction: tx);
        return c.QuerySingle<int>("SELECT LAST_INSERT_ID()", transaction: tx);
    }

    [Authorize(Roles = "administratorius"), HttpPost]
    public async Task<IActionResult> ImportRawg(
        [FromServices] IHttpClientFactory factory,
        [FromServices] IConfiguration config,
        [FromServices] PortalDb database,
        CancellationToken ct = default)
    {
        var key = config["Rawg:ApiKey"];

        if (string.IsNullOrWhiteSpace(key) ||
            key == "IRASYK_SAVO_RAWG_RAKTA")
        {
            TempData["Error"] = "Nustatykite RAWG API raktą.";
            return RedirectToAction(nameof(Sync));
        }

        const int target = 150;
        const int pageSize = 20;

        int checkedCount = 0;
        int added = 0;
        int skipped = 0;
        int updated = 0;
        int failed = 0;

        var addedNames = new List<string>();
        var updatedNames = new List<string>();

        string? error = null;

        using var client = factory.CreateClient("rawg");
        var k = Uri.EscapeDataString(key);

        try
        {
            // Papildomas tik platformų katalogas, ne esamų žaidimų ryšiai.
            using (var connection = database.Open())
            using (var transaction = connection.BeginTransaction())
            {
                EnsurePc(connection, transaction);
                transaction.Commit();
            }

            for (int page = 1; checkedCount < target; page++)
            {
                using var list = JsonDocument.Parse(
                    await client.GetStringAsync(
                        $"games?key={k}&page_size={pageSize}&page={page}",
                        ct));

                var items = RawArray(list.RootElement, "results")
                    .ToArray();

                if (items.Length == 0)
                    break;

                foreach (var item in items)
                {
                    if (checkedCount >= target)
                        break;

                    checkedCount++;

                    Console.WriteLine(
                        $"RAWG: {checkedCount}/{target}");

                    ct.ThrowIfCancellationRequested();

                    if (!item.TryGetProperty("id", out var rid) ||
                        !rid.TryGetInt32(out var rawId))
                    {
                        skipped++;
                        continue;
                    }

                    try
                    {
                        using var detail = JsonDocument.Parse(
                            await client.GetStringAsync(
                                $"games/{rawId}?key={k}", ct));

                        var g = detail.RootElement;

                        var rawName = RawText(g, "name");

                        if (string.IsNullOrWhiteSpace(rawName))
                            rawName = RawText(item, "name");

                        var name = Limit(rawName);

                        if (name == "-" ||
                            !DateTime.TryParseExact(
                                RawText(g, "released") ??
                                RawText(item, "released"),
                                "yyyy-MM-dd",
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.None,
                                out var released))
                        {
                            skipped++;
                            continue;
                        }

                        var pub = Names(g, "publishers")[0];
                        var devs = Names(g, "developers");
                        var genres = Names(g, "genres");

                        using var c = database.Open();
                        using var tx = c.BeginTransaction();

                        var id = c.QueryFirstOrDefault<int>(
                            @"SELECT id_Zaidimas
                              FROM Zaidimai
                              WHERE pavadinimas=@name
                              AND isleidimoData=@released
                              FOR UPDATE",
                            new { name, released }, tx);

                        // Jei redaktorius pervadino žaidimą, ieškoma pagal
                        // nepakitusį viršelį ir išleidimo datą.
                        var sourceCover = Limit(RawText(g, "background_image") ??
                                                RawText(item, "background_image"));
                        if (id == 0 && sourceCover != "-")
                        {
                            var matches = c.Query<int>(
                                @"SELECT id_Zaidimas FROM Zaidimai
                                  WHERE virselioURL=@sourceCover
                                    AND isleidimoData=@released FOR UPDATE",
                                new { sourceCover, released }, tx).ToList();
                            if (matches.Count == 1)
                                id = matches[0];
                        }

                        bool existing = id != 0;

                        var publisher = c.QueryFirstOrDefault<int>(
                            @"SELECT id_Leidejas
                              FROM Leidejai
                              WHERE pavadinimas=@pub",
                            new { pub }, tx);

                        if (publisher == 0)
                        {
                            c.Execute(
                                @"INSERT INTO Leidejai(pavadinimas)
                                  VALUES(@pub)",
                                new { pub }, tx);

                            publisher = c.QuerySingle<int>(
                                "SELECT LAST_INSERT_ID()",
                                transaction: tx);
                        }

                        var description = Limit(
                            RawText(g, "description_raw"));

                        var cover = sourceCover;

                        var website = Limit(
                            RawText(g, "website"));

                        var age = g.TryGetProperty(
                            "esrb_rating", out var rating)
                            ? Limit(RawText(rating, "name"))
                            : "-";

                        if (existing)
                        {
                            c.Execute(@"UPDATE Zaidimai SET
                                pavadinimas=@name, aprasymas=@description,
                                isleidimoData=@released, amziausReitingas=@age,
                                virselioURL=@cover, atnaujinimoData=CURDATE(),
                                oficialiSvetaine=@website,
                                fk_Leidejasid_Leidejas=@publisher
                                WHERE id_Zaidimas=@id",
                                new
                                {
                                    id,
                                    name,
                                    description,
                                    released,
                                    age,
                                    cover,
                                    website,
                                    publisher
                                }, tx);
                            c.Execute("DELETE FROM ZaidimoZanrai WHERE fk_Zaidimasid_Zaidimas=@id", new { id }, tx);
                            c.Execute("DELETE FROM ZaidimoKurejai WHERE fk_Zaidimasid_Zaidimas=@id", new { id }, tx);
                        }
                        else
                        {
                            c.Execute(
                                @"INSERT INTO Zaidimai
                                (
                                    pavadinimas,
                                    aprasymas,
                                    isleidimoData,
                                    amziausReitingas,
                                    virselioURL,
                                    atnaujinimoData,
                                    oficialiSvetaine,
                                    zaidejuSkaicius,
                                    fk_Leidejasid_Leidejas
                                )
                                VALUES
                                (
                                    @name,
                                    @description,
                                    @released,
                                    @age,
                                    @cover,
                                    CURDATE(),
                                    @website,
                                    0,
                                    @publisher
                                )",
                                new
                                {
                                    name,
                                    description,
                                    released,
                                    age,
                                    cover,
                                    website,
                                    publisher
                                }, tx);

                            id = c.QuerySingle<int>(
                                "SELECT LAST_INSERT_ID()",
                                transaction: tx);
                        }

                        var genreIds = new HashSet<int>();

                        foreach (var genre in genres)
                        {
                            var gid = c.QueryFirstOrDefault<int>(
                                @"SELECT id_Zanras FROM Zanrai
                                  WHERE pavadinimas=@genre",
                                new { genre }, tx);

                            if (gid == 0)
                            {
                                c.Execute(
                                    @"INSERT INTO Zanrai(pavadinimas)
                                      VALUES(@genre)",
                                    new { genre }, tx);

                                gid = c.QuerySingle<int>(
                                    "SELECT LAST_INSERT_ID()",
                                    transaction: tx);
                            }

                            if (genreIds.Add(gid))
                            {
                                c.Execute(
                                    @"INSERT INTO ZaidimoZanrai
                                    (
                                        fk_Zaidimasid_Zaidimas,
                                        fk_Zanrasid_Zanras
                                    )
                                    VALUES(@id,@gid)",
                                    new { id, gid }, tx);
                            }
                        }

                        var developerIds = new HashSet<int>();

                        foreach (var dev in devs)
                        {
                            var did = c.QueryFirstOrDefault<int>(
                                @"SELECT id_Kurejas FROM Kurejai
                                  WHERE vardas=@dev AND pavarde=''",
                                new { dev }, tx);

                            if (did == 0)
                            {
                                c.Execute(
                                    @"INSERT INTO Kurejai(vardas,pavarde)
                                      VALUES(@dev,'')",
                                    new { dev }, tx);

                                did = c.QuerySingle<int>(
                                    "SELECT LAST_INSERT_ID()",
                                    transaction: tx);
                            }

                            if (developerIds.Add(did))
                            {
                                c.Execute(
                                    @"INSERT INTO ZaidimoKurejai
                                    (
                                        fk_Zaidimasid_Zaidimas,
                                        fk_Kurejasid_Kurejas
                                    )
                                    VALUES(@id,@did)",
                                    new { id, did }, tx);
                            }
                        }

                        var platforms =
                            new Dictionary<string, int?>(
                                StringComparer.OrdinalIgnoreCase);

                        foreach (var wrapper in RawArray(item, "platforms").Concat(RawArray(g, "platforms")))
                        {
                            if (!wrapper.TryGetProperty(
                                "platform", out var platform))
                                continue;

                            var pn = Limit(
                                RawText(platform, "name"));

                            if (pn == "-")
                                continue;

                            int? year =
                                platform.TryGetProperty(
                                    "year_start", out var yr)
                                && yr.ValueKind == JsonValueKind.Number
                                && yr.TryGetInt32(out int y)
                                && y >= 1900
                                && y <= 2100
                                    ? y : null;

                            if (pn.Equals("PC", StringComparison.OrdinalIgnoreCase) && !year.HasValue)
                                year = 1981;

                            if (!platforms.TryGetValue(pn, out var previousYear) || year.HasValue)
                                platforms[pn] = year;

                        }

                        if (HasPc(g) || HasPc(item))
                            platforms["PC"] = 1981;

                        // Pirma surenkami visi atpažinti platformų ID.
                        var platformIds = new HashSet<int>();

                        foreach (var (pn, year) in platforms)
                        {
                            var pid = pn.Equals("PC", StringComparison.OrdinalIgnoreCase)
                                ? EnsurePc(c, tx)
                                : c.QueryFirstOrDefault<int>(
                                    @"SELECT id_Platforma FROM Platformos
                                      WHERE pavadinimas=@pn",
                                    new { pn }, tx);

                            if (pid == 0)
                            {
                                DateTime? date = pn.ToLowerInvariant() switch
                                {
                                    "nintendo switch" => new DateTime(2017, 3, 3),
                                    "playstation 4" => new DateTime(2013, 11, 15),
                                    "playstation 5" => new DateTime(2020, 11, 12),
                                    "xbox one" => new DateTime(2013, 11, 22),
                                    "xbox series s/x" => new DateTime(2020, 11, 10),
                                    _ => year.HasValue ? new DateTime(year.Value, 1, 1) : null
                                };
                                if (!date.HasValue) continue;

                                c.Execute(
                                    @"INSERT INTO Platformos
                                    (
                                        pavadinimas,
                                        gamintojas,
                                        isleidimoData
                                    )
                                    VALUES(@pn,'-',@date)",
                                    new { pn, date }, tx);

                                pid = c.QuerySingle<int>(
                                    "SELECT LAST_INSERT_ID()",
                                    transaction: tx);
                            }

                            if (pid != 0) platformIds.Add(pid);
                        }

                        // Jei API nepateikė tinkamų platformų, seni ryšiai lieka.
                        if (platformIds.Count > 0)
                        {
                            if (existing && platformIds.Count == platforms.Count)
                                c.Execute("DELETE FROM ZaidimoPlatformos WHERE fk_Zaidimasid_Zaidimas=@id", new { id }, tx);
                            foreach (var pid in platformIds)
                                c.Execute(@"INSERT IGNORE INTO ZaidimoPlatformos
                                    (fk_Zaidimasid_Zaidimas, fk_Platformaid_Platforma)
                                    VALUES(@id,@pid)", new { id, pid }, tx);
                        }

                        tx.Commit();
                        if (existing)
                        {
                            updated++;
                            updatedNames.Add(name);
                        }
                        else
                        {
                            added++;
                            addedNames.Add(name);
                        }
                    }
                    catch (MySqlConnector.MySqlException ex)
                    {
                        failed++;

                        Console.WriteLine(
                            $"RAWG ID {rawId}: {ex.Message}");

                        error = "Kai kurių žaidimų įrašyti nepavyko.";
                    }
                    catch (HttpRequestException ex)
                        when (ex.StatusCode ==
                              System.Net.HttpStatusCode.NotFound)
                    {
                        skipped++;
                    }
                }

                if (!list.RootElement.TryGetProperty(
                        "next", out var next) ||
                    next.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(next.GetString()))
                    break;
            }
        }
        catch (MySqlConnector.MySqlException ex)
        {
            Console.WriteLine($"RAWG DB: {ex.Message}");
            error = "Nepavyko paruošti platformų katalogo.";
        }
        catch (HttpRequestException ex)
        {
            error = ex.StatusCode.HasValue
                ? $"RAWG užklausos klaida ({(int)ex.StatusCode.Value})."
                : "Nepavyko prisijungti prie RAWG API.";
        }
        catch (OperationCanceledException)
            when (!ct.IsCancellationRequested)
        {
            error = "RAWG užklausa viršijo laukimo laiką.";
        }
        catch (JsonException)
        {
            error = "RAWG pateikė netinkamus duomenis.";
        }

        if (error == null && added == 0 && updated == 0)
            error = "Naujų žaidimų duomenų nerasta.";

        ViewBag.Added = added;
        ViewBag.Skipped = skipped;
        ViewBag.Checked = checkedCount;
        ViewBag.Updated = updated;
        ViewBag.UpdatedNames = updatedNames;
        ViewBag.Failed = failed;
        ViewBag.AddedNames = addedNames;
        ViewBag.ImportError = error;

        return View("~/Views/GameSync/Result.cshtml");
    }
}