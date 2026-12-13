using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ZaidimuPortalasMVC.Data;
using ZaidimuPortalasMVC.Models;
using Dapper;

namespace ZaidimuPortalasMVC.Controllers;

[Authorize]
public class ComplaintsController(PortalDb db) : Controller
{
    private const string Sql =
        @"SELECT
            s.id_Skundas Id,
            s.priezastis Reason,
            s.aprasymas Description,
            s.pateikimoData CreatedAt,
            s.sprendimoData DecisionDate,
            s.sprendimoKomentaras DecisionComment,
            s.fk_Atsiliepimasid_Atsiliepimas ReviewId,
            s.fk_Naudotojasid_Naudotojas UserId,
            s.fk_Administratoriusid_Naudotojas AdministratorId,
            u.slapyvardis Username,
            CASE s.busena
                WHEN 'priimtas' THEN 0
                WHEN 'atmestas' THEN 1
                ELSE 2
            END Status
          FROM Skundas s
          JOIN Naudotojai u
            ON u.id_Naudotojas=
               s.fk_Naudotojasid_Naudotojas";

    [Authorize(Roles = "administratorius")]
    public IActionResult Index()
    {
        ViewBag.Reviews =
            db.Query<Review>(PortalDb.ReviewSql);

        return View(db.Query<Complaint>(
            Sql +
            " ORDER BY s.pateikimoData DESC, s.id_Skundas DESC"));
    }

    [Authorize(Roles = "administratorius")]
    public IActionResult Details(int id)
    {
        var s = db.One<Complaint>(
            Sql + " WHERE s.id_Skundas=@id",
            new { id });

        if (s == null)
            return NotFound();

        ViewBag.Review = db.One<Review>(
            PortalDb.ReviewSql +
            " WHERE a.id_Atsiliepimas=@id",
            new { id = s.ReviewId });

        ViewBag.Decision = new ComplaintDecision
        {
            ComplaintId = id,
            Busena = s.Status,
            SprendimoData = s.DecisionDate,
            SprendimoKomentaras = s.DecisionComment
        };

        return View(s);
    }

    [Authorize(Roles = "administratorius"), HttpPost]
    public IActionResult Approve(
        int id, string? sprendimoKomentaras)
    {
        return Decide(id, sprendimoKomentaras, true);
    }

    [Authorize(Roles = "administratorius"), HttpPost]
    public IActionResult Reject(
        int id, string? sprendimoKomentaras)
    {
        return Decide(id, sprendimoKomentaras, false);
    }

    private IActionResult Decide(
        int id, string? comment, bool approve)
    {
        if (comment?.Length > 255)
            return BadRequest();

        using var c = db.Open();
        using var tx = c.BeginTransaction();

        var reviewId = c.QueryFirstOrDefault<int>(
            @"SELECT fk_Atsiliepimasid_Atsiliepimas
              FROM Skundas
              WHERE id_Skundas=@id
              AND busena='priimtas'
              FOR UPDATE",
            new { id }, tx);

        if (reviewId == 0)
            return NotFound();

        if (approve)
        {
            c.Execute(
                @"UPDATE Atsiliepimai
                  SET busena='istrintas'
                  WHERE id_Atsiliepimas=@reviewId",
                new { reviewId }, tx);
        }

        c.Execute(
            @"UPDATE Skundas SET
                busena=@status,
                sprendimoData=CURDATE(),
                sprendimoKomentaras=@comment,
                fk_Administratoriusid_Naudotojas=@uid
              WHERE id_Skundas=@id",
            new
            {
                status = approve
                    ? "patvirtintas"
                    : "atmestas",
                comment,
                uid = User.AccountId(),
                id
            }, tx);

        tx.Commit();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ReportReview(int id)
    {
        var review = FindReview(id);

        if (review == null)
            return NotFound();

        return View(
            "~/Views/Games/ReportReview.cshtml",
            new Complaint
            {
                ReviewId = id
            });
    }

    [HttpPost]
    public IActionResult ReportReview(Complaint complaint)
    {
        var review = FindReview(complaint.ReviewId);

        if (review == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(complaint.Reason) ||
            complaint.Reason.Length > 255 ||
            string.IsNullOrWhiteSpace(complaint.Description) ||
            complaint.Description.Length > 255)
        {
            ModelState.AddModelError(
                "",
                "Užpildykite abu laukus (iki 255 simbolių).");

            return View(
                "~/Views/Games/ReportReview.cshtml",
                complaint);
        }

        db.Execute(
            @"INSERT INTO Skundas
            (
                priezastis,
                aprasymas,
                pateikimoData,
                busena,
                fk_Atsiliepimasid_Atsiliepimas,
                fk_Naudotojasid_Naudotojas
            )
            VALUES
            (
                @Reason,
                @Description,
                CURDATE(),
                'priimtas',
                @ReviewId,
                @uid
            )",
            new
            {
                complaint.Reason,
                complaint.Description,
                complaint.ReviewId,
                uid = User.AccountId()
            });

        TempData["Success"] =
            "Skundas pateiktas administratoriui.";

        return RedirectToAction(
            "Details",
            "Games",
            new { id = review.GameId });
    }

    [HttpPost]
    public IActionResult CancelReport(int reviewId)
    {
        var review = FindReview(reviewId);

        TempData["Success"] =
            "Skundo pateikimas atšauktas.";

        if (review == null)
            return RedirectToAction("Index", "Games");

        return RedirectToAction(
            "Details",
            "Games",
            new { id = review.GameId });
    }

    private Review? FindReview(int id)
    {
        return db.One<Review>(
            PortalDb.ReviewSql +
            @" WHERE a.id_Atsiliepimas=@id
               AND a.busena<>'istrintas'",
            new { id });
    }
}