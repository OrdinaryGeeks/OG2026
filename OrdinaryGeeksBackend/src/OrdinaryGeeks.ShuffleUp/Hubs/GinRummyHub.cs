using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Engine.GinRummy;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.ShuffleUp.Hubs;

/// <summary>
/// Real-time entry point for Gin Rummy. Hands are private, so state is pushed
/// per-connection by the registry. The hub owns connection identity + rule
/// reporting; all logic lives in <see cref="GinRummyTableRegistry"/>. Clients
/// receive <c>GinState</c> and <c>Error</c>.
/// </summary>
[Authorize]
public class GinRummyHub : Hub
{
    private readonly GinRummyTableRegistry _registry;

    public GinRummyHub(GinRummyTableRegistry registry) => _registry = registry;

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

    public Task TakeUpcard(string tableId) =>
        Run(tableId, id => _registry.ActAsync(id, t => t.TakeUpcard(UserId)));

    public Task PassUpcard(string tableId) =>
        Run(tableId, id => _registry.ActAsync(id, t => t.PassUpcard(UserId)));

    public Task DrawStock(string tableId) =>
        Run(tableId, id => _registry.ActAsync(id, t => t.DrawStock(UserId)));

    public Task DrawDiscard(string tableId) =>
        Run(tableId, id => _registry.ActAsync(id, t => t.DrawDiscard(UserId)));

    public Task Discard(string tableId, string cardCode, bool knock) =>
        Run(tableId, id => _registry.DiscardAsync(id, UserId, cardCode, knock));

    private async Task Run(string tableId, Func<Guid, Task> action)
    {
        if (!Guid.TryParse(tableId, out var id)) { await Fail("Invalid table id."); return; }
        try { await action(id); }
        catch (GinRuleException ex) { await Fail(ex.Message); }
    }

    private Task Fail(string message) => Clients.Caller.SendAsync("Error", message);
}
