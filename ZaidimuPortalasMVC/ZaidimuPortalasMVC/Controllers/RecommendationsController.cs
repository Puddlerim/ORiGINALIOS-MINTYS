using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Diagnostics;

namespace ZaidimuPortalasMVC.Controllers
{
    public class RecommendationsController : Controller
    {
        public IActionResult Index()
        {
            var recommendations = SampleData.Games
                .Where(g => g.Id == 4)
                .ToList();

            return View("~/Views/Games/Recommendations.cshtml", recommendations);
        }
    }
}
