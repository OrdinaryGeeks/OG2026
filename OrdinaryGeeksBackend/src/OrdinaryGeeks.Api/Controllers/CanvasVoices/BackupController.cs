using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.CanvasVoices.Dtos;
using OrdinaryGeeks.CanvasVoices.Persistence;

namespace OrdinaryGeeks.Api.Controllers.CanvasVoices;

/// <summary>
/// Read-only data-takeout for a canvasser: every check-in they've
/// captured. The mobile "Download from cloud" flow saves the envelope
/// to disk for the user's own records / device migration.
///
/// Groups aren't embedded — check-ins carry the <c>GroupId</c>, and
/// re-fetching the group by id is a separate concern. No POST
/// counterpart: check-ins are timestamped field events with soft links
/// to physical Locations resolved server-side; bulk reimport would
/// create stale duplicates rather than restore meaningful state.
/// </summary>
[ApiController]
[Authorize]
[Route("api/canvasvoices/backup")]
[Tags("CanvasVoices · Backup")]
public class BackupController : ControllerBase
{
    private readonly CanvasVoicesDbContext _db;

    public BackupController(CanvasVoicesDbContext db) { _db = db; }

    public record CanvasVoicesBackupResponse(
        int Version,
        DateTime ExportedAt,
        string UserId,
        IReadOnlyList<CheckInDto> CheckIns);

    [HttpGet]
    public async Task<ActionResult<CanvasVoicesBackupResponse>> Export(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var checkIns = await _db.CheckIns.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CapturedAt)
            .ToListAsync(ct);

        return new CanvasVoicesBackupResponse(
            Version: 1,
            ExportedAt: DateTime.UtcNow,
            UserId: userId,
            CheckIns: checkIns.Select(c => c.ToDto()).ToList());
    }
}
