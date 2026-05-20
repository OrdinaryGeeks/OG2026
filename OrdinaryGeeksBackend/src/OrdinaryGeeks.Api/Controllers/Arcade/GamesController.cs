using System.Text.Json.Nodes;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

[ApiController]
[Route("api/arcade/v1/games")]
public class GamesController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly IEnvelopeValidator _validator;

    public GamesController(ArcadeDbContext db, IEnvelopeValidator validator)
    {
        _db = db;
        _validator = validator;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List([FromQuery] string? mode, CancellationToken ct)
    {
        var q = _db.Games.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mode))
            q = q.Where(g => EF.Functions.Like(g.SupportedModes, $"%{mode}%"));

        var rows = await q.OrderBy(g => g.DisplayName).ToListAsync(ct);
        var items = rows.Select(g => new
        {
            id = g.Id,
            slug = g.Slug,
            displayName = g.DisplayName,
            supportedModes = g.SupportedModes.Split(',', StringSplitOptions.RemoveEmptyEntries),
            hasCampaign = g.HasCampaign,
            campaignSupportsMultiplayer = g.CampaignSupportsMultiplayer,
            minPlayers = g.MinPlayers,
            maxPlayers = g.MaxPlayers
        });
        return Ok(items);
    }

    [HttpGet("{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        var g = await _db.Games.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, ct);
        if (g is null) return Problems.NotFound("Game");
        if (!string.IsNullOrEmpty(g.ManifestJson))
            return Content(g.ManifestJson, "application/json");
        // No manifest envelope yet — synthesize a minimal one from the row.
        return Ok(new
        {
            schema = "arcadeforge.v1",
            kind = "GameManifest",
            id = g.Slug,
            version = 1,
            data = new
            {
                gameId = g.Slug,
                displayName = g.DisplayName,
                supportedModes = g.SupportedModes.Split(',', StringSplitOptions.RemoveEmptyEntries),
                files = new { }
            }
        });
    }

    [HttpPost]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        // Defense-in-depth: the [Authorize(Policy="Admin")] above accepts any
        // JWT carrying Role=admin, but a JWT issued before the player was
        // demoted remains valid until expiry (up to an hour). Re-check the
        // current PlayerProfile.IsAdmin so a recently-demoted admin can't
        // continue creating games until their session naturally expires.
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var raw = await ReadBodyAsync();
        var (parsed, result) = _validator.ValidateString(raw);
        if (!result.IsValid) return Problems.Validation(result.Failures);
        if (parsed?["kind"]?.GetValue<string>() != "GameManifest")
            return Problems.Validation("kind", "POST /games requires a GameManifest envelope.");

        var data = parsed!["data"]!;
        var slug = data["gameId"]!.GetValue<string>();
        if (await _db.Games.AnyAsync(g => g.Slug == slug, ct))
            return Problems.Conflict($"Game with slug '{slug}' already exists.");

        var modes = (data["supportedModes"]?.AsArray() ?? new JsonArray())
            .Select(n => n!.GetValue<string>());
        var supportedModesCsv = string.Join(",", modes);

        var game = new Game
        {
            Slug = slug,
            DisplayName = data["displayName"]!.GetValue<string>(),
            Description = data["description"]?.GetValue<string>(),
            SupportedModes = supportedModesCsv,
            HasCampaign = data["hasCampaign"]?.GetValue<bool>() ?? false,
            CampaignSupportsMultiplayer = data["campaignSupportsMultiplayer"]?.GetValue<bool>() ?? false,
            MinPlayers = data["minPlayers"]?.GetValue<int>() ?? 1,
            MaxPlayers = data["maxPlayers"]?.GetValue<int>() ?? 1,
            ManifestJson = parsed.ToJsonString()
        };
        _db.Games.Add(game);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { slug = game.Slug }, JsonNode.Parse(game.ManifestJson!));
    }

    [HttpPut("{slug}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Update(string slug, CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var game = await _db.Games.FirstOrDefaultAsync(g => g.Slug == slug, ct);
        if (game is null) return Problems.NotFound("Game");

        var raw = await ReadBodyAsync();
        var (parsed, result) = _validator.ValidateString(raw);
        if (!result.IsValid) return Problems.Validation(result.Failures);
        if (parsed?["kind"]?.GetValue<string>() != "GameManifest")
            return Problems.Validation("kind", "PUT /games/{slug} requires a GameManifest envelope.");

        var data = parsed!["data"]!;
        var modes = (data["supportedModes"]?.AsArray() ?? new JsonArray()).Select(n => n!.GetValue<string>());
        game.DisplayName = data["displayName"]!.GetValue<string>();
        game.Description = data["description"]?.GetValue<string>();
        game.SupportedModes = string.Join(",", modes);
        game.HasCampaign = data["hasCampaign"]?.GetValue<bool>() ?? false;
        game.CampaignSupportsMultiplayer = data["campaignSupportsMultiplayer"]?.GetValue<bool>() ?? false;
        game.MinPlayers = data["minPlayers"]?.GetValue<int>() ?? 1;
        game.MaxPlayers = data["maxPlayers"]?.GetValue<int>() ?? 1;
        game.ManifestJson = parsed.ToJsonString();

        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Problems.Conflict("Concurrent update."); }

        return Ok(JsonNode.Parse(game.ManifestJson));
    }

    [HttpDelete("{slug}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Delete(string slug, CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var game = await _db.Games.FirstOrDefaultAsync(g => g.Slug == slug, ct);
        if (game is null) return Problems.NotFound("Game");
        _db.Games.Remove(game); // soft delete via overridden SaveChanges
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<string> ReadBodyAsync()
    {
        Request.EnableBuffering();
        Request.Body.Position = 0;
        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var raw = await reader.ReadToEndAsync();
        Request.Body.Position = 0;
        return raw;
    }
}
