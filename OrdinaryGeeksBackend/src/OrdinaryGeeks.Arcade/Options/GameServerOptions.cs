namespace OrdinaryGeeks.Arcade.Options;

/// <summary>
/// Where the GameServer process listens. The API hands clients a wsUrl built
/// from this base when they create or join a room. In single-process dev
/// (where API is on 5080 and GameServer on 5081) this is just
/// <c>ws://localhost:5081</c>.
/// </summary>
public sealed class GameServerOptions
{
    /// <summary>e.g. <c>ws://localhost:5081</c> or <c>wss://gs.example.com</c>. No trailing slash.</summary>
    public string WsBaseUrl { get; set; } = "ws://localhost:5081";
}
