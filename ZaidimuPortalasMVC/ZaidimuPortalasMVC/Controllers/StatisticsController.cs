using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Diagnostics;

namespace ZaidimuPortalasMVC.Controllers
{
    public class StatisticsController(ApplicationDbContext context, UserManager<IdentityUser> userManager) : Controller
    {
        [Authorize]
        public IActionResult Index()
        {
            var userId = userManager.GetUserId(User);
            if (userId == null) return Challenge();
            var ids = context.PersonalGameEntries.Where(e => e.UserId == userId).Select(e => e.GameId).ToList();
            var games = SampleData.Games.Where(g => ids.Contains(g.Id)).ToList();
            return View("~/Views/PersonalList/Statistics.cshtml", games);
        }
    }
}
