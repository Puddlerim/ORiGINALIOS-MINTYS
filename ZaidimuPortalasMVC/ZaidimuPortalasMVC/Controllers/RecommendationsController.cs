using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class RecommendationsController(PortalDb db):Controller {public IActionResult Index(){var ids=db.Entries(User.AccountId()).Select(e=>e.GameId).ToHashSet();var games=db.Games();var genres=games.Where(g=>ids.Contains(g.Id)).SelectMany(g=>g.Zanrai).GroupBy(x=>x).ToDictionary(x=>x.Key,x=>x.Count());var result=games.Where(g=>!ids.Contains(g.Id)).Select(g=>new{Game=g,Score=g.Zanrai.Sum(z=>genres.GetValueOrDefault(z))}).Where(x=>x.Score>0).OrderByDescending(x=>x.Score).ThenBy(x=>x.Game.Pavadinimas).Take(20).Select(x=>x.Game).ToList();return View("~/Views/Games/Recommendations.cshtml",result);}}