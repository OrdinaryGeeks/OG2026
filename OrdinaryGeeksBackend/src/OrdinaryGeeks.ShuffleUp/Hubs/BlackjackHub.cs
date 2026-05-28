using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrdinaryGeeks.Shared.Auth;
using OrdinaryGeeks.ShuffleUp.Engine;
using OrdinaryGeeks.ShuffleUp.Services;

namespace OrdinaryGeeks.ShuffleUp.Hubs;

/// <summary>
/// Real-time entry point for blackjack. Thin by design: it owns SignalR group
/// membership and turns rule violations into a caller-only <c>Error</c>; all
/// game logic lives in <see cref="BlackjackTableRegistry"/>. Clients receive
/// <c>TableState</c> (redacted), <c>ChipsUpdated</c>, and <c>Error</c>.
/// </summary>
[Authorize]
public class BlackjackHub : Hub
{
    private readonly BlackjackTableRegistry _registry;

    public BlackjackHub(BlackjackTableRegistry registry) => _registry = registry;

    private string UserId => Context.User!.GetUserId();

    private static string Clean(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName.Trim();

    public override Task OnConnectedAsync()
    {
        if (Context.User?.GetUserId() is null) Context.Abort();
        return base.OnConnectedAsync();
    }

    public async Task JoinTable(string tableId, string displayName)
    {
        if (!Guid.TryParse(tableId, out var id)) { await Fail("Invalid table id."); return; }
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, BlackjackTableRegistry.GroupName(id));
            await _registry.JoinTableAsync(id, UserId, Clean(displayName));
        }
        catch (BlackjackRuleException ex) { await Fail(ex.Message); }
    }

    public async Task LeaveTable(string tableId)
    {
        if (!Guid.TryParse(tableId, out var id)) return;
        await _registry.LeaveTableAsync(id, UserId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, BlackjackTableRegistry.GroupName(id));
    }

    public Task PlaceBet(string tableId, int amount) => Run(tableId, id => _registry.PlaceBetAsync(id, UserId, amount));
    public Task Hit(string tableId) => Run(tableId, id => _registry.ActAsync(id, UserId, PlayerAction.Hit));
    public Task Stand(string tableId) => Run(tableId, id => _registry.ActAsync(id, UserId, PlayerAction.Stand));
    public Task DoubleDown(string tableId) => Run(tableId, id => _registry.ActAsync(id, UserId, PlayerAction.DoubleDown));
    public Task Split(string tableId) => Run(tableId, id => _registry.ActAsync(id, UserId, PlayerAction.Split));

    private async Task Run(string tableId, Func<Guid, Task> action)
    {
        if (!Guid.TryParse(tableId, out var id)) { await Fail("Invalid table id."); return; }
        try { await action(id); }
        catch (BlackjackRuleException ex) { await Fail(ex.Message); }
    }

    private Task Fail(string message) => Clients.Caller.SendAsync("Error", message);
}
