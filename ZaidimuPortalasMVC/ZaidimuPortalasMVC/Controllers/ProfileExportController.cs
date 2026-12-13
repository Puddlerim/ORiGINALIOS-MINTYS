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
    public class ProfileExportController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            // PDF generavimas bus įgyvendintas suderinus modelius ir duomenų bazę.
            return StatusCode(501, "Profilio PDF eksportas dar nerealizuotas.");
        }
    }
}
