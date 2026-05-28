using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.VersusConnect.Domain;
using OrdinaryGeeks.VersusConnect.Dtos;
using OrdinaryGeeks.VersusConnect.Persistence;
using OrdinaryGeeks.VersusConnect.Services;

namespace OrdinaryGeeks.Api.Controllers.VersusConnect;

[ApiController]
[Route("api/versusconnect/friends")]
[Authorize]
[Tags("VersusConnect · Friends")]
public class VersusConnectFriendsController : ControllerBase
{
    private readonly VersusConnectDbContext _db;
    private readonly PlayerProfileService _profiles;
    private readonly AvatarUrlResolver _avatars;

    public VersusConnectFriendsController(
        VersusConnectDbContext db,
        PlayerProfileService profiles,
        AvatarUrlResolver avatars)
    {
        _db = db;
        _profiles = profiles;
        _avatars = avatars;
    }

    [HttpGet]
    public async Task<ActionResult<List<FriendDto>>> List(CancellationToken ct)
    {
        var me = User.GetUserId();
        var rows = await _db.Friendships.AsNoTracking()
            .Where(f => f.RequesterUserId == me || f.AddresseeUserId == me)
            .ToListAsync(ct);
        if (rows.Count == 0) return Ok(new List<FriendDto>());

        var otherIds = rows.Select(r => r.RequesterUserId == me ? r.AddresseeUserId : r.RequesterUserId).Distinct().ToList();
        var profiles = await _db.PlayerProfiles.AsNoTracking()
            .Where(p => otherIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, ct);

        return Ok(rows.Select(f =>
        {
            var otherId = f.RequesterUserId == me ? f.AddresseeUserId : f.RequesterUserId;
            var p = profiles.GetValueOrDefault(otherId);
            return new FriendDto(
                f.FriendshipId,
                otherId,
                p?.DisplayName ?? "(unknown)",
                _avatars.Resolve(p?.AvatarObjectKey),
                f.Status,
                f.AddresseeUserId == me, // they requested if I'm the addressee
                f.CreatedAt,
                f.RespondedAt);
        }).ToList());
    }

    [HttpPost("request")]
    public async Task<ActionResult<FriendDto>> SendRequest([FromBody] FriendRequestRequest req, CancellationToken ct)
    {
        var me = User.GetUserId();
        if (string.IsNullOrWhiteSpace(req.AddresseeUserId) || req.AddresseeUserId == me)
            return BadRequest(new { message = "Invalid addressee." });

        var addressee = await _db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == req.AddresseeUserId, ct);
        if (addressee is null) return NotFound(new { message = "That player hasn't joined VersusConnect." });

        await _profiles.EnsureAsync(me, ct);

        // Either direction counts — no double-friend rows. If they already
        // sent the request, this call auto-accepts on the caller's behalf.
        var existing = await _db.Friendships.FirstOrDefaultAsync(f =>
            (f.RequesterUserId == me && f.AddresseeUserId == req.AddresseeUserId)
            || (f.RequesterUserId == req.AddresseeUserId && f.AddresseeUserId == me), ct);
        if (existing != null)
        {
            if (existing.Status == FriendshipStatus.Pending && existing.AddresseeUserId == me)
            {
                existing.Status = FriendshipStatus.Accepted;
                existing.RespondedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
            return Ok(await ToDtoAsync(existing, me, ct));
        }

        var friendship = new Friendship
        {
            RequesterUserId = me,
            AddresseeUserId = req.AddresseeUserId,
            Status = FriendshipStatus.Pending,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Friendships.Add(friendship);
        await _db.SaveChangesAsync(ct);
        return Ok(await ToDtoAsync(friendship, me, ct));
    }

    [HttpPost("{friendshipId:long}/accept")]
    public async Task<IActionResult> Accept(long friendshipId, CancellationToken ct)
    {
        var me = User.GetUserId();
        var f = await _db.Friendships.FirstOrDefaultAsync(x => x.FriendshipId == friendshipId, ct);
        if (f is null) return NotFound();
        if (f.AddresseeUserId != me) return Forbid();
        if (f.Status != FriendshipStatus.Pending) return NoContent();
        f.Status = FriendshipStatus.Accepted;
        f.RespondedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{friendshipId:long}/decline")]
    public async Task<IActionResult> Decline(long friendshipId, CancellationToken ct)
    {
        var me = User.GetUserId();
        var f = await _db.Friendships.FirstOrDefaultAsync(x => x.FriendshipId == friendshipId, ct);
        if (f is null) return NotFound();
        if (f.AddresseeUserId != me) return Forbid();
        f.Status = FriendshipStatus.Declined;
        f.RespondedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{friendshipId:long}")]
    public async Task<IActionResult> Remove(long friendshipId, CancellationToken ct)
    {
        var me = User.GetUserId();
        var f = await _db.Friendships.FirstOrDefaultAsync(x => x.FriendshipId == friendshipId, ct);
        if (f is null) return NotFound();
        if (f.RequesterUserId != me && f.AddresseeUserId != me) return Forbid();
        _db.Friendships.Remove(f);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<FriendDto> ToDtoAsync(Friendship f, string me, CancellationToken ct)
    {
        var otherId = f.RequesterUserId == me ? f.AddresseeUserId : f.RequesterUserId;
        var p = await _db.PlayerProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == otherId, ct);
        return new FriendDto(
            f.FriendshipId, otherId,
            p?.DisplayName ?? "(unknown)",
            _avatars.Resolve(p?.AvatarObjectKey),
            f.Status, f.AddresseeUserId == me, f.CreatedAt, f.RespondedAt);
    }
}
