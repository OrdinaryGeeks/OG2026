using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace OrdinaryGeeks.Arcade.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ArcadeDbContext _db;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(ArcadeDbContext db, ILogger<ChatHub> logger)
    {
        _db = db;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var playerId = Context.User?.GetPlayerId();
        if (playerId is null)
        {
            Context.Abort();
            return;
        }

        // Auto-subscribe to the caller's personal group.
        await Groups.AddToGroupAsync(Context.ConnectionId, $"player:{playerId}");

        // Auto-subscribe to every guild this player belongs to. Events from
        // SocialEventDispatcher.PublishGuild fan out via $"guild:{id}".
        var guildIds = await _db.GuildMembers
            .AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Select(m => m.GuildId)
            .ToListAsync();
        foreach (var g in guildIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"guild:{g}");
        }

        // Auto-subscribe to friend DM channels. Channel id is the canonical
        // pair: lower-of-(PlayerAId, PlayerBId) first. We compute it here so
        // both sides of the friendship route to the same group regardless of
        // which one initiated.
        var pid = playerId.Value;
        var friendIds = await _db.Friendships
            .AsNoTracking()
            .Where(f => f.Status == "accepted" && (f.PlayerAId == pid || f.PlayerBId == pid))
            .Select(f => f.PlayerAId == pid ? f.PlayerBId : f.PlayerAId)
            .ToListAsync();
        foreach (var other in friendIds)
        {
            var (lo, hi) = pid.CompareTo(other) < 0 ? (pid, other) : (other, pid);
            await Groups.AddToGroupAsync(Context.ConnectionId, $"friend:{lo}_{hi}");
        }

        if (guildIds.Count > 0 || friendIds.Count > 0)
        {
            _logger.LogInformation(
                "ChatHub: player {PlayerId} subscribed to {GuildCount} guilds, {FriendCount} friend DMs",
                pid, guildIds.Count, friendIds.Count);
        }

        await base.OnConnectedAsync();
    }

    public async Task SendMessage(string channel, string body)
    {
        var playerId = Context.User?.GetPlayerId();
        if (playerId is null) throw new HubException("Not authenticated.");

        body = (body ?? "").Trim();
        if (body.Length == 0 || body.Length > 2000)
            throw new HubException("Message body must be 1..2000 chars.");

        if (!IsValidChannel(channel))
            throw new HubException($"Invalid channel '{channel}'.");

        // TODO: rate limit (5 msgs / 5s per connection-channel).
        // TODO: validate the caller is a member of the channel.

        var msg = new ChatMessage
        {
            Channel = channel,
            SenderId = playerId.Value,
            Body = body
        };
        _db.ChatMessages.Add(msg);
        await _db.SaveChangesAsync();

        await Clients.Group(channel).SendAsync("OnMessageReceived", new
        {
            id = msg.Id,
            channel = msg.Channel,
            senderId = msg.SenderId,
            body = msg.Body,
            sentAt = msg.SentAt
        });
    }

    public async Task JoinChannel(string channel)
    {
        if (!IsValidChannel(channel)) throw new HubException("Invalid channel format.");
        // TODO: verify membership before joining.
        await Groups.AddToGroupAsync(Context.ConnectionId, channel);
    }

    public async Task LeaveChannel(string channel)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, channel);
    }

    public Task SetTyping(string channel, bool isTyping)
    {
        var playerId = Context.User?.GetPlayerId();
        if (playerId is null) return Task.CompletedTask;
        return Clients.OthersInGroup(channel).SendAsync("OnTyping", channel, playerId, isTyping);
    }

    public Task MarkRead(string channel, string lastMessageId)
    {
        // TODO: persist to a per-player read-cursor table (migration 002).
        return Task.CompletedTask;
    }

    private static bool IsValidChannel(string channel)
    {
        if (string.IsNullOrWhiteSpace(channel)) return false;
        if (channel == "general") return true;
        if (channel.StartsWith("guild:") || channel.StartsWith("game:") || channel.StartsWith("friend:"))
            return channel.Length > "guild:".Length;
        return false;
    }
}
