using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class FriendsController(PortalDb db) : Controller
{
    private List<FriendViewModel> Friends()
    {
        return db.Query<FriendViewModel>(
            @"SELECT
                u.id_Naudotojas Id,
                u.vardas DisplayName,
                u.slapyvardis Username
              FROM Draugystes d
              JOIN Naudotojai u
                ON u.id_Naudotojas=CASE
                    WHEN d.fk_Naudotojasid_Naudotojas=@uid
                    THEN d.fk_Naudotojasid_Naudotojas1
                    ELSE d.fk_Naudotojasid_Naudotojas
                END
              WHERE d.fk_Naudotojasid_Naudotojas=@uid
              OR d.fk_Naudotojasid_Naudotojas1=@uid",
            new { uid = User.AccountId() });
    }

    public IActionResult Index()
    {
        return View(Friends());
    }

    [HttpGet]
    public IActionResult Remove(int id)
    {
        var f = Friends().Find(x => x.Id == id);

        if (f == null)
            return NotFound();

        return View(new RemoveFriendViewModel
        {
            Id = id,
            DisplayName = f.DisplayName,
            Username = f.Username
        });
    }

    [HttpPost]
    public IActionResult Remove(
        int id,
        RemoveFriendViewModel model)
    {
        var f = Friends().Find(x => x.Id == id);

        if (f == null)
            return NotFound();

        var a = db.One<User>(
            PortalDb.UserSql +
            " WHERE id_Naudotojas=@uid",
            new { uid = User.AccountId() });

        if (a == null)
            return Challenge();

        var verification = new Microsoft.AspNetCore.Identity
            .PasswordHasher<User>()
            .VerifyHashedPassword(
                a,
                a.PasswordHash,
                model.Password ?? "");

        if (verification ==
            Microsoft.AspNetCore.Identity
                .PasswordVerificationResult.Failed)
        {
            ModelState.Clear();

            ModelState.AddModelError(
                "Password",
                "Neteisingas slaptažodis.");

            return View(new RemoveFriendViewModel
            {
                Id = id,
                DisplayName = f.DisplayName,
                Username = f.Username
            });
        }

        db.Execute(
            @"DELETE FROM Draugystes
              WHERE
              (
                fk_Naudotojasid_Naudotojas=@uid
                AND fk_Naudotojasid_Naudotojas1=@id
              )
              OR
              (
                fk_Naudotojasid_Naudotojas=@id
                AND fk_Naudotojasid_Naudotojas1=@uid
              )",
            new { uid = a.Id, id });

        TempData["Success"] =
            "Draugas pašalintas iš sąrašo.";

        return RedirectToAction(nameof(Index));
    }

    public IActionResult Users()
    {
        return View("~/Views/Profiles/Index.cshtml",
            db.Query<User>(
                PortalDb.UserSql +
                @" WHERE matomumas=1
                   AND id_Naudotojas<>@uid",
                new { uid = User.AccountId() }));
    }

    public IActionResult Details(int id)
    {
        var a = db.One<User>(
            PortalDb.UserSql +
            @" WHERE matomumas=1
               AND id_Naudotojas=@id",
            new { id });

        return a == null
            ? NotFound()
            : View("~/Views/Profiles/Details.cshtml", a);
    }

    [HttpPost]
    public IActionResult Invite(int id, string? message)
    {
        var uid = User.AccountId();

        if (id == uid || message?.Length > 255)
            return BadRequest();

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var locks = c.Query<int>(
            @"SELECT id_Naudotojas
              FROM Naudotojai
              WHERE id_Naudotojas IN (@uid,@id)
              ORDER BY id_Naudotojas
              FOR UPDATE",
            new { uid, id }, tx).ToList();

        if (locks.Count != 2)
            return NotFound();

        var args = new
        {
            uid,
            id,
            message = message ?? ""
        };

        var friends = c.QueryFirstOrDefault<int>(
            @"SELECT COUNT(*) FROM Draugystes
              WHERE
              (
                fk_Naudotojasid_Naudotojas=@uid
                AND fk_Naudotojasid_Naudotojas1=@id
              )
              OR
              (
                fk_Naudotojasid_Naudotojas=@id
                AND fk_Naudotojasid_Naudotojas1=@uid
              )",
            args, tx);

        var pending = c.QueryFirstOrDefault<int>(
            @"SELECT COUNT(*) FROM DraugoKvietimas
              WHERE busena='issiustas'
              AND
              (
                (
                    fk_Naudotojasid_Naudotojas=@uid
                    AND fk_Naudotojasid_Naudotojas1=@id
                )
                OR
                (
                    fk_Naudotojasid_Naudotojas=@id
                    AND fk_Naudotojasid_Naudotojas1=@uid
                )
              )",
            args, tx);

        if (friends + pending == 0)
        {
            c.Execute(
                @"INSERT INTO DraugoKvietimas
                (
                    zinute,
                    issiuntimoData,
                    busena,
                    fk_Naudotojasid_Naudotojas,
                    fk_Naudotojasid_Naudotojas1
                )
                VALUES
                (
                    @message,
                    CURDATE(),
                    'issiustas',
                    @id,
                    @uid
                )",
                args, tx);
        }

        tx.Commit();

        if (friends + pending == 0)
        {
            TempData["Success"] =
                "Kvietimas draugauti išsiųstas.";
        }
        else
        {
            TempData["Error"] =
                "Kvietimas arba draugystė jau egzistuoja.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public IActionResult Notifications()
    {
        return View("~/Views/Home/Notifications.cshtml",
            db.Query<InvitationRow>(
                @"SELECT
                    k.id_DraugoKvietimas Id,
                    u.slapyvardis Username,
                    k.zinute Message
                  FROM DraugoKvietimas k
                  JOIN Naudotojai u
                    ON u.id_Naudotojas=
                       k.fk_Naudotojasid_Naudotojas1
                  WHERE k.fk_Naudotojasid_Naudotojas=@uid
                  AND k.busena='issiustas'",
                new { uid = User.AccountId() }));
    }

    [HttpPost]
    public IActionResult Respond(int id, bool accept)
    {
        var uid = User.AccountId();

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var sender = c.QueryFirstOrDefault<int>(
            @"SELECT fk_Naudotojasid_Naudotojas1
              FROM DraugoKvietimas
              WHERE id_DraugoKvietimas=@id
              AND fk_Naudotojasid_Naudotojas=@uid
              AND busena='issiustas'
              FOR UPDATE",
            new { id, uid }, tx);

        if (sender == 0)
            return NotFound();

        c.Execute(
            @"UPDATE DraugoKvietimas
              SET busena=@status,
                  atsakymoData=CURDATE()
              WHERE id_DraugoKvietimas=@id",
            new
            {
                id,
                status = accept
                    ? "patvirtintas"
                    : "atmestas"
            }, tx);

        if (accept)
        {
            c.Execute(
                @"INSERT INTO Draugystes
                (
                    sukurimoData,
                    fk_Naudotojasid_Naudotojas,
                    fk_Naudotojasid_Naudotojas1
                )
                SELECT CURDATE(),@uid,@sender
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM Draugystes
                    WHERE
                    (
                        fk_Naudotojasid_Naudotojas=@uid
                        AND fk_Naudotojasid_Naudotojas1=@sender
                    )
                    OR
                    (
                        fk_Naudotojasid_Naudotojas=@sender
                        AND fk_Naudotojasid_Naudotojas1=@uid
                    )
                )",
                new { uid, sender }, tx);
        }

        tx.Commit();

        TempData["Success"] = accept
            ? "Kvietimas draugauti priimtas."
            : "Kvietimas draugauti atmestas.";

        return RedirectToAction(nameof(Notifications));
    }

    // Panašių naudotojų atrankos rezultatas.

    public class SimilarAccount
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public double Similarity { get; set; }

        public List<string> Games { get; set; } = new();
        public List<string> Genres { get; set; } = new();
        public List<string> Developers { get; set; } = new();

        public string Level => Similarity switch
        {
            >= 80 => "Labai aukštas panašumas",
            >= 60 => "Aukštas panašumas",
            >= 40 => "Vidutinis panašumas",
            >= 20 => "Žemas panašumas",
            _ => "Labai žemas panašumas"
        };

        public string Color => Similarity switch
        {
            >= 80 => "#22A06B",
            >= 60 => "#84B547",
            >= 40 => "#D4AA32",
            >= 20 => "#DF873D",
            _ => "#CF5555"
        };
    }

    private static HashSet<string> Known(
        IEnumerable<string> values)
    {
        return values
            .Where(x => !string.IsNullOrWhiteSpace(x)
                        && x.Trim() != "-")
            .Select(x => x.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public IActionResult SimilarUsers()
    {
        var uid = User.AccountId();

        var games = db.Games();

        var mine = db.Entries(uid)
            .Select(e => e.GameId)
            .ToHashSet();

        var results = new List<SimilarAccount>();

        // Tikrinamas asmeninis sąrašas.

        if (mine.Count == 0)
        {
            ViewBag.Message =
                "Panašių naudotojų paieškai reikalingi " +
                "asmeninio žaidimų sąrašo duomenys.";

            return View(results);
        }

        var myGames = games
            .Where(g => mine.Contains(g.Id))
            .ToList();

        var myGenres = Known(
            myGames.SelectMany(g => g.Zanrai));

        var myDevelopers = Known(
            myGames.SelectMany(g => g.KurejuPavadinimai));

        if (myGenres.Count == 0)
        {
            ViewBag.Message =
                "Nepakanka duomenų naudotojų " +
                "panašumui apskaičiuoti.";

            return View(results);
        }

        // Gaunamos tik viešos kitų naudotojų paskyros.

        var accounts = db.Query<User>(
            PortalDb.UserSql +
            @" WHERE matomumas=1
               AND id_Naudotojas<>@uid",
            new { uid });

        foreach (var account in accounts)
        {
            var theirs = db.Entries(account.Id)
                .Select(e => e.GameId)
                .ToHashSet();

            var otherGames = games
                .Where(g => theirs.Contains(g.Id))
                .ToList();

            var otherGenres = Known(
                otherGames.SelectMany(g => g.Zanrai));

            // Jaccard panašumo koeficientas.

            var intersection = myGenres
                .Intersect(
                    otherGenres,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

            var union = myGenres
                .Union(
                    otherGenres,
                    StringComparer.OrdinalIgnoreCase)
                .Count();

            double score = union == 0
                ? 0
                : 100.0 * intersection.Count / union;

            if (score <= 0)
                continue;

            var otherDevelopers = Known(
                otherGames.SelectMany(g =>
                    g.KurejuPavadinimai));

            results.Add(new SimilarAccount
            {
                Id = account.Id,
                Username = account.UserName,
                FirstName = account.FirstName,
                AvatarUrl = account.AvatarUrl,
                Similarity = score,

                Games = myGames
                    .Where(g => theirs.Contains(g.Id))
                    .Select(g => g.Pavadinimas)
                    .OrderBy(x => x)
                    .Take(3)
                    .ToList(),

                Genres = intersection
                    .OrderBy(x => x)
                    .Take(3)
                    .ToList(),

                Developers = myDevelopers
                    .Intersect(
                        otherDevelopers,
                        StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x)
                    .Take(3)
                    .ToList()
            });
        }

        if (results.Count == 0)
            ViewBag.Message = "Panašių naudotojų nerasta.";

        return View(results
            .OrderByDescending(x => x.Similarity)
            .ThenBy(x => x.Username)
            .ToList());
    }
}