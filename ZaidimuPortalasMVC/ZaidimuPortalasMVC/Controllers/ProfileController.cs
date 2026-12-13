using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using System.Diagnostics;

namespace ZaidimuPortalasMVC.Controllers
{
    public class ProfileController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Edit()
        {
            return View();
        }

        public IActionResult Users()
        {
            return View("~/Views/Profiles/Index.cshtml");
        }

        public IActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            ViewBag.Username = id;

            return View("~/Views/Profiles/Details.cshtml");
        }
    }
}
