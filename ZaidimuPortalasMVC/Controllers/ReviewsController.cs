using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class ReviewsController(PortalDb db) : Controller
{
    [HttpGet]
    public IActionResult CreateReview(int id)
    {
        var g = db.Games().Find(x => x.Id == id);

        if (g == null)
            return NotFound();

        return View(
            "~/Views/Games/CreateReview.cshtml",
            new Review
            {
                GameId = id,
                GameName = g.Pavadinimas
            });
    }

    [HttpPost]
    public IActionResult CreateReview(Review review)
    {
        var g = db.Games().Find(
            x => x.Id == review.GameId);

        if (g == null)
            return NotFound();

        review.GameName = g.Pavadinimas;

        if (!Valid(review))
        {
            return View(
                "~/Views/Games/CreateReview.cshtml",
                review);
        }

        db.Execute(
            @"INSERT INTO Atsiliepimai
            (
                tekstas,
                ivertinimas,
                paskelbimoData,
                turiSpoileriu,
                busena,
                fk_Zaidimasid_Zaidimas,
                fk_Naudotojasid_Naudotojas
            )
            VALUES
            (
                @Text,
                @Rating,
                CURDATE(),
                @HasSpoilers,
                'aktyvus',
                @GameId,
                @uid
            )",
            new
            {
                review.Text,
                review.Rating,
                review.HasSpoilers,
                review.GameId,
                uid = User.AccountId()
            });

        TempData["Success"] =
            "Atsiliepimas paskelbtas.";

        return RedirectToAction(
            "Details", "Games", new { id = g.Id });
    }

    [HttpGet]
    public IActionResult EditReview(int id)
    {
        var review = Find(id);

        if (review == null)
            return NotFound();

        if (review.UserId != User.AccountId())
            return Forbid();

        return View(
            "~/Views/Games/EditReview.cshtml",
            review);
    }

    [HttpPost]
    public IActionResult EditReview(Review updatedReview)
    {
        var review = Find(updatedReview.Id);

        if (review == null)
            return NotFound();

        if (review.UserId != User.AccountId())
            return Forbid();

        updatedReview.GameName = review.GameName;
        updatedReview.GameId = review.GameId;

        if (!Valid(updatedReview))
        {
            return View(
                "~/Views/Games/EditReview.cshtml",
                updatedReview);
        }

        db.Execute(
            @"UPDATE Atsiliepimai SET
                tekstas=@Text,
                ivertinimas=@Rating,
                turiSpoileriu=@HasSpoilers
              WHERE id_Atsiliepimas=@Id
              AND fk_Naudotojasid_Naudotojas=@uid
              AND busena<>'istrintas'",
            new
            {
                updatedReview.Text,
                updatedReview.Rating,
                updatedReview.HasSpoilers,
                updatedReview.Id,
                uid = User.AccountId()
            });

        TempData["Success"] =
            "Atsiliepimas atnaujintas.";

        return RedirectToAction(
            "Details",
            "Games",
            new { id = review.GameId });
    }

    [HttpGet]
    public IActionResult ConfirmDelete(int id)
    {
        var review = Find(id);

        if (review == null)
            return NotFound();

        if (review.UserId != User.AccountId())
            return Forbid();

        return View(
            "~/Views/Games/DeleteReview.cshtml",
            review);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var review = Find(id);

        if (review == null)
            return NotFound();

        if (review.UserId != User.AccountId())
            return Forbid();

        db.Execute(
            @"UPDATE Atsiliepimai
              SET busena='istrintas'
              WHERE id_Atsiliepimas=@id
              AND fk_Naudotojasid_Naudotojas=@uid",
            new
            {
                id,
                uid = User.AccountId()
            });

        TempData["Success"] =
            "Atsiliepimas ištrintas.";

        return RedirectToAction(
            "Details",
            "Games",
            new { id = review.GameId });
    }

    private Review? Find(int id)
    {
        return db.One<Review>(
            PortalDb.ReviewSql +
            @" WHERE a.id_Atsiliepimas=@id
               AND a.busena<>'istrintas'",
            new { id });
    }

    private bool Valid(Review review)
    {
        ModelState.Clear();

        if (review.Rating < 1 || review.Rating > 10)
        {
            ModelState.AddModelError(
                "Rating",
                "Įvertinimas turi būti nuo 1 iki 10.");
        }

        if (string.IsNullOrWhiteSpace(review.Text) ||
            review.Text.Length > 255)
        {
            ModelState.AddModelError(
                "Text",
                "Įveskite atsiliepimą iki 255 simbolių.");
        }

        return ModelState.IsValid;
    }
}