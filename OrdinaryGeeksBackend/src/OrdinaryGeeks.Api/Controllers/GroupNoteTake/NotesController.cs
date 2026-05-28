using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;
using OrdinaryGeeks.GroupNoteTake.Persistence;
using OrdinaryGeeks.GroupNoteTake.Services;
using OrdinaryGeeks.Shared.Auth;

namespace OrdinaryGeeks.Api.Controllers.GroupNoteTake;

/// <summary>
/// Shared notes inside a group. Anyone in the group can read; only the
/// author or a group owner can edit / delete.
/// </summary>
[ApiController]
[Authorize]
[Route("api/groupnotetake/groups/{groupId:guid}/notes")]
public class NotesController : ControllerBase
{
    private readonly GroupNoteTakeDbContext _db;
    private readonly GroupAccessService _access;

    public NotesController(GroupNoteTakeDbContext db, GroupAccessService access)
    {
        _db = db;
        _access = access;
    }

    public record NoteDto(
        Guid Id, Guid GroupId, string AuthorId, string AuthorDisplayName,
        string? ClassName, string Title, string Body,
        DateTime CreatedAt, DateTime UpdatedAt);
    public record CreateNoteRequest(string? ClassName, string Title, string Body);
    public record UpdateNoteRequest(string? ClassName, string Title, string Body);

    [HttpGet]
    public async Task<IActionResult> List(Guid groupId, CancellationToken ct,
        [FromQuery] string? className = null)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var q = _db.Notes.AsNoTracking().Where(n => n.GroupId == groupId);
        if (!string.IsNullOrWhiteSpace(className))
            q = q.Where(n => n.ClassName == className);

        var notes = await q
            .OrderByDescending(n => n.UpdatedAt)
            .Select(n => new NoteDto(
                n.Id, n.GroupId, n.AuthorId, n.AuthorDisplayName,
                n.ClassName, n.Title, n.Body, n.CreatedAt, n.UpdatedAt))
            .ToListAsync(ct);

        return Ok(notes);
    }

    [HttpGet("{noteId:guid}")]
    public async Task<IActionResult> Get(Guid groupId, Guid noteId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        if (!await _access.IsMemberAsync(groupId, uid, ct)) return Forbid();

        var n = await _db.Notes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == noteId && x.GroupId == groupId, ct);
        if (n is null) return NotFound();

        return Ok(new NoteDto(
            n.Id, n.GroupId, n.AuthorId, n.AuthorDisplayName,
            n.ClassName, n.Title, n.Body, n.CreatedAt, n.UpdatedAt));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid groupId, [FromBody] CreateNoteRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { error = "Title is required." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var note = new Note
        {
            GroupId = groupId,
            AuthorId = uid,
            AuthorDisplayName = User.Identity?.Name ?? mem.DisplayName,
            ClassName = string.IsNullOrWhiteSpace(req.ClassName) ? null : req.ClassName!.Trim(),
            Title = req.Title.Trim(),
            Body = req.Body ?? string.Empty,
        };
        _db.Notes.Add(note);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { groupId, noteId = note.Id },
            new NoteDto(note.Id, note.GroupId, note.AuthorId, note.AuthorDisplayName,
                note.ClassName, note.Title, note.Body, note.CreatedAt, note.UpdatedAt));
    }

    /// <summary>
    /// Update a note. POST + "edit" sub-segment so bare PUT on a resource path
    /// doesn't get eaten by IIS WebDAV (architecture doc §6).
    /// </summary>
    [HttpPost("{noteId:guid}/edit")]
    public async Task<IActionResult> Update(
        Guid groupId, Guid noteId, [FromBody] UpdateNoteRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { error = "Title is required." });

        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var note = await _db.Notes.FirstOrDefaultAsync(n => n.Id == noteId && n.GroupId == groupId, ct);
        if (note is null) return NotFound();

        // Author OR group owner can edit.
        if (note.AuthorId != uid && mem.Role != "owner") return Forbid();

        note.ClassName = string.IsNullOrWhiteSpace(req.ClassName) ? null : req.ClassName!.Trim();
        note.Title = req.Title.Trim();
        note.Body = req.Body ?? string.Empty;
        note.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new NoteDto(
            note.Id, note.GroupId, note.AuthorId, note.AuthorDisplayName,
            note.ClassName, note.Title, note.Body, note.CreatedAt, note.UpdatedAt));
    }

    [HttpPost("{noteId:guid}/delete")]
    public async Task<IActionResult> Delete(Guid groupId, Guid noteId, CancellationToken ct)
    {
        var uid = User.GetUserId();
        var mem = await _access.GetMembershipAsync(groupId, uid, ct);
        if (mem is null) return Forbid();

        var note = await _db.Notes.FirstOrDefaultAsync(n => n.Id == noteId && n.GroupId == groupId, ct);
        if (note is null) return NotFound();
        if (note.AuthorId != uid && mem.Role != "owner") return Forbid();

        _db.Notes.Remove(note);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
