using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Engine.Poker;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.ShuffleUp.Hubs;

/// <summary>
/// Real-time entry point for poker (Hold'em and Five-Card Draw). Hole cards are
/// private, so state is pushed per-connection by the registry. The hub owns
/// connection identity + rule-violation reporting; all logic lives in
/// <see cref="PokerTableRegistry"/>. Clients receive <c>PokerState</c>,
/// <c>ChipsUpdated</c>, and <c>Error</c>.
/// </summary>
[Authorize]
public class PokerHub : Hub
{
    private readonly PokerTableRegistry _registry;

    public PokerHub(PokerTableRegistry registry) => _registry = registry;

    private string UserId => Context.User!.GetUserId();

    private static string Clean(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName.Trim();

    public override Task OnConnectedAsync()
    {
        if (Context.User?.GetUserId() is null) Context.Abort();
        return base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await _registry.DisconnectAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public Task JoinTable(string tableId, string displayName) =>
        Run(tableId, id => _registry.JoinTableAsync(id, UserId, Clean(displayName), Context.ConnectionId));

    public Task LeaveTable(string tableId) =>
        Run(tableId, id => _registry.LeaveTableAsync(id, UserId, Context.ConnectionId));

    public Task StartWithBots(string tableId) =>
        Run(tableId, id => _registry.StartWithBotsAsync(id, UserId));

    public Task Act(string tableId, string action, int amount) =>
        Run(tableId, id =>
        {
            if (!Enum.TryParse<PokerActionType>(action, ignoreCase: true, out var type))
                throw new PokerRuleException("Unknown action.");
            return _registry.ActAsync(id, UserId, type, amount);
        });

    public Task Discard(string tableId, string[] cardCodes) =>
        Run(tableId, id => _registry.DiscardAsync(id, UserId, cardCodes ?? Array.Empty<string>()));

    private async Task Run(string tableId, Func<Guid, Task> action)
    {
        if (!Guid.TryParse(tableId, out var id)) { await Fail("Invalid table id."); return; }
        try { await action(id); }
        catch (PokerRuleException ex) { await Fail(ex.Message); }
    }

    private Task Fail(string message) => Clients.Caller.SendAsync("Error", message);
}
