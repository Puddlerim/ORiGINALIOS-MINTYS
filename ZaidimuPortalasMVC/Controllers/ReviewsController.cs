using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class ReviewsController(PortalDb db):Controller {
 [HttpGet] public IActionResult CreateReview(int id){var g=db.Games().Find(x=>x.Id==id);return g==null?NotFound():View("~/Views/Games/CreateReview.cshtml",new Review{GameId=id,GameName=g.Pavadinimas});}
 [HttpPost] public IActionResult CreateReview(Review review){var g=db.Games().Find(x=>x.Id==review.GameId);if(g==null)return NotFound();review.GameName=g.Pavadinimas; if(!Valid(review))return View("~/Views/Games/CreateReview.cshtml",review);db.Execute("INSERT INTO Atsiliepimai(tekstas,ivertinimas,paskelbimoData,turiSpoileriu,busena,fk_Zaidimasid_Zaidimas,fk_Naudotojasid_Naudotojas) VALUES(@Text,@Rating,CURDATE(),@HasSpoilers,'aktyvus',@GameId,@uid)",new{review.Text,review.Rating,review.HasSpoilers,review.GameId,uid=User.AccountId()});return RedirectToAction("Details","Games",new{id=g.Id});}
 [HttpGet] public IActionResult EditReview(int id){var r=Find(id);if(r==null)return NotFound();if(r.UserId!=User.AccountId())return Forbid();return View("~/Views/Games/EditReview.cshtml",r);}
 [HttpPost] public IActionResult EditReview(Review updatedReview){var r=Find(updatedReview.Id);if(r==null)return NotFound();if(r.UserId!=User.AccountId())return Forbid();updatedReview.GameName=r.GameName;updatedReview.GameId=r.GameId;if(!Valid(updatedReview))return View("~/Views/Games/EditReview.cshtml",updatedReview);db.Execute("UPDATE Atsiliepimai SET tekstas=@Text,ivertinimas=@Rating,turiSpoileriu=@HasSpoilers WHERE id_Atsiliepimas=@Id AND fk_Naudotojasid_Naudotojas=@uid",new{updatedReview.Text,updatedReview.Rating,updatedReview.HasSpoilers,updatedReview.Id,uid=User.AccountId()});return RedirectToAction("Details","Games",new{id=r.GameId});}
 [HttpGet] public IActionResult ConfirmDelete(int id){var r=Find(id);if(r==null)return NotFound();if(r.UserId!=User.AccountId())return Forbid();return View("~/Views/Games/DeleteReview.cshtml",r);}
 [HttpPost] public IActionResult Delete(int id){var r=Find(id);if(r==null)return NotFound();if(r.UserId!=User.AccountId())return Forbid();db.Execute("UPDATE Atsiliepimai SET busena='istrintas' WHERE id_Atsiliepimas=@id AND fk_Naudotojasid_Naudotojas=@uid",new{id,uid=User.AccountId()});return RedirectToAction("Details","Games",new{id=r.GameId});}
 private Review? Find(int id)=>db.One<Review>(PortalDb.ReviewSql+" WHERE a.id_Atsiliepimas=@id AND a.busena<>'istrintas'",new{id});
 private bool Valid(Review r){ModelState.Clear();if(r.Rating<1||r.Rating>10)ModelState.AddModelError("Rating","Įvertinimas nuo 1 iki 10.");if(string.IsNullOrWhiteSpace(r.Text)||r.Text.Length>255)ModelState.AddModelError("Text","Įveskite iki 255 simbolių.");return ModelState.IsValid;}
}
