
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;

namespace ZaidimuPortalasMVC.Controllers;

public partial class GamesController(PortalDb db) : Controller
{
    [AllowAnonymous]
    public IActionResult Home()
    {
        var games = db.Games();

        var covers = games.Where(g =>
            Uri.TryCreate(g.VirselioUrl, UriKind.Absolute, out var url)
            && url.Scheme == "https").ToList();

        ViewBag.HeroGame = covers.Count == 0
            ? null
            : covers[Random.Shared.Next(covers.Count)];

        return View("~/Views/Home/Index.cshtml",
            games.Take(8).ToList());
    }

    public IActionResult Privacy()
        => View("~/Views/Home/Privacy.cshtml");

    public IActionResult Error()
        => View(new ErrorViewModel
        {
            RequestId = HttpContext.TraceIdentifier
        });

    [Authorize]
    public IActionResult Index()
    {
        return View(db.Games());
    }

    [Authorize]
    public IActionResult Details(int id)
    {
        var g = db.Games().Find(x => x.Id == id);

        if (g == null)
            return NotFound();

        ViewBag.Reviews = db.Query<Review>(
            PortalDb.ReviewSql +
            " WHERE a.fk_Zaidimasid_Zaidimas=@id AND a.busena<>'istrintas'",
            new { id });

        return View(g);
    }

    [Authorize(Roles = "redaktorius"), HttpGet]
    public IActionResult EditGame(int id)
    {
        ViewBag.Publishers = db.Query<string>(
            "SELECT pavadinimas FROM Leidejai ORDER BY pavadinimas");

        ViewBag.Developers = db.Query<string>(
            "SELECT TRIM(CONCAT(vardas,' ',pavarde)) FROM Kurejai ORDER BY vardas");

        ViewBag.Genres = db.Query<string>(
            "SELECT pavadinimas FROM Zanrai ORDER BY pavadinimas");

        ViewBag.Platforms = db.Query<string>(
            "SELECT pavadinimas FROM Platformos ORDER BY pavadinimas");

        var g = db.Games().Find(x => x.Id == id);

        return g == null ? NotFound() : View(g);
    }

    [Authorize(Roles = "redaktorius"), HttpPost]
    public IActionResult EditGame(
        Game updatedGame,
        string? Zanrai,
        string? Platformos)
    {
        var g = db.Games().Find(x => x.Id == updatedGame.Id);

        if (g == null)
            return NotFound();

        if (updatedGame.IsleidimoData == null ||
            string.IsNullOrWhiteSpace(updatedGame.Pavadinimas) ||
            updatedGame.Pavadinimas.Length > 255 ||
            updatedGame.Aprasymas?.Length > 255 ||
            string.IsNullOrWhiteSpace(updatedGame.AmziausReitingas) ||
            updatedGame.AmziausReitingas.Length > 255 ||
            updatedGame.VirselioUrl == null ||
            updatedGame.VirselioUrl.Length > 255 ||
            updatedGame.OficialiSvetaine?.Length > 255 ||
            updatedGame.ZaidejuSkaicius < 0)
        {
            TempData["Error"] = "Netinkami duomenys.";

            return RedirectToAction(nameof(EditGame),
                new { id = g.Id });
        }

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var pub = c.QueryFirstOrDefault<int>(
            "SELECT id_Leidejas FROM Leidejai WHERE pavadinimas=@name",
            new { name = updatedGame.Leidejas }, tx);

        var genres = (Zanrai ?? "")
            .Split(',', StringSplitOptions.TrimEntries |
                        StringSplitOptions.RemoveEmptyEntries)
            .Distinct()
            .ToArray();

        var platforms = (Platformos ?? "")
            .Split(',', StringSplitOptions.TrimEntries |
                        StringSplitOptions.RemoveEmptyEntries)
            .Distinct()
            .ToArray();

        var developers = (updatedGame.Kurejas ?? "")
            .Split(',', StringSplitOptions.TrimEntries |
                        StringSplitOptions.RemoveEmptyEntries)
            .Distinct()
            .ToArray();

        var gi = c.Query<int>(
            "SELECT id_Zanras FROM Zanrai WHERE pavadinimas IN @genres",
            new { genres }, tx).ToList();

        var pi = c.Query<int>(
            "SELECT id_Platforma FROM Platformos WHERE pavadinimas IN @platforms",
            new { platforms }, tx).ToList();

        var di = c.Query<int>(
            "SELECT id_Kurejas FROM Kurejai WHERE TRIM(CONCAT(vardas,' ',pavarde)) IN @developers",
            new { developers }, tx).ToList();

        if (pub == 0 ||
            gi.Count != genres.Length ||
            pi.Count != platforms.Length ||
            di.Count != developers.Length ||
            gi.Count == 0 ||
            pi.Count == 0 ||
            di.Count == 0)
        {
            TempData["Error"] =
                "Pasirinkite esamus kūrėjus, leidėją, žanrus ir platformas.";

            return RedirectToAction(nameof(EditGame),
                new { id = g.Id });
        }

        c.Execute(
            @"UPDATE Zaidimai SET
                pavadinimas=@Pavadinimas,
                aprasymas=@Aprasymas,
                isleidimoData=@IsleidimoData,
                amziausReitingas=@AmziausReitingas,
                fk_Leidejasid_Leidejas=@pub,
                atnaujinimoData=@AtnaujinimoData,
                virselioURL=@VirselioUrl,
                oficialiSvetaine=@OficialiSvetaine,
                zaidejuSkaicius=@ZaidejuSkaicius
              WHERE id_Zaidimas=@Id",
            new
            {
                updatedGame.Pavadinimas,
                updatedGame.Aprasymas,
                updatedGame.IsleidimoData,
                updatedGame.AmziausReitingas,
                updatedGame.AtnaujinimoData,
                updatedGame.VirselioUrl,
                updatedGame.OficialiSvetaine,
                updatedGame.ZaidejuSkaicius,
                pub,
                updatedGame.Id
            }, tx);

        foreach (var (table, col, ids) in new[]
        {
            ("ZaidimoZanrai", "fk_Zanrasid_Zanras", gi),
            ("ZaidimoPlatformos", "fk_Platformaid_Platforma", pi),
            ("ZaidimoKurejai", "fk_Kurejasid_Kurejas", di)
        })
        {
            c.Execute(
                $"DELETE FROM {table} WHERE fk_Zaidimasid_Zaidimas=@Id",
                g, tx);

            foreach (var x in ids)
            {
                c.Execute(
                    $"INSERT INTO {table}(fk_Zaidimasid_Zaidimas,{col}) VALUES(@Id,@x)",
                    new { g.Id, x }, tx);
            }
        }

        tx.Commit();

        TempData["Success"] =
            "Žaidimo informacija atnaujinta.";

        return RedirectToAction(nameof(Details),
            new { id = g.Id });
    }

    [Authorize]
    public IActionResult PersonalList()
    {
        var entries = db.Entries(User.AccountId());

        ViewBag.Entries = entries;

        return View("~/Views/PersonalList/Index.cshtml",
            db.Games()
                .Where(g => entries.Any(e => e.GameId == g.Id))
                .ToList());
    }

    [Authorize, HttpGet]
    public IActionResult EditPersonalEntry()
    {
        var entries = db.Entries(User.AccountId());

        ViewBag.Entries = entries;

        return View("~/Views/PersonalList/Edit.cshtml",
            db.Games()
                .Where(g => entries.Any(e => e.GameId == g.Id))
                .ToList());
    }

    [Authorize, HttpPost]
    public IActionResult EditPersonalEntry(int gameId, string status)
    {
        var uid = User.AccountId();

        if (!new[]
        {
            "zaidziamas",
            "pabaigtas",
            "pertrauka",
            "nebezaidziamas"
        }.Contains(status))
        {
            TempData["Error"] =
                "Pasirinkta netinkama žaidimo būsena.";

            return RedirectToAction(nameof(EditPersonalEntry));
        }

        if (!db.Entries(uid).Any(e => e.GameId == gameId))
        {
            TempData["Error"] =
                "Žaidimo įrašas asmeniniame sąraše nerastas.";

            return RedirectToAction(nameof(EditPersonalEntry));
        }

        db.Execute(
            @"UPDATE AsmeninioSarasoIrasai
              SET busena=@status
              WHERE fk_Naudotojasid_Naudotojas=@uid
              AND fk_Zaidimasid_Zaidimas=@gameId",
            new
            {
                uid,
                gameId,
                status
            });

        TempData["Success"] =
            "Žaidimo įrašas atnaujintas.";

        return RedirectToAction(nameof(EditPersonalEntry));
    }

    [Authorize, HttpPost]
    public IActionResult Add(int gameId)
    {
        if (!db.Games().Any(g => g.Id == gameId))
        {
            TempData["Error"] = "Žaidimas nerastas.";

            return RedirectToAction(nameof(Index));
        }

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var uid = User.AccountId();

        c.Query<int>(
            "SELECT id_Naudotojas FROM Naudotojai WHERE id_Naudotojas=@uid FOR UPDATE",
            new { uid }, tx);

        if (c.QueryFirstOrDefault<int>(
            @"SELECT COUNT(*) FROM AsmeninioSarasoIrasai
              WHERE fk_Naudotojasid_Naudotojas=@uid
              AND fk_Zaidimasid_Zaidimas=@gameId",
            new { uid, gameId }, tx) > 0)
        {
            TempData["Error"] =
                "Žaidimas jau yra asmeniniame sąraše.";

            tx.Commit();

            return RedirectToAction(nameof(Index));
        }

        c.Execute(
            @"INSERT INTO AsmeninioSarasoIrasai
            (
                pridejimoData,
                zaidimoLaikas,
                busena,
                fk_Naudotojasid_Naudotojas,
                fk_Zaidimasid_Zaidimas
            )
            VALUES(CURDATE(),0,'zaidziamas',@uid,@gameId)",
            new { uid, gameId }, tx);

        tx.Commit();

        TempData["Success"] =
            "Žaidimas pridėtas į asmeninį sąrašą.";

        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost]
    public IActionResult Remove(int gameId)
    {
        var uid = User.AccountId();

        if (!db.Entries(uid).Any(e => e.GameId == gameId))
        {
            TempData["Error"] =
                "Žaidimo įrašas asmeniniame sąraše nerastas.";

            return RedirectToAction(nameof(EditPersonalEntry));
        }

        db.Execute(
            @"DELETE FROM AsmeninioSarasoIrasai
              WHERE fk_Naudotojasid_Naudotojas=@uid
              AND fk_Zaidimasid_Zaidimas=@gameId",
            new
            {
                uid,
                gameId
            });

        TempData["Success"] =
            "Žaidimas pašalintas iš asmeninio sąrašo.";

        return RedirectToAction(nameof(EditPersonalEntry));
    }

    [Authorize(Roles = "administratorius")]
    public IActionResult Sync()
    {
        return View("~/Views/GameSync/Index.cshtml");
    }
}
