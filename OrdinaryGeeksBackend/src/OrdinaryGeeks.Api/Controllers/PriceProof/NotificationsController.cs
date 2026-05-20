using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.PriceProof.Auth;
using OrdinaryGeeks.PriceProof.Persistence;

namespace OrdinaryGeeks.Api.Controllers.PriceProof;

[ApiController]
[Route("api/priceproof/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly PriceProofDbContext _db;
    public NotificationsController(PriceProofDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 50, [FromQuery] DateTime? before = null)
    {
        take = Math.Clamp(take, 1, 200);
        var userId = User.GetUserId();
        var q = _db.NotificationEvents.Where(n => n.UserId == userId);
        if (before.HasValue) q = q.Where(n => n.SentAt < before.Value);

        var list = await q
            .OrderByDescending(n => n.SentAt)
            .Take(take)
            .Select(n => new
            {
                n.NotificationId,
                n.EventType,
                n.Title,
                n.Body,
                n.DeepLinkSlug,
                n.ItemId,
                n.SentAt
            })
            .ToListAsync();
        return Ok(list);
    }
}
