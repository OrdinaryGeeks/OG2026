using System.Text.Json;
using System.Text.Json.Nodes;
using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// CRUD for envelopes scoped to a single game. Mirrors rest-api.md §3.
/// </summary>
[ApiController]
[Route("api/arcade/v1/games/{gameSlug}/datafiles")]
public class DataFilesController : ControllerBase
{
    private readonly ArcadeDbContext _db;
    private readonly IEnvelopeValidator _validator;

    public DataFilesController(ArcadeDbContext db, IEnvelopeValidator validator)
    {
        _db = db;
        _validator = validator;
    }

    // -----------------------------------------------------------------------
    // GET list
    // -----------------------------------------------------------------------
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<EnvelopeSummaryDto>>> List(
        string gameSlug,
        [FromQuery] string? kind,
        [FromQuery] string[]? tag,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool include = false,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 200) pageSize = 50;

        var game = await _db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Slug == gameSlug, ct);
        if (game is null) return Problems.NotFound("Game");

        var query = _db.DataFiles.AsNoTracking().Where(d => d.GameId == game.Id);
        if (!string.IsNullOrWhiteSpace(kind)) query = query.Where(d => d.Kind == kind);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(d => d.Name != null && EF.Functions.Like(d.Name, $"%{q}%"));

        // Tag filter: TagsJson is "[\"a\",\"b\"]". For simplicity we use LIKE with quoted tag.
        // OPENJSON would be cleaner but requires raw SQL; this is fine for typical tag counts.
        if (tag is not null)
        {
            foreach (var t in tag)
            {
                var probe = $"%\"{t}\"%";
                query = query.Where(d => d.TagsJson != null && EF.Functions.Like(d.TagsJson, probe));
            }
        }

        var total = await query.LongCountAsync(ct);
        var rows = await query
            .OrderBy(d => d.Kind).ThenBy(d => d.EnvelopeId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        if (include)
        {
            // Return full payloads; client opts in via ?include=true.
            // We return raw envelopes (parsed JSON nodes) so the consumer gets the original shape.
            var payloads = rows.Select(r => JsonNode.Parse(r.PayloadJson)!).ToList();
            return Ok(new PagedResult<JsonNode>(payloads, page, pageSize, total));
        }

        var summaries = rows.Select(d => new EnvelopeSummaryDto(
            d.Id, d.Kind, d.EnvelopeId, d.Name, d.Version,
            ParseTags(d.TagsJson),
            d.CreatedAt, d.UpdatedAt)).ToList();
        return Ok(new PagedResult<EnvelopeSummaryDto>(summaries, page, pageSize, total));
    }

    // -----------------------------------------------------------------------
    // GET one
    // -----------------------------------------------------------------------
    [HttpGet("{kind}/{envelopeId}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(string gameSlug, string kind, string envelopeId, CancellationToken ct)
    {
        var row = await FindAsync(gameSlug, kind, envelopeId, ct);
        if (row is null) return Problems.NotFound("DataFile");
        return Content(row.PayloadJson, "application/json");
    }

    // -----------------------------------------------------------------------
    // POST create
    // -----------------------------------------------------------------------
    [HttpPost]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Create(string gameSlug, CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var game = await _db.Games.FirstOrDefaultAsync(g => g.Slug == gameSlug, ct);
        if (game is null) return Problems.NotFound("Game");

        var raw = await ReadBodyAsync();
        var (parsed, result) = _validator.ValidateString(raw);
        if (!result.IsValid) return Problems.Validation(result.Failures);
        if (parsed is null) return Problems.Validation("$", "Empty body.");

        var kind = parsed["kind"]!.GetValue<string>();
        var envelopeId = parsed["id"]!.GetValue<string>();

        // Uniqueness check before insert (the unique filtered index will also reject).
        var exists = await _db.DataFiles.AsNoTracking()
            .AnyAsync(d => d.GameId == game.Id && d.Kind == kind && d.EnvelopeId == envelopeId, ct);
        if (exists) return Problems.Conflict($"DataFile of kind '{kind}' with id '{envelopeId}' already exists.");

        // Server sets version=1 and stamps timestamps.
        parsed["version"] = 1;
        parsed["gameId"] = game.Slug; // envelope's gameId is the slug; DB FK is the GUID
        parsed["createdAt"] = DateTime.UtcNow;
        parsed["updatedAt"] = parsed["createdAt"];

        var row = new DataFile
        {
            GameId = game.Id,
            Kind = kind,
            EnvelopeId = envelopeId,
            Name = parsed["name"]?.GetValue<string>(),
            Version = 1,
            TagsJson = parsed["tags"]?.ToJsonString(),
            PayloadJson = parsed.ToJsonString()
        };
        _db.DataFiles.Add(row);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get),
            new { gameSlug = game.Slug, kind, envelopeId },
            JsonNode.Parse(row.PayloadJson));
    }

    // -----------------------------------------------------------------------
    // PUT update (optimistic concurrency on Version)
    // -----------------------------------------------------------------------
    [HttpPut("{kind}/{envelopeId}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Update(string gameSlug, string kind, string envelopeId, CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var game = await _db.Games.FirstOrDefaultAsync(g => g.Slug == gameSlug, ct);
        if (game is null) return Problems.NotFound("Game");

        var raw = await ReadBodyAsync();
        var (parsed, result) = _validator.ValidateString(raw);
        if (!result.IsValid) return Problems.Validation(result.Failures);
        if (parsed is null) return Problems.Validation("$", "Empty body.");

        // Verify URL params match the body.
        var bodyKind = parsed["kind"]!.GetValue<string>();
        var bodyId = parsed["id"]!.GetValue<string>();
        if (bodyKind != kind) return Problems.Validation("kind", $"URL kind '{kind}' != body kind '{bodyKind}'.");
        if (bodyId != envelopeId) return Problems.Validation("id", $"URL id '{envelopeId}' != body id '{bodyId}'.");

        var row = await _db.DataFiles
            .FirstOrDefaultAsync(d => d.GameId == game.Id && d.Kind == kind && d.EnvelopeId == envelopeId, ct);
        if (row is null) return Problems.NotFound("DataFile");

        // Optimistic concurrency: client must send the current version.
        var clientVersion = parsed["version"]!.GetValue<int>();
        if (clientVersion != row.Version)
        {
            return Problems.Conflict(
                $"Version mismatch: server has {row.Version}, client sent {clientVersion}. Reload and retry.");
        }

        // Bump version.
        var newVersion = row.Version + 1;
        parsed["version"] = newVersion;
        parsed["createdAt"] = row.CreatedAt;
        parsed["updatedAt"] = DateTime.UtcNow;

        row.Name = parsed["name"]?.GetValue<string>();
        row.Version = newVersion;
        row.TagsJson = parsed["tags"]?.ToJsonString();
        row.PayloadJson = parsed.ToJsonString();

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // ROWVERSION concurrency catch — another request beat us between read and save.
            return Problems.Conflict("Concurrent update detected. Reload and retry.");
        }

        return Ok(JsonNode.Parse(row.PayloadJson));
    }

    // -----------------------------------------------------------------------
    // DELETE (soft)
    // -----------------------------------------------------------------------
    [HttpDelete("{kind}/{envelopeId}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Delete(string gameSlug, string kind, string envelopeId, CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var row = await FindAsync(gameSlug, kind, envelopeId, ct);
        if (row is null) return Problems.NotFound("DataFile");
        _db.DataFiles.Remove(row);   // overridden SaveChanges turns this into a soft delete
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // -----------------------------------------------------------------------
    // POST duplicate
    // -----------------------------------------------------------------------
    [HttpPost("{kind}/{envelopeId}/duplicate")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Duplicate(
        string gameSlug, string kind, string envelopeId,
        [FromQuery] string? newId,
        CancellationToken ct)
    {
        var (_, adminError) = await this.RequireAdminAsync(_db, ct);
        if (adminError is not null) return adminError;

        var game = await _db.Games.FirstOrDefaultAsync(g => g.Slug == gameSlug, ct);
        if (game is null) return Problems.NotFound("Game");

        var src = await _db.DataFiles.AsNoTracking()
            .FirstOrDefaultAsync(d => d.GameId == game.Id && d.Kind == kind && d.EnvelopeId == envelopeId, ct);
        if (src is null) return Problems.NotFound("DataFile");

        var nextId = newId ?? $"{envelopeId}-copy-{Guid.NewGuid().ToString("n")[..6]}";
        var node = JsonNode.Parse(src.PayloadJson)!;
        node["id"] = nextId;
        node["version"] = 1;
        node["createdAt"] = DateTime.UtcNow;
        node["updatedAt"] = node["createdAt"];

        // Re-validate (id changed; everything else should still be valid).
        var (revalidated, rv) = _validator.ValidateString(node.ToJsonString());
        if (!rv.IsValid) return Problems.Validation(rv.Failures);

        var row = new DataFile
        {
            GameId = game.Id,
            Kind = kind,
            EnvelopeId = nextId,
            Name = node["name"]?.GetValue<string>(),
            Version = 1,
            TagsJson = node["tags"]?.ToJsonString(),
            PayloadJson = revalidated!.ToJsonString()
        };
        _db.DataFiles.Add(row);
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Problems.Conflict($"Envelope id '{nextId}' already exists."); }

        return CreatedAtAction(nameof(Get),
            new { gameSlug = game.Slug, kind, envelopeId = nextId },
            JsonNode.Parse(row.PayloadJson));
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------
    private async Task<DataFile?> FindAsync(string gameSlug, string kind, string envelopeId, CancellationToken ct)
    {
        return await _db.DataFiles
            .Where(d => d.Kind == kind && d.EnvelopeId == envelopeId)
            .Where(d => d.Game!.Slug == gameSlug)
            .FirstOrDefaultAsync(ct);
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

    private static string[]? ParseTags(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var arr = JsonSerializer.Deserialize<string[]>(json);
            return arr;
        }
        catch { return null; }
    }
}
