using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Hubs;

/// <summary>
/// Real-time chat for accountability groups. Mounted at
/// <c>/hubs/tlife/group-chat</c>. On connect, the hub subscribes the
/// caller to a SignalR group per accountability-group they belong to
/// (<c>group:{guid}</c>). Sending a message persists it to
/// <see cref="GroupChatMessage"/> and fans it out to the group; the
/// REST history endpoint reads from the same table so reconnects see
/// the same messages as live subscribers.
/// </summary>
[Authorize]
public class GroupChatHub : Hub
{
    private readonly TLifeDbContext _db;
    private readonly ILogger<GroupChatHub> _log;

    public GroupChatHub(TLifeDbContext db, ILogger<GroupChatHub> log)
    {
        _db = db;
        _log = log;
    }

    private string? Uid => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    private string? DisplayName => Context.User?.FindFirstValue("displayName")
        ?? Context.User?.Identity?.Name;

    public override async Task OnConnectedAsync()
    {
        var uid = Uid;
        if (string.IsNullOrEmpty(uid))
        {
            Context.Abort();
            return;
        }

        var groupIds = await _db.GroupMemberships.AsNoTracking()
            .Where(m => m.UserId == uid)
            .Select(m => m.GroupId)
            .ToListAsync();

        foreach (var g in groupIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupChannel(g));
        }

        if (groupIds.Count > 0)
        {
            _log.LogInformation(
                "GroupChatHub: user {UserId} subscribed to {Count} group rooms",
                uid, groupIds.Count);
        }

        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Send a chat message to one accountability group. The caller must
    /// be a member; otherwise the hub throws (the connection stays open
    /// but the message is rejected).
    /// </summary>
    public async Task SendMessage(string groupId, string body)
    {
        var uid = Uid ?? throw new HubException("Not authenticated.");
        if (!Guid.TryParse(groupId, out var gid))
            throw new HubException("Invalid groupId.");

        body = (body ?? string.Empty).Trim();
        if (body.Length == 0 || body.Length > 2000)
            throw new HubException("Message body must be 1..2000 chars.");

        var membership = await _db.GroupMemberships.AsNoTracking()
            .FirstOrDefaultAsync(m => m.GroupId == gid && m.UserId == uid);
        if (membership is null)
            throw new HubException("You are not a member of that group.");

        var msg = new GroupChatMessage
        {
            GroupId = gid,
            AuthorId = uid,
            AuthorDisplayName = membership.DisplayName ?? DisplayName,
            Body = body,
        };
        _db.GroupChatMessages.Add(msg);
        await _db.SaveChangesAsync();

        await Clients.Group(GroupChannel(gid)).SendAsync(
            "OnMessage", GroupChatMessageDto.From(msg));
    }

    /// <summary>
    /// Join the live channel for one group the user already belongs to.
    /// Useful when a user joins a group during a connected session and
    /// wants live updates without reconnecting.
    /// </summary>
    public async Task JoinGroup(string groupId)
    {
        var uid = Uid ?? throw new HubException("Not authenticated.");
        if (!Guid.TryParse(groupId, out var gid))
            throw new HubException("Invalid groupId.");

        var isMember = await _db.GroupMemberships.AsNoTracking()
            .AnyAsync(m => m.GroupId == gid && m.UserId == uid);
        if (!isMember) throw new HubException("Not a member.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupChannel(gid));
    }

    public async Task LeaveGroup(string groupId)
    {
        if (!Guid.TryParse(groupId, out var gid))
            throw new HubException("Invalid groupId.");
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupChannel(gid));
    }

    public Task SetTyping(string groupId, bool isTyping)
    {
        var uid = Uid;
        if (uid is null) return Task.CompletedTask;
        if (!Guid.TryParse(groupId, out var gid)) return Task.CompletedTask;
        return Clients.OthersInGroup(GroupChannel(gid))
            .SendAsync("OnTyping", new { groupId = gid, userId = uid, isTyping });
    }

    public static string GroupChannel(Guid groupId) => $"group:{groupId:N}";
}
