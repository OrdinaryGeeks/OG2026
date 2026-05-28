using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Engine.Hearts;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.ShuffleUp.Hubs;

/// <summary>
/// Real-time entry point for Hearts. Hands are private, so state is pushed
/// per-connection by the registry. The hub owns connection identity + rule
/// reporting; all logic lives in <see cref="HeartsTableRegistry"/>. Clients
/// receive <c>HeartsState</c> and <c>Error</c>.
/// </summary>
[Authorize]
public class HeartsHub : Hub
{
    private readonly HeartsTableRegistry _registry;

    public HeartsHub(HeartsTableRegistry registry) => _registry = registry;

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

    public Task PassCards(string tableId, string[] cardCodes) =>
        Run(tableId, id => _registry.PassCardsAsync(id, UserId, cardCodes));

    public Task PlayCard(string tableId, string cardCode) =>
        Run(tableId, id => _registry.PlayCardAsync(id, UserId, cardCode));

    private async Task Run(string tableId, Func<Guid, Task> action)
    {
        if (!Guid.TryParse(tableId, out var id)) { await Fail("Invalid table id."); return; }
        try { await action(id); }
        catch (HeartsRuleException ex) { await Fail(ex.Message); }
    }

    private Task Fail(string message) => Clients.Caller.SendAsync("Error", message);
}
