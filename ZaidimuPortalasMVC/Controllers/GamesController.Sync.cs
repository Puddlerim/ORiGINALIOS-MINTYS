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
        int preserved = 0;
        int failed = 0;

        var addedNames = new List<string>();

        string? error = null;

        using var client = factory.CreateClient("rawg");
        var k = Uri.EscapeDataString(key);

        try
        {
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

                        if (id != 0)
                        {
                            tx.Commit();
                            preserved++;
                            continue;
                        }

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

                        var cover = Limit(
                            RawText(g, "background_image"));

                        var website = Limit(
                            RawText(g, "website"));

                        var age = g.TryGetProperty(
                            "esrb_rating", out var rating)
                            ? Limit(RawText(rating, "name"))
                            : "-";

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

                        foreach (var wrapper in RawArray(g, "platforms"))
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

                            platforms[pn] = year;
                        }

                        var platformIds = new HashSet<int>();

                        foreach (var (pn, year) in platforms)
                        {
                            var pid = c.QueryFirstOrDefault<int>(
                                @"SELECT id_Platforma FROM Platformos
                                  WHERE pavadinimas=@pn",
                                new { pn }, tx);

                            if (pid == 0 && year.HasValue)
                            {
                                var date = new DateTime(
                                    year.Value, 1, 1);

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

                            if (pid != 0 && platformIds.Add(pid))
                            {
                                c.Execute(
                                    @"INSERT INTO ZaidimoPlatformos
                                    (
                                        fk_Zaidimasid_Zaidimas,
                                        fk_Platformaid_Platforma
                                    )
                                    VALUES(@id,@pid)",
                                    new { id, pid }, tx);
                            }
                        }

                        tx.Commit();

                        added++;
                        addedNames.Add(name);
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

        if (error == null && added == 0)
            error = "Naujų žaidimų duomenų nerasta.";

        ViewBag.Added = added;
        ViewBag.Skipped = skipped;
        ViewBag.Checked = checkedCount;
        ViewBag.Protected = preserved;
        ViewBag.Failed = failed;
        ViewBag.AddedNames = addedNames;
        ViewBag.ImportError = error;

        return View("~/Views/GameSync/Result.cshtml");
    }
}