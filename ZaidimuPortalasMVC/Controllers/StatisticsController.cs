using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class StatisticsController(PortalDb db):Controller {public IActionResult Index(){var entries=db.Entries(User.AccountId());var games=db.Games().Where(g=>entries.Any(e=>e.GameId==g.Id)).ToList();ViewBag.Total=entries.Sum(e=>(long)e.PlayTime);ViewBag.Average=entries.Count==0?0:entries.Average(e=>e.PlayTime);ViewBag.Genres=games.SelectMany(g=>g.Zanrai).GroupBy(x=>x).OrderByDescending(x=>x.Count()).ToDictionary(x=>x.Key,x=>x.Count());return View("~/Views/PersonalList/Statistics.cshtml",games);}}