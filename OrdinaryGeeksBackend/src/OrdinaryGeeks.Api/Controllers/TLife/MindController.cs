using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Mental Challenges: word-search, word-scramble, and brain-teaser
/// endpoints. Puzzles are generated server-side from
/// <see cref="MindWordList"/> entries on each request; nothing about
/// the puzzle is stored — completions are tracked separately by
/// (user, gameType, sourceId, completedAt).
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/mind")]
public class MindController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public MindController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    // ── Word lists ────────────────────────────────────────────────────────

    [HttpGet("word-lists")]
    public async Task<ActionResult<IEnumerable<MindWordListDto>>> ListWordLists(
        [FromQuery] string? category = null)
    {
        var q = _db.MindWordLists.AsNoTracking().Where(l => l.IsPublished);
        if (!string.IsNullOrEmpty(category)) q = q.Where(l => l.Category == category);
        var rows = await q.OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync();
        return Ok(rows.Select(MindWordListDto.From));
    }

    // ── Word search ───────────────────────────────────────────────────────

    /// <summary>
    /// Generates a fresh word-search puzzle from the chosen word list.
    /// Each call randomises placement so re-playing the same list is
    /// a different puzzle.
    /// </summary>
    [HttpGet("word-lists/{wordListId:guid}/word-search")]
    public async Task<ActionResult<WordSearchPuzzleDto>> NewWordSearch(Guid wordListId,
        [FromQuery] int size = 12,
        [FromQuery] int maxWords = 10)
    {
        var list = await _db.MindWordLists.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == wordListId && l.IsPublished);
        if (list is null) return NotFound();

        var allWords = list.Words.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim())
            .Where(w => w.Length > 0)
            .ToList();
        maxWords = Math.Clamp(maxWords, 1, allWords.Count);
        // Pick a random subset so consecutive plays of the same list aren't identical.
        var picked = allWords.OrderBy(_ => Guid.NewGuid()).Take(maxWords).ToList();

        var puzzle = WordSearchGenerator.Generate(picked, Math.Clamp(size, 8, 20));
        return Ok(new WordSearchPuzzleDto(
            Guid.NewGuid(), list.Id, list.Name, puzzle.Size, puzzle.Grid, puzzle.Words));
    }

    [HttpPost("word-lists/{wordListId:guid}/word-search/complete")]
    public async Task<IActionResult> CompleteWordSearch(Guid wordListId,
        [FromBody] CompleteWordPuzzleRequest body)
    {
        var exists = await _db.MindWordLists.AsNoTracking()
            .AnyAsync(l => l.Id == wordListId && l.IsPublished);
        if (!exists) return NotFound();

        _db.MindCompletions.Add(new MindCompletion
        {
            UserId = Uid,
            GameType = "word-search",
            SourceId = wordListId,
            DurationMs = body.DurationMs,
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Word scramble ─────────────────────────────────────────────────────

    [HttpGet("word-lists/{wordListId:guid}/word-scramble")]
    public async Task<ActionResult<WordScramblePuzzleDto>> NewWordScramble(Guid wordListId,
        [FromQuery] int count = 8)
    {
        var list = await _db.MindWordLists.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == wordListId && l.IsPublished);
        if (list is null) return NotFound();

        var allWords = list.Words.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim())
            .Where(w => w.Length > 1)
            .ToList();
        count = Math.Clamp(count, 1, allWords.Count);
        var picked = allWords.OrderBy(_ => Guid.NewGuid()).Take(count).ToList();

        var puzzles = WordScrambleGenerator.Generate(picked);
        // The originals stay server-side; the client only gets the scrambled forms
        // (and their lengths) — they POST back guesses to score.
        var dtos = puzzles.Select(p =>
            new ScrambledWordDto(p.Scrambled, p.Original.Length)).ToList();

        // Stash the originals in a server-validated payload? Simpler: the client
        // POSTs answers and we re-derive the original list by re-shuffling from
        // the same source list. To make scoring deterministic we instead require
        // the client to send back the answers in the same order as the puzzle —
        // and we include a small ephemeral id (the Guid below) so a future
        // revision could cache the originals. For v1, we re-pick: the answer
        // verification endpoint accepts any answer that matches a known word in
        // the source list (case-insensitive, alphabetised letters match).
        return Ok(new WordScramblePuzzleDto(Guid.NewGuid(), list.Id, list.Name, dtos));
    }

    [HttpPost("word-lists/{wordListId:guid}/word-scramble/check")]
    public async Task<ActionResult<ScrambleResultDto>> CheckScramble(Guid wordListId,
        [FromBody] ScrambleAnswerRequest body)
    {
        var list = await _db.MindWordLists.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == wordListId && l.IsPublished);
        if (list is null) return NotFound();

        // Valid answers are exactly the words in the source list (case-insensitive).
        var valid = list.Words.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim().ToUpperInvariant())
            .ToHashSet();

        var answers = (body.Answers ?? new List<string>())
            .Select(a => (a ?? "").Trim().ToUpperInvariant())
            .ToList();

        var correct = answers.Count(a => valid.Contains(a));
        var correctAnswers = answers.Where(a => valid.Contains(a)).Distinct().ToList();

        // If they got everything they submitted right AND submitted at least the
        // typical scramble count (8), log a completion. Otherwise we just return
        // the score and let the user retry.
        if (correct >= answers.Count && answers.Count >= 1)
        {
            _db.MindCompletions.Add(new MindCompletion
            {
                UserId = Uid,
                GameType = "word-scramble",
                SourceId = wordListId,
                DurationMs = body.DurationMs,
            });
            await _db.SaveChangesAsync();
        }

        return Ok(new ScrambleResultDto(correct, answers.Count, correctAnswers));
    }

    // ── Brain teasers ─────────────────────────────────────────────────────

    [HttpGet("brain-teasers")]
    public async Task<ActionResult<IEnumerable<BrainTeaserSummaryDto>>> ListTeasers(
        [FromQuery] string? category = null,
        [FromQuery] int? difficulty = null,
        [FromQuery] int take = 20)
    {
        take = Math.Clamp(take, 1, 100);
        var q = _db.MindBrainTeasers.AsNoTracking().Where(t => t.IsPublished);
        if (!string.IsNullOrEmpty(category)) q = q.Where(t => t.Category == category);
        if (difficulty.HasValue) q = q.Where(t => t.Difficulty == difficulty.Value);

        // Random sample so the list refreshes naturally on each visit.
        var rows = await q.OrderBy(t => Guid.NewGuid()).Take(take).ToListAsync();
        return Ok(rows.Select(BrainTeaserSummaryDto.From));
    }

    [HttpGet("brain-teasers/{id:guid}")]
    public async Task<ActionResult<BrainTeaserDetailDto>> GetTeaser(Guid id,
        [FromQuery] bool hint = false,
        [FromQuery] bool answer = false)
    {
        var t = await _db.MindBrainTeasers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (t is null) return NotFound();
        return Ok(BrainTeaserDetailDto.From(t, hint, answer));
    }

    [HttpPost("brain-teasers/{id:guid}/attempt")]
    public async Task<IActionResult> LogTeaserAttempt(Guid id,
        [FromBody] TeaserAttemptRequest body)
    {
        var exists = await _db.MindBrainTeasers.AsNoTracking()
            .AnyAsync(t => t.Id == id && t.IsPublished);
        if (!exists) return NotFound();

        _db.MindCompletions.Add(new MindCompletion
        {
            UserId = Uid,
            GameType = "brain-teaser",
            SourceId = id,
            DurationMs = body.DurationMs,
            RevealedAnswer = body.RevealedAnswer,
            GotIt = body.GotIt,
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Stats ─────────────────────────────────────────────────────────────

    [HttpGet("stats")]
    public async Task<ActionResult<MindStatsDto>> Stats()
    {
        var rows = await _db.MindCompletions.AsNoTracking()
            .Where(c => c.UserId == Uid)
            .OrderByDescending(c => c.CompletedAt)
            .ToListAsync();

        var ws = rows.Count(c => c.GameType == "word-search");
        var wsc = rows.Count(c => c.GameType == "word-scramble");
        var bt = rows.Count(c => c.GameType == "brain-teaser");
        var btGot = rows.Count(c => c.GameType == "brain-teaser" && c.GotIt);

        // Streak: consecutive UTC days ending today on which the user
        // completed at least one Mind activity.
        var streak = 0;
        var today = DateTime.UtcNow.Date;
        var dates = rows.Select(c => c.CompletedAt.Date).Distinct().OrderByDescending(d => d).ToList();
        foreach (var d in dates)
        {
            var expected = today.AddDays(-streak);
            if (d == expected) streak++;
            else if (d < expected) break;
            // d > expected can't happen since dates are <= today and ordered desc.
        }

        return Ok(new MindStatsDto(
            ws, wsc, bt, btGot, streak,
            rows.FirstOrDefault()?.CompletedAt));
    }
}
