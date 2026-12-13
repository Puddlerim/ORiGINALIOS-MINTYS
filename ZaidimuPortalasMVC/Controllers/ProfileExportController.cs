using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
namespace ZaidimuPortalasMVC.Controllers;
[Authorize] public class ProfileExportController(PortalDb db):Controller {
 public IActionResult Index(){
 var account=db.One<User>(PortalDb.UserSql+" WHERE id_Naudotojas=@id",new{id=User.AccountId()});if(account==null)return Challenge();
 var entries=db.Entries(account.Id);var games=db.Games().Where(g=>entries.Any(e=>e.GameId==g.Id)).OrderBy(g=>g.Pavadinimas,StringComparer.Create(new System.Globalization.CultureInfo("lt-LT"),true)).ToList();
 var genres=games.SelectMany(g=>g.Zanrai).GroupBy(x=>x).OrderByDescending(x=>x.Count()).ToList();
 QuestPDF.Settings.License=LicenseType.Community;
 var pdf=Document.Create(doc=>doc.Page(page=>{page.Size(PageSizes.A4);page.Margin(36);page.DefaultTextStyle(x=>x.FontSize(11));page.Header().Text("Žaidimų portalas | Paskyros ataskaita").FontSize(20).Bold().FontColor("#32021F");page.Content().PaddingVertical(18).Column(col=>{col.Spacing(8);col.Item().Text(account.UserName+" · "+account.FirstName).FontSize(16).Bold();col.Item().Text(account.Description??"");col.Item().Text($"Registracijos data: {account.RegisteredAt:yyyy-MM-dd}");col.Item().Text($"Žaidimų: {games.Count} | Bendras laikas: {entries.Sum(e=>(long)e.PlayTime)}");col.Item().Text("Asmeninis sąrašas").Bold();foreach(var g in games){var e=entries.First(x=>x.GameId==g.Id);col.Item().Text($"{g.Pavadinimas} | {e.DisplayStatus} | {e.PlayTime}");}col.Item().Text("Žanrų statistika").Bold();if(genres.Count>0)col.Item().Height(150).Width(150).Svg(Pie(genres.Select(g=>g.Count()).ToArray()));foreach(var group in genres){col.Item().Text($"{group.Key}: {group.Count()}");col.Item().Height(8).Width(Math.Min(400,group.Count()*400f/Math.Max(1,games.Count))).Background("#77A0A9");}});page.Footer().AlignCenter().Text(x=>{x.Span("Puslapis ");x.CurrentPageNumber();});})).GeneratePdf();return File(pdf,"application/pdf","paskyra.pdf");
 }
 private static string Pie(int[] counts)
 {
     var colors=new[]{"#32021F","#77A0A9","#6C596E","#6F7D8C","#4B2E39","#B9A5A9"};
     var total=counts.Sum(); var angle=-Math.PI/2;
     var svg=new System.Text.StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 160 160'>");
     string N(double n)=>n.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
     for(int i=0;i<counts.Length;i++){
         var next=angle+2*Math.PI*counts[i]/total; var color=colors[i%colors.Length];
         if(counts[i]==total)svg.Append($"<circle cx='80' cy='80' r='75' fill='{color}'/>");
         else svg.Append($"<path fill='{color}' d='M 80 80 L {N(80+75*Math.Cos(angle))} {N(80+75*Math.Sin(angle))} A 75 75 0 {(next-angle>Math.PI?1:0)} 1 {N(80+75*Math.Cos(next))} {N(80+75*Math.Sin(next))} Z'/>");
         angle=next;
     }
     return svg.Append("</svg>").ToString();
 }
}
