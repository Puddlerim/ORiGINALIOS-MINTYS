using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class PlayTimeController(PortalDb db):Controller {
 [HttpGet] public IActionResult Index(int id){var e=db.Entries(User.AccountId()).Find(x=>x.GameId==id);var g=db.Games().Find(x=>x.Id==id);if(e==null||g==null)return NotFound();ViewBag.PlayTime=e.PlayTime;return View("~/Views/PersonalList/PlayTime.cshtml",g);}
 [HttpPost] public IActionResult Index(int id,int? hours){if(hours==null||hours<0){TempData["Error"]="Įveskite neneigiamą valandų skaičių.";return RedirectToAction(nameof(Index),new{id});}if(!db.Entries(User.AccountId()).Any(e=>e.GameId==id))return NotFound();db.Execute("UPDATE AsmeninioSarasoIrasai SET zaidimoLaikas=@hours WHERE fk_Naudotojasid_Naudotojas=@uid AND fk_Zaidimasid_Zaidimas=@id",new{hours,uid=User.AccountId(),id});return RedirectToAction("PersonalList","Games");}
}