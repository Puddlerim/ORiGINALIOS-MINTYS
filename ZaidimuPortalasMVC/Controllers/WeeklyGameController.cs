using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class WeeklyGameController(
    PortalDb db,
    WeeklyGameSelection selection) : Controller
{
    private static string Normalize(string s)
    {
        return string.Concat(
            s.Where(c => !char.IsWhiteSpace(c))
        ).ToUpperInvariant();
    }

    private string HistoryKey(int id)
        => $"weekly:{User.AccountId()}:{id}";

    private List<WeeklyGuess> History(int id)
    {
        return System.Text.Json.JsonSerializer
            .Deserialize<List<WeeklyGuess>>(
                HttpContext.Session.GetString(HistoryKey(id))
                ?? "[]") ?? new();
    }

    private WeeklyGame? Current()
        => selection.Current();

    public IActionResult Index()
    {
        var w = Current();

        if (w == null)
            return View();

        var g = db.Games().Find(x => x.Id == w.GameId);

        ViewBag.Length = Normalize(
            g?.Pavadinimas ?? "").Length;

        ViewBag.History = History(w.Id);
        ViewBag.Genres = string.Join(", ", g?.Zanrai ?? new());
        ViewBag.Platforms = string.Join(", ", g?.Platformos ?? new());
        ViewBag.Hint = w.Hint;

        var r = db.One<WeeklyGameResult>(
            @"SELECT
                bandymuSkaicius AttemptCount,
                laimeta Won,
                uzbaigimoData CompletedAt
              FROM SavaitinioZaidimoRezultatai
              WHERE fk_SavaitinisZaidimasid_SavaitinisZaidimas=@wid
              AND fk_Naudotojasid_Naudotojas=@uid",
            new
            {
                wid = w.Id,
                uid = User.AccountId()
            });

        ViewBag.Attempts = r?.AttemptCount ?? 0;
        ViewBag.Done = r?.CompletedAt != null;
        ViewBag.Won = r?.Won == true;
        ViewBag.Available = true;

        if (r?.CompletedAt != null)
            ViewBag.Answer = g?.Pavadinimas;

        return View();
    }

    [HttpPost]
    public IActionResult Guess(string guess)
    {
        if (string.IsNullOrWhiteSpace(guess) ||
            guess.Length > 255)
            return BadRequest();

        var w = Current();

        if (w == null)
            return NotFound();

        var g = db.Games().Find(x => x.Id == w.GameId);

        if (g == null)
            return NotFound();

        var answer = Normalize(g.Pavadinimas);
        var text = Normalize(guess);

        if (text.Length != answer.Length)
        {
            TempData["Guess"] =
                $"Pavadinimą turi sudaryti {answer.Length} simboliai (be tarpų).";

            return RedirectToAction(nameof(Index));
        }

        var uid = User.AccountId();

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        c.Query<int>(
            @"SELECT id_Naudotojas
              FROM Naudotojai
              WHERE id_Naudotojas=@uid FOR UPDATE",
            new { uid }, tx);

        var r = c.QueryFirstOrDefault<WeeklyGameResult>(
            @"SELECT
                id_SavaitinioZaidimoRezultatas Id,
                bandymuSkaicius AttemptCount,
                uzbaigimoData CompletedAt
              FROM SavaitinioZaidimoRezultatai
              WHERE fk_SavaitinisZaidimasid_SavaitinisZaidimas=@wid
              AND fk_Naudotojasid_Naudotojas=@uid",
            new { wid = w.Id, uid }, tx);

        if (r?.CompletedAt != null)
            return RedirectToAction(nameof(Index));

        var attempts = (r?.AttemptCount ?? 0) + 1;
        var won = text == answer;

        DateTime? completed =
            won || attempts >= 6
                ? DateTime.Today
                : null;

        if (r == null)
        {
            c.Execute(
                @"INSERT INTO SavaitinioZaidimoRezultatai
                (
                    bandymuSkaicius,
                    laimeta,
                    uzbaigimoData,
                    fk_SavaitinisZaidimasid_SavaitinisZaidimas,
                    fk_Naudotojasid_Naudotojas
                )
                VALUES
                (
                    @attempts,
                    @won,
                    @completed,
                    @wid,
                    @uid
                )",
                new
                {
                    attempts,
                    won,
                    completed,
                    wid = w.Id,
                    uid
                }, tx);
        }
        else
        {
            c.Execute(
                @"UPDATE SavaitinioZaidimoRezultatai SET
                    bandymuSkaicius=@attempts,
                    laimeta=@won,
                    uzbaigimoData=@completed
                  WHERE id_SavaitinioZaidimoRezultatas=@Id",
                new
                {
                    attempts,
                    won,
                    completed,
                    r.Id
                }, tx);
        }

        tx.Commit();

        var statuses = Enumerable
            .Repeat("absent", answer.Length)
            .ToArray();

        var remaining = answer.ToCharArray();

        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == answer[i])
            {
                statuses[i] = "correct";
                remaining[i] = '\0';
            }
        }

        for (int i = 0; i < text.Length; i++)
        {
            if (statuses[i] == "correct")
                continue;

            int j = Array.IndexOf(remaining, text[i]);

            if (j >= 0)
            {
                statuses[i] = "present";
                remaining[j] = '\0';
            }
        }

        var history = History(w.Id);

        history.Add(new WeeklyGuess(text, statuses));

        HttpContext.Session.SetString(
            HistoryKey(w.Id),
            System.Text.Json.JsonSerializer.Serialize(history));

        TempData["Guess"] =
            won ? "Atspėjote!" : "Neteisingas spėjimas.";

        return RedirectToAction(nameof(Index));
    }
}