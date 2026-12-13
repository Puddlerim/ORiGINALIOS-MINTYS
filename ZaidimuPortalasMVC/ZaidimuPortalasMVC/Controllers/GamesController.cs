using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Diagnostics;

namespace ZaidimuPortalasMVC.Controllers
{
    public class GamesController(ApplicationDbContext _context, UserManager<IdentityUser> _userManager) : Controller
    {
        public IActionResult Index()
        {
            var games = SampleData.Games;

            return View(games);
        }

        public IActionResult Details(int id)
        {
            var game = SampleData.Games.FirstOrDefault(g => g.Id == id);

            if (game == null)
            {
                return NotFound();
            }

            var reviews = SampleData.Reviews
                .Where(r => r.GameId == id)
                .ToList();

            ViewBag.Reviews = reviews;

            return View(game);
        }

        [HttpGet]
        public IActionResult EditGame(int id)
        {
            var game = SampleData.Games.FirstOrDefault(g => g.Id == id);

            if (game == null)
            {
                return NotFound();
            }

            return View(game);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditGame(
    Game updatedGame,
    string Zanrai,
    string Platformos)
        {
            var game = SampleData.Games.FirstOrDefault(g => g.Id == updatedGame.Id);

            if (game == null)
            {
                return NotFound();
            }

            game.Pavadinimas = updatedGame.Pavadinimas;
            game.Aprasymas = updatedGame.Aprasymas;
            game.IsleidimoData = updatedGame.IsleidimoData;
            game.Kurejas = updatedGame.Kurejas;
            game.Leidejas = updatedGame.Leidejas;
            game.AmziausReitingas = updatedGame.AmziausReitingas;

            game.Zanrai = Zanrai
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(z => z.Trim())
                .ToList();

            game.Platformos = Platformos
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .ToList();

            return RedirectToAction("Details", new { id = game.Id });
        }

        [Authorize]
        public IActionResult PersonalList()
        {
            // Gauname prisijungusio naudotojo ID
            var userId = _userManager.GetUserId(User);

            // Gauname šio naudotojo išsaugotų žaidimų ID
            var gameIds = _context.PersonalGameEntries
                .Where(x => x.UserId == userId)
                .Select(x => x.GameId)
                .ToList();

            // Pagal ID atrenkame žaidimus
            var games = SampleData.Games
                .Where(g => gameIds.Contains(g.Id))
                .ToList();

            return View("~/Views/PersonalList/Index.cshtml", games);
        }

        [Authorize]
        public IActionResult EditPersonalEntry()
        {
            var userId = _userManager.GetUserId(User);

            var gameIds = _context.PersonalGameEntries
                .Where(x => x.UserId == userId)
                .Select(x => x.GameId)
                .ToList();

            var games = SampleData.Games
                .Where(g => gameIds.Contains(g.Id))
                .ToList();

            return View("~/Views/PersonalList/Edit.cshtml", games);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int gameId)
        {
            // 1. Gauname prisijungusio naudotojo ID
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            // 2. Patikriname, ar toks žaidimas egzistuoja
            var game = SampleData.Games
                .FirstOrDefault(g => g.Id == gameId);

            if (game == null)
            {
                return NotFound();
            }

            // 3. Patikriname, ar naudotojas jau turi šį žaidimą
            bool alreadyExists = _context.PersonalGameEntries
                .Any(x => x.UserId == userId && x.GameId == gameId);

            if (alreadyExists)
            {
                TempData["Error"] = "Žaidimas jau yra sąraše.";
                return RedirectToAction(nameof(Index));
            }
            if (!alreadyExists)
            {
                // 4. Sukuriame naują asmeninio sąrašo įrašą
                var entry = new PersonalGameEntry
                {
                    UserId = userId,
                    GameId = gameId
                };

                // 5. Išsaugome duomenų bazėje
                _context.PersonalGameEntries.Add(entry);
                await _context.SaveChangesAsync();
            }

            // 6. Grįžtame į žaidimų katalogą
            return RedirectToAction("Index", "Games");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int gameId)
        {
            // Gauname prisijungusio naudotojo ID
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            // Surandame žaidimą naudotojo asmeniniame sąraše
            var entry = await _context.PersonalGameEntries
                .FirstOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.GameId == gameId);

            if (entry == null)
            {
                return NotFound();
            }

            // Pašaliname įrašą iš duomenų bazės
            _context.PersonalGameEntries.Remove(entry);
            await _context.SaveChangesAsync();

            // Grįžtame į asmeninį sąrašą
            return RedirectToAction(nameof(EditPersonalEntry));
        }

        public IActionResult Home()
        {
            return View("~/Views/Home/Index.cshtml");
        }

        public IActionResult Privacy()
        {
            return View("~/Views/Home/Privacy.cshtml");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult Sync()
        {
            return View("~/Views/GameSync/Index.cshtml");
        }
    }
}
