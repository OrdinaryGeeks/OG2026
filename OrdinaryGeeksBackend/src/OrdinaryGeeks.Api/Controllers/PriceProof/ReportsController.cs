using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Dtos;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Reputation;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/prices/{priceEntryId:long}/reports")]
public class ReportsController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    private readonly IReputationService _rep;

    public ReportsController(PriceProofDbContext db, IReputationService rep)
    {
        _db = db;
        _rep = rep;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create(long priceEntryId, [FromBody] CreateReportRequest req)
    {
        var entry = await _db.PriceEntries.FindAsync(priceEntryId);
        if (entry == null) return NotFound();

        var userId = User.GetUserId();
        if (entry.SubmittedByUserId == userId)
            return BadRequest(new { message = "You cannot report your own submission." });

        // Prevent duplicate open reports from the same user
        var alreadyReported = await _db.PriceEntryReports.AnyAsync(r =>
            r.PriceEntryId == priceEntryId &&
            r.ReportedByUserId == userId &&
            r.Status == ReportStatus.Open);
        if (alreadyReported) return Conflict(new { message = "You already have an open report on this entry." });

        var report = new PriceEntryReport
        {
            PriceEntryId = priceEntryId,
            ReportedByUserId = userId,
            Reason = req.Reason,
            Detail = req.Detail,
            Status = ReportStatus.Open,
            CreatedAt = DateTime.UtcNow
        };
        _db.PriceEntryReports.Add(report);
        entry.ReportCount++;

        // Auto-hide once a threshold is reached, pending moderator review
        const int autoHideThreshold = 3;
        if (entry.ReportCount >= autoHideThreshold && entry.Status == PriceEntryStatus.Active)
        {
            entry.Status = PriceEntryStatus.Hidden;
        }

        await _db.SaveChangesAsync();
        return Accepted(new { reportId = report.ReportId, hidden = entry.Status == PriceEntryStatus.Hidden });
    }
}

[ApiController]
[Route("api/priceproof/admin/reports")]
[Authorize(Roles = "Moderator,Admin")]
public class ReportModerationController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    private readonly IReputationService _rep;

    public ReportModerationController(PriceProofDbContext db, IReputationService rep)
    {
        _db = db;
        _rep = rep;
    }

    [HttpGet("open")]
    public async Task<IActionResult> Open([FromQuery] int take = 50)
    {
        take = Math.Clamp(take, 1, 200);
        var open = await _db.PriceEntryReports
            .Where(r => r.Status == ReportStatus.Open)
            .OrderBy(r => r.CreatedAt)
            .Take(take)
            .ToListAsync();
        return Ok(open);
    }

    [HttpPost("{reportId:long}/uphold")]
    public async Task<IActionResult> Uphold(long reportId)
    {
        return await Resolve(reportId, upheld: true);
    }

    [HttpPost("{reportId:long}/dismiss")]
    public async Task<IActionResult> Dismiss(long reportId)
    {
        return await Resolve(reportId, upheld: false);
    }

    private async Task<IActionResult> Resolve(long reportId, bool upheld)
    {
        var report = await _db.PriceEntryReports.FindAsync(reportId);
        if (report == null) return NotFound();
        if (report.Status != ReportStatus.Open) return BadRequest(new { message = "Already resolved." });

        report.Status = upheld ? ReportStatus.Upheld : ReportStatus.Dismissed;
        report.ResolvedAt = DateTime.UtcNow;

        var entry = await _db.PriceEntries.FindAsync(report.PriceEntryId);
        if (entry == null) return NotFound();

        // Adjust reputations
        var reporterRep = await _db.UserReputations.FindAsync(report.ReportedByUserId)
                          ?? new UserReputation { UserId = report.ReportedByUserId };
        var submitterRep = await _db.UserReputations.FindAsync(entry.SubmittedByUserId)
                          ?? new UserReputation { UserId = entry.SubmittedByUserId };

        if (upheld)
        {
            entry.Status = PriceEntryStatus.Rejected;
            _rep.ApplyUpheldReportEvent(reporterRep);
            _rep.ApplyRejectionEvent(submitterRep);
        }
        else
        {
            // If the entry was auto-hidden, restore it now
            if (entry.Status == PriceEntryStatus.Hidden) entry.Status = PriceEntryStatus.Active;
            _rep.ApplyDismissedReportEvent(reporterRep);
            _rep.ApplyAcceptanceEvent(submitterRep);
        }

        if (_db.Entry(reporterRep).State == EntityState.Detached) _db.UserReputations.Add(reporterRep);
        if (_db.Entry(submitterRep).State == EntityState.Detached) _db.UserReputations.Add(submitterRep);

        await _db.SaveChangesAsync();
        return Ok(new { reportId, upheld });
    }
}
