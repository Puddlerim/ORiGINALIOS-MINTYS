using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Diagnostics;

namespace ZaidimuPortalasMVC.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        [HttpGet]
        public IActionResult CreateReview(int id)
        {
            var game = SampleData.Games.FirstOrDefault(g => g.Id == id);

            if (game == null)
            {
                return NotFound();
            }

            var review = new Review
            {
                GameId = game.Id,
                GameName = game.Pavadinimas
            };

            return View("~/Views/Games/CreateReview.cshtml", review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateReview(Review review)
        {
            var game = SampleData.Games.FirstOrDefault(g => g.Id == review.GameId);

            if (game == null)
            {
                return NotFound();
            }

            if (review.Rating < 1 || review.Rating > 10)
            {
                ModelState.AddModelError("Rating", "Įvertinimas turi būti nuo 1 iki 10.");
                return View("~/Views/Games/CreateReview.cshtml", review);
            }

            review.Id = SampleData.Reviews.Select(r => r.Id).DefaultIfEmpty(0).Max() + 1;
            review.Username = User.Identity?.Name ?? string.Empty;
            review.GameName = game.Pavadinimas;
            review.CreatedAt = DateTime.Now;

            SampleData.Reviews.Add(review);

            return RedirectToAction("Details", "Games", new { id = game.Id });
        }

        [HttpGet]
        public IActionResult EditReview(int id)
        {
            var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);

            if (review == null)
            {
                return NotFound();
            }

            if (review.Username != User.Identity?.Name) return Forbid();
            return View("~/Views/Games/EditReview.cshtml", review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditReview(Review updatedReview)
        {
            var review = SampleData.Reviews.FirstOrDefault(r => r.Id == updatedReview.Id);

            if (review == null)
            {
                return NotFound();
            }

            if (review.Username != User.Identity?.Name) return Forbid();

            if (updatedReview.Rating < 1 || updatedReview.Rating > 10)
            {
                ModelState.AddModelError("Rating", "Įvertinimas turi būti nuo 1 iki 10.");
                return View("~/Views/Games/EditReview.cshtml", updatedReview);
            }

            review.Rating = updatedReview.Rating;
            review.Text = updatedReview.Text;

            return RedirectToAction("Details", "Games", new { id = review.GameId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);
            if (review == null) return NotFound();
            if (review.Username != User.Identity?.Name) return Forbid();
            SampleData.Reviews.Remove(review);
            return RedirectToAction("Details", "Games", new { id = review.GameId });
        }
    }
}
