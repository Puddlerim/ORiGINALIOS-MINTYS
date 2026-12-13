using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class RecommendationsController(PortalDb db) : Controller
{
    private static IEnumerable<string> Known(IEnumerable<string> names) => names.Where(x => !string.IsNullOrWhiteSpace(x) && x != "-").Distinct();
    private static Dictionary<string,double> Frequencies(IEnumerable<string> names) => KnownGroups(names);
    private static Dictionary<string,double> KnownGroups(IEnumerable<string> names) => names.Where(x=>!string.IsNullOrWhiteSpace(x)&&x!="-").GroupBy(x=>x).ToDictionary(x=>x.Key,x=>(double)x.Count());
    private static double Match(IEnumerable<string> names, Dictionary<string,double> values)
    {
        var keys = Known(names).ToArray();
        var max = values.Values.DefaultIfEmpty(0).Max();
        return keys.Length == 0 || max <= 0 ? 0 : keys.Average(x=>values.GetValueOrDefault(x))/max*100;
    }
    public IActionResult Index()
    {
        var uid = User.AccountId();
        var entries = db.Entries(uid).GroupBy(e=>e.GameId).ToDictionary(g=>g.Key,g=>g.Sum(e=>(double)e.PlayTime));
        var games = db.Games();
        var owned = games.Where(g=>entries.ContainsKey(g.Id)).ToList();
        var genres = Frequencies(owned.SelectMany(g=>Known(g.Zanrai)));
        var developers = Frequencies(owned.SelectMany(g=>Known(g.KurejuPavadinimai)));
        var publishers = Frequencies(owned.Select(g=>g.Leidejas));
        var time = owned.Where(g=>entries[g.Id]>0).SelectMany(g=>Known(g.Zanrai).Select(z=>(Genre:z,Time:entries[g.Id])))
            .GroupBy(x=>x.Genre).ToDictionary(g=>g.Key,g=>g.Average(x=>x.Time));
        var reviews = db.Query<Review>(PortalDb.ReviewSql+" WHERE a.fk_Naudotojasid_Naudotojas=@uid AND a.busena='aktyvus'",new{uid})
            .GroupBy(r=>r.GameId).ToDictionary(g=>g.Key,g=>g.Average(r=>r.Rating));
        var ratings = games.Where(g=>reviews.ContainsKey(g.Id)).SelectMany(g=>Known(g.Zanrai).Select(z=>(Genre:z,Rating:reviews[g.Id])))
            .GroupBy(x=>x.Genre).ToDictionary(g=>g.Key,g=>g.Average(x=>x.Rating));
        var weight = (genres.Count>0?40:0)+(time.Count>0?25:0)+(developers.Count>0?15:0)+(publishers.Count>0?10:0)+(ratings.Count>0?10:0);
        double Score(Game g)
        {
            var keys=Known(g.Zanrai).ToArray();
            var rating=keys.Length==0?0:keys.Average(z=>ratings.GetValueOrDefault(z))*10;
            return weight==0?0:(40*Match(keys,genres)+25*Match(keys,time)+15*Match(g.KurejuPavadinimai,developers)+10*Match(new[]{g.Leidejas},publishers)+10*rating)/weight;
        }
        var result=games.Where(g=>!entries.ContainsKey(g.Id)).Select(g=>new{Game=g,Score=Score(g)})
            .Where(x=>x.Score>0).OrderByDescending(x=>x.Score).ThenBy(x=>x.Game.Pavadinimas).Take(20).Select(x=>x.Game).ToList();
        return View("~/Views/Games/Recommendations.cshtml",result);
    }
}
