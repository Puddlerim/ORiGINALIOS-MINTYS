using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class ProfileController(PortalDb db) : Controller
{
    private User? Account()
    {
        return db.One<User>(
            PortalDb.UserSql +
            " WHERE id_Naudotojas=@id",
            new { id = User.AccountId() });
    }

    public IActionResult Index()
    {
        return View(Account());
    }

    [HttpGet]
    public IActionResult Edit()
    {
        return View(Account());
    }

    [HttpPost]
    public IActionResult Edit(
        string firstName,
        string? description,
        string? avatarUrl,
        bool isPublic)
    {
        if (string.IsNullOrWhiteSpace(firstName) ||
            firstName.Length > 255 ||
            description?.Length > 255 ||
            avatarUrl?.Length > 255 ||
            (!string.IsNullOrEmpty(avatarUrl) &&
                (!Uri.TryCreate(
                    avatarUrl, UriKind.Absolute, out var uri)
                    || uri.Scheme != "https")))
        {
            TempData["Error"] = "Netinkami duomenys.";

            return RedirectToAction(nameof(Edit));
        }

        db.Execute(
            @"UPDATE Naudotojai SET
                vardas=@firstName,
                paskyrosAprasymas=@description,
                paskyrosNuotraukosURL=@avatarUrl,
                matomumas=@isPublic
              WHERE id_Naudotojas=@id",
            new
            {
                firstName,
                description,
                avatarUrl,
                isPublic,
                id = User.AccountId()
            });

        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(
        string username, string password)
    {
        var a = db.One<User>(
            PortalDb.UserSql +
            " WHERE slapyvardis=@username OR elPastas=@username",
            new { username });

        if (a == null ||
            new Microsoft.AspNetCore.Identity
                .PasswordHasher<ZaidimuPortalasMVC.Models.User>()
                .VerifyHashedPassword(
                    a,
                    a.PasswordHash,
                    password ?? "")
                == Microsoft.AspNetCore.Identity
                    .PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(
                "", "Neteisingi prisijungimo duomenys.");

            return View();
        }

        var claims = new[]
        {
            new System.Security.Claims.Claim(
                System.Security.Claims.ClaimTypes.NameIdentifier,
                a.Id.ToString()),

            new System.Security.Claims.Claim(
                System.Security.Claims.ClaimTypes.Name,
                a.UserName),

            new System.Security.Claims.Claim(
                System.Security.Claims.ClaimTypes.Role,
                a.Role)
        };

        await Microsoft.AspNetCore.Authentication
            .AuthenticationHttpContextExtensions.SignInAsync(
                HttpContext,
                new System.Security.Claims.ClaimsPrincipal(
                    new System.Security.Claims.ClaimsIdentity(
                        claims, "Cookies")));

        db.Execute(
            @"UPDATE Naudotojai
              SET paskutinioPrisijungimoData=CURDATE()
              WHERE id_Naudotojas=@Id",
            a);

        // Prisijungus automatiškai generuojamos
        // ir sesijoje išsaugomos rekomendacijos.

        try
        {
            RecommendationsController.Generate(
                db,
                HttpContext.Session,
                a.Id);
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Rekomendacijų generavimo klaida: {ex.Message}");

            HttpContext.Session.Remove(
                $"recommendations:{a.Id}");
        }

        return RedirectToAction("Home", "Games");
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [AllowAnonymous, HttpPost]
    public IActionResult Register(
        string username,
        string firstName,
        string email,
        string password)
    {
        if (string.IsNullOrWhiteSpace(username) ||
            username.Length > 255 ||
            string.IsNullOrWhiteSpace(firstName) ||
            firstName.Length > 255 ||
            string.IsNullOrWhiteSpace(email) ||
            email.Length > 255 ||
            !new System.ComponentModel.DataAnnotations
                .EmailAddressAttribute().IsValid(email) ||
            password == null ||
            password.Length < 8 ||
            password.Length > 128)
        {
            ModelState.AddModelError(
                "",
                "Patikrinkite duomenis; slaptažodis 8–128 simbolių.");

            return View();
        }

        var hash = new Microsoft.AspNetCore.Identity
            .PasswordHasher<ZaidimuPortalasMVC.Models.User>()
            .HashPassword(
                new ZaidimuPortalasMVC.Models.User(),
                password);

        try
        {
            db.Execute(
                @"INSERT INTO Naudotojai
                (
                    registracijosData,
                    slapyvardis,
                    vardas,
                    elPastas,
                    slaptazodis,
                    matomumas,
                    role
                )
                VALUES
                (
                    CURDATE(),
                    @username,
                    @firstName,
                    @email,
                    @hash,
                    1,
                    'naudotojas'
                )",
                new
                {
                    username,
                    firstName,
                    email,
                    hash
                });
        }
        catch (MySqlConnector.MySqlException e)
            when (e.Number == 1062)
        {
            ModelState.AddModelError(
                "",
                "Slapyvardis arba el. paštas jau naudojamas.");

            return View();
        }

        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Remove(
            $"recommendations:{User.AccountId()}");

        await Microsoft.AspNetCore.Authentication
            .AuthenticationHttpContextExtensions
            .SignOutAsync(HttpContext);

        return RedirectToAction("Home", "Games");
    }

    [AllowAnonymous]
    public IActionResult Denied()
    {
        return StatusCode(403, "Neturite prieigos.");
    }

    [HttpGet]
    public IActionResult Settings()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ConfirmDelete()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string password)
    {
        var a = Account();

        if (a == null)
            return Challenge();

        if (new Microsoft.AspNetCore.Identity
            .PasswordHasher<ZaidimuPortalasMVC.Models.User>()
            .VerifyHashedPassword(
                a, a.PasswordHash, password ?? "")
            == Microsoft.AspNetCore.Identity
                .PasswordVerificationResult.Failed)
        {
            TempData["Error"] = "Neteisingas slaptažodis.";

            return RedirectToAction(nameof(ConfirmDelete));
        }

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var id = a.Id;

        c.Execute(
            @"DELETE FROM Skundas
              WHERE fk_Naudotojasid_Naudotojas=@id
              OR fk_Atsiliepimasid_Atsiliepimas IN
              (
                  SELECT id_Atsiliepimas
                  FROM Atsiliepimai
                  WHERE fk_Naudotojasid_Naudotojas=@id
              )",
            new { id }, tx);

        c.Execute(
            @"UPDATE Skundas
              SET fk_Administratoriusid_Naudotojas=NULL
              WHERE fk_Administratoriusid_Naudotojas=@id",
            new { id }, tx);

        foreach (var t in new[]
        {
            "Atsiliepimai",
            "AsmeninioSarasoIrasai",
            "SavaitinioZaidimoRezultatai"
        })
        {
            c.Execute(
                $"DELETE FROM {t} WHERE fk_Naudotojasid_Naudotojas=@id",
                new { id }, tx);
        }

        foreach (var t in new[]
        {
            "Draugystes",
            "DraugoKvietimas"
        })
        {
            c.Execute(
                $@"DELETE FROM {t}
                   WHERE fk_Naudotojasid_Naudotojas=@id
                   OR fk_Naudotojasid_Naudotojas1=@id",
                new { id }, tx);
        }

        c.Execute(
            "DELETE FROM Naudotojai WHERE id_Naudotojas=@id",
            new { id }, tx);

        tx.Commit();

        HttpContext.Session.Remove(
            $"recommendations:{id}");

        await Microsoft.AspNetCore.Authentication
            .AuthenticationHttpContextExtensions
            .SignOutAsync(HttpContext);

        return RedirectToAction("Home", "Games");
    }

    public IActionResult Users()
    {
        return RedirectToAction("Users", "Friends");
    }

    public IActionResult Details(int id)
    {
        return RedirectToAction(
            "Details", "Friends", new { id });
    }
}