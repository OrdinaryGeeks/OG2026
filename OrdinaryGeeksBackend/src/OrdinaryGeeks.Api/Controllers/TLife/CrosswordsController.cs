using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Dtos;
using OrdinaryGeeks.TLife.Persistence;
using OrdinaryGeeks.TLife.Services;

namespace OrdinaryGeeks.Api.Controllers.TLife;

/// <summary>
/// Crosswords — three audiences in one controller:
///
/// <list type="bullet">
///   <item><b>Admins</b> generate previews, save puzzles, and publish.</item>
///   <item><b>Players</b> browse the published list and play.</item>
///   <item><b>Both</b> see their personal completion record.</item>
/// </list>
///
/// The grid isn't stored — the set of <see cref="CrosswordEntry"/> rows
/// fully describes a puzzle, and read-time projections derive cells +
/// clues from those rows.
/// </summary>
[ApiController]
[Authorize]
[Route("api/tlife/crosswords")]
public class CrosswordsController : ControllerBase
{
    private readonly TLifeDbContext _db;

    public CrosswordsController(TLifeDbContext db) => _db = db;

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    /// <summary>Time cost added to the player's recorded duration for each progressive-hint reveal.</summary>
    private const int HintPenaltyMs = 30_000;

    // ── Player: browse + play ────────────────────────────────────────────

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CrosswordPuzzleSummaryDto>>> List(
        [FromQuery] string? category = null,
        [FromQuery] int? difficulty = null)
    {
        var q = _db.CrosswordPuzzles.AsNoTracking().Where(p => p.IsPublished);
        if (!string.IsNullOrEmpty(category)) q = q.Where(p => p.Category == category);
        if (difficulty.HasValue) q = q.Where(p => p.Difficulty == difficulty.Value);

        var puzzles = await q.OrderByDescending(p => p.CreatedAt).Take(100).ToListAsync();
        var ids = puzzles.Select(p => p.Id).ToList();

        var entryCounts = await _db.CrosswordEntries.AsNoTracking()
            .Where(e => ids.Contains(e.PuzzleId))
            .GroupBy(e => e.PuzzleId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToListAsync();
        var countById = entryCounts.ToDictionary(x => x.Id, x => x.Count);

        var completions = await _db.CrosswordCompletions.AsNoTracking()
            .Where(c => c.UserId == Uid && ids.Contains(c.PuzzleId))
            .ToListAsync();
        var doneById = completions.ToDictionary(c => c.PuzzleId, c => c);

        return Ok(puzzles.Select(p => CrosswordPuzzleSummaryDto.From(
            p,
            countById.TryGetValue(p.Id, out var n) ? n : 0,
            doneById.TryGetValue(p.Id, out var c) ? c : null)));
    }

    [HttpGet("{id:guid}/play")]
    public async Task<ActionResult<CrosswordPlayDto>> Play(Guid id)
    {
        var p = await _db.CrosswordPuzzles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (p is null) return NotFound();

        var entries = await _db.CrosswordEntries.AsNoTracking()
            .Where(e => e.PuzzleId == id)
            .ToListAsync();

        // Build the cell list — every (row, col) that any entry writes into is
        // a letter cell. Cells not in this list are blocked.
        var cellSet = new Dictionary<(int r, int c), int?>();
        var numberByStart = entries.ToDictionary(e => (e.StartRow, e.StartCol), e => e.Number);
        foreach (var e in entries)
        {
            var (dr, dc) = e.Direction == "across" ? (0, 1) : (1, 0);
            for (var i = 0; i < e.Answer.Length; i++)
            {
                var r = e.StartRow + i * dr;
                var c = e.StartCol + i * dc;
                if (!cellSet.ContainsKey((r, c))) cellSet[(r, c)] = null;
            }
        }
        foreach (var kvp in numberByStart)
        {
            cellSet[(kvp.Key.StartRow, kvp.Key.StartCol)] = kvp.Value;
        }

        var cells = cellSet
            .Select(kvp => new CrosswordCellDto(kvp.Key.r, kvp.Key.c, kvp.Value))
            .OrderBy(x => x.Row).ThenBy(x => x.Col)
            .ToList();

        var clues = entries
            .OrderBy(e => e.Number).ThenBy(e => e.Direction == "across" ? 0 : 1)
            .Select(e => new CrosswordClueDto(e.Number, e.Direction, e.Clue, e.Answer.Length,
                e.StartRow, e.StartCol))
            .ToList();

        return Ok(new CrosswordPlayDto(p.Id, p.Name, p.GridSize, cells, clues));
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<CrosswordCompletionResultDto>> Complete(Guid id,
        [FromBody] CompleteCrosswordRequest body)
    {
        var p = await _db.CrosswordPuzzles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsPublished);
        if (p is null) return NotFound();

        var entries = await _db.CrosswordEntries.AsNoTracking()
            .Where(e => e.PuzzleId == id)
            .ToListAsync();

        // Build expected grid from entries and check the player's grid against it.
        var expected = new Dictionary<(int r, int c), char>();
        foreach (var e in entries)
        {
            var (dr, dc) = e.Direction == "across" ? (0, 1) : (1, 0);
            for (var i = 0; i < e.Answer.Length; i++)
            {
                expected[(e.StartRow + i * dr, e.StartCol + i * dc)] = e.Answer[i];
            }
        }

        var correct = 0;
        var total = expected.Count;
        foreach (var kvp in expected)
        {
            var (r, c) = kvp.Key;
            char player = '\0';
            if (r < body.Cells.Count && c < body.Cells[r].Count)
            {
                var s = body.Cells[r][c];
                if (!string.IsNullOrEmpty(s) && s.Length == 1)
                    player = char.ToUpperInvariant(s[0]);
            }
            if (player == kvp.Value) correct++;
        }

        var solved = correct == total && total > 0;

        // Look up the draft up-front so we can read HintsUsed even on
        // unsolved attempts (clients show "hints used" in the result alert).
        var draftRow = await _db.CrosswordDrafts
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);
        var hintsUsed = draftRow?.HintsUsed ?? 0;
        var penaltyMs = hintsUsed * HintPenaltyMs;
        var adjustedDurationMs = body.DurationMs.HasValue
            ? body.DurationMs.Value + penaltyMs
            : (int?)null;

        if (solved)
        {
            var existing = await _db.CrosswordCompletions
                .FirstOrDefaultAsync(c => c.UserId == Uid && c.PuzzleId == id);
            if (existing is null)
            {
                _db.CrosswordCompletions.Add(new CrosswordCompletion
                {
                    UserId = Uid,
                    PuzzleId = id,
                    BestDurationMs = adjustedDurationMs,
                });
            }
            else
            {
                existing.Attempts += 1;
                existing.LastCompletedAt = DateTime.UtcNow;
                if (adjustedDurationMs.HasValue &&
                    (existing.BestDurationMs is null || adjustedDurationMs < existing.BestDurationMs))
                {
                    existing.BestDurationMs = adjustedDurationMs;
                }
            }

            // Solved puzzles don't need their in-progress draft anymore.
            if (draftRow != null) _db.CrosswordDrafts.Remove(draftRow);

            await _db.SaveChangesAsync();
        }

        var bestDuration = await _db.CrosswordCompletions.AsNoTracking()
            .Where(c => c.UserId == Uid && c.PuzzleId == id)
            .Select(c => c.BestDurationMs)
            .FirstOrDefaultAsync();

        return Ok(new CrosswordCompletionResultDto(
            solved, correct, total, bestDuration, hintsUsed, penaltyMs));
    }

    // ── Drafts (resume-in-progress) ──────────────────────────────────────

    /// <summary>Returns the caller's current draft for this puzzle, or 204 if none.</summary>
    [HttpGet("{id:guid}/draft")]
    public async Task<ActionResult<CrosswordDraftDto>> GetDraft(Guid id)
    {
        var exists = await _db.CrosswordPuzzles.AsNoTracking()
            .AnyAsync(p => p.Id == id && p.IsPublished);
        if (!exists) return NotFound();

        var draft = await _db.CrosswordDrafts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);
        if (draft is null) return NoContent();

        IList<IList<string>> cells;
        try
        {
            cells = JsonSerializer.Deserialize<List<List<string>>>(draft.CellsJson)
                ?.Cast<IList<string>>().ToList() ?? new List<IList<string>>();
        }
        catch
        {
            // Bad rows shouldn't 500 the play endpoint — treat as no draft
            // and let the user start fresh.
            return NoContent();
        }
        return Ok(new CrosswordDraftDto(id, cells, draft.HintsUsed,
            ParseRevealed(draft.RevealedCellsJson), draft.UpdatedAt));
    }

    /// <summary>Upsert the caller's draft for this puzzle. Idempotent; debounce on the client.</summary>
    [HttpPut("{id:guid}/draft")]
    public async Task<ActionResult<CrosswordDraftDto>> SaveDraft(Guid id,
        [FromBody] SaveDraftRequest body)
    {
        var exists = await _db.CrosswordPuzzles.AsNoTracking()
            .AnyAsync(p => p.Id == id && p.IsPublished);
        if (!exists) return NotFound();

        var cells = body.Cells ?? new List<IList<string>>();
        var json = JsonSerializer.Serialize(cells);
        var draft = await _db.CrosswordDrafts
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);
        if (draft is null)
        {
            draft = new CrosswordDraft
            {
                UserId = Uid,
                PuzzleId = id,
                CellsJson = json,
            };
            _db.CrosswordDrafts.Add(draft);
        }
        else
        {
            draft.CellsJson = json;
            draft.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return Ok(new CrosswordDraftDto(id, cells, draft.HintsUsed,
            ParseRevealed(draft.RevealedCellsJson), draft.UpdatedAt));
    }

    /// <summary>
    /// Reveal the correct letter at the given (row, col) and bump the
    /// caller's hint counter on this puzzle. Each hint adds
    /// <c>HintPenaltyMs</c> to the player's final recorded duration
    /// when the puzzle is solved.
    /// </summary>
    [HttpPost("{id:guid}/hint")]
    public async Task<ActionResult<HintResponseDto>> RequestHint(Guid id,
        [FromBody] RequestHintRequest body)
    {
        var puzzle = await _db.CrosswordPuzzles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.IsPublished);
        if (puzzle is null) return NotFound();

        // Find the entry whose answer covers (row, col) — there's always at
        // least one for any letter cell, so we just need to read off the
        // correct character at the right offset.
        var entries = await _db.CrosswordEntries.AsNoTracking()
            .Where(e => e.PuzzleId == id)
            .ToListAsync();
        char? letter = null;
        foreach (var e in entries)
        {
            var (dr, dc) = e.Direction == "across" ? (0, 1) : (1, 0);
            for (var i = 0; i < e.Answer.Length; i++)
            {
                if (e.StartRow + i * dr == body.Row && e.StartCol + i * dc == body.Col)
                {
                    letter = e.Answer[i];
                    break;
                }
            }
            if (letter.HasValue) break;
        }
        if (!letter.HasValue)
            return BadRequest(new { error = "That cell isn't part of any answer." });

        // Bump hint counter on the draft (create one if needed). We also
        // pre-fill the revealed letter in the draft's cells so that even if
        // the player closes the page before the next autosave they don't
        // lose the hint they paid for.
        var draft = await _db.CrosswordDrafts
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);
        var key = $"{body.Row},{body.Col}";

        if (draft is null)
        {
            var emptyCells = new List<IList<string>>();
            for (var r = 0; r < puzzle.GridSize; r++)
                emptyCells.Add(Enumerable.Repeat("", puzzle.GridSize).Cast<string>().ToList());
            emptyCells[body.Row][body.Col] = letter.Value.ToString();
            draft = new CrosswordDraft
            {
                UserId = Uid,
                PuzzleId = id,
                CellsJson = JsonSerializer.Serialize(emptyCells),
                HintsUsed = 1,
                RevealedCellsJson = JsonSerializer.Serialize(new[] { key }),
            };
            _db.CrosswordDrafts.Add(draft);
        }
        else
        {
            try
            {
                var cells = JsonSerializer.Deserialize<List<List<string>>>(draft.CellsJson)
                            ?? new List<List<string>>();
                while (cells.Count <= body.Row)
                    cells.Add(Enumerable.Repeat("", puzzle.GridSize).Cast<string>().ToList());
                while (cells[body.Row].Count <= body.Col)
                    cells[body.Row].Add("");
                cells[body.Row][body.Col] = letter.Value.ToString();
                draft.CellsJson = JsonSerializer.Serialize(cells);
            }
            catch
            {
                // If the existing JSON is malformed, leave it alone — the
                // hint count still bumps and the client will rewrite the
                // grid on its next autosave.
            }
            var revealed = ParseRevealed(draft.RevealedCellsJson);
            // Re-revealing the same cell shouldn't double-charge.
            var alreadyRevealed = revealed.Contains(key);
            if (!alreadyRevealed)
            {
                revealed.Add(key);
                draft.RevealedCellsJson = JsonSerializer.Serialize(revealed);
                draft.HintsUsed += 1;
            }
            draft.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();

        return Ok(new HintResponseDto(
            body.Row, body.Col, letter.Value.ToString(),
            draft.HintsUsed, HintPenaltyMs));
    }

    /// <summary>
    /// Reveal every cell in the entry identified by (Number, Direction).
    /// Charges <c>HintPenaltyMs</c> for each cell that was empty before
    /// the call — already-filled cells are free. Useful when the player
    /// is stuck on a clue and would rather skip the word entirely.
    /// </summary>
    [HttpPost("{id:guid}/hint-word")]
    public async Task<ActionResult<HintWordResponseDto>> RequestHintWord(Guid id,
        [FromBody] RequestHintWordRequest body)
    {
        var puzzle = await _db.CrosswordPuzzles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.IsPublished);
        if (puzzle is null) return NotFound();

        var dir = body.Direction == "down" ? "down" : "across";
        var entry = await _db.CrosswordEntries.AsNoTracking()
            .FirstOrDefaultAsync(e => e.PuzzleId == id && e.Number == body.Number && e.Direction == dir);
        if (entry is null)
            return BadRequest(new { error = $"No {dir} entry numbered {body.Number}." });

        var (dr, dc) = entry.Direction == "across" ? (0, 1) : (1, 0);
        var wordCells = new List<RevealedCellDto>(entry.Answer.Length);
        for (var i = 0; i < entry.Answer.Length; i++)
        {
            wordCells.Add(new RevealedCellDto(
                entry.StartRow + i * dr,
                entry.StartCol + i * dc,
                entry.Answer[i].ToString()));
        }

        var draft = await _db.CrosswordDrafts
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);

        // Build / re-load the per-cell state so we can decide which cells
        // are newly revealed (and therefore chargeable).
        var revealed = draft != null ? ParseRevealed(draft.RevealedCellsJson) : new List<string>();
        var revealedSet = new HashSet<string>(revealed);

        // Re-load the player's current cells so already-filled letters
        // don't get charged either — a hint is "I didn't know this letter
        // and I'm willing to pay".
        List<List<string>> currentCells;
        if (draft != null)
        {
            try
            {
                currentCells = JsonSerializer.Deserialize<List<List<string>>>(draft.CellsJson)
                               ?? new List<List<string>>();
            }
            catch { currentCells = new List<List<string>>(); }
        }
        else
        {
            currentCells = new List<List<string>>();
        }
        // Make sure the grid is at least the puzzle size.
        while (currentCells.Count < puzzle.GridSize)
            currentCells.Add(Enumerable.Repeat("", puzzle.GridSize).Cast<string>().ToList());
        for (var r = 0; r < currentCells.Count; r++)
            while (currentCells[r].Count < puzzle.GridSize) currentCells[r].Add("");

        var newlyRevealed = 0;
        foreach (var cell in wordCells)
        {
            var key = $"{cell.Row},{cell.Col}";
            var alreadyHadRightLetter =
                currentCells[cell.Row][cell.Col].Equals(cell.Letter, StringComparison.OrdinalIgnoreCase);
            currentCells[cell.Row][cell.Col] = cell.Letter;
            // Charge once per newly-revealed cell. We treat "the player had
            // the wrong letter there" as a reveal too, since the hint just
            // overwrote their guess with the correct answer.
            if (!alreadyHadRightLetter && !revealedSet.Contains(key))
            {
                revealedSet.Add(key);
                newlyRevealed += 1;
            }
        }

        if (draft is null)
        {
            draft = new CrosswordDraft
            {
                UserId = Uid,
                PuzzleId = id,
                CellsJson = JsonSerializer.Serialize(currentCells),
                HintsUsed = newlyRevealed,
                RevealedCellsJson = JsonSerializer.Serialize(revealedSet.ToList()),
            };
            _db.CrosswordDrafts.Add(draft);
        }
        else
        {
            draft.CellsJson = JsonSerializer.Serialize(currentCells);
            draft.HintsUsed += newlyRevealed;
            draft.RevealedCellsJson = JsonSerializer.Serialize(revealedSet.ToList());
            draft.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();

        return Ok(new HintWordResponseDto(
            wordCells, newlyRevealed, draft.HintsUsed, HintPenaltyMs));
    }

    private static List<string> ParseRevealed(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<string>();
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch
        {
            return new List<string>();
        }
    }

    [HttpDelete("{id:guid}/draft")]
    public async Task<IActionResult> ClearDraft(Guid id)
    {
        var draft = await _db.CrosswordDrafts
            .FirstOrDefaultAsync(d => d.UserId == Uid && d.PuzzleId == id);
        if (draft is null) return NoContent();
        _db.CrosswordDrafts.Remove(draft);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Admin: builder ────────────────────────────────────────────────────

    /// <summary>
    /// Runs the layout algorithm on the supplied source and returns the
    /// result without persisting anything. The admin can call this
    /// repeatedly while iterating on the word list. Format of source:
    /// one entry per line, <c>WORD: clue</c> (also accepts <c>,</c>,
    /// <c>|</c>, or tab as the separator).
    /// </summary>
    [HttpPost("admin/generate")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public ActionResult<GenerateCrosswordResultDto> Generate(
        [FromBody] GenerateCrosswordRequest body)
    {
        var pairs = ParseSource(body.Source).ToList();
        if (pairs.Count == 0)
            return BadRequest(new { error = "No valid word/clue pairs found." });

        var result = CrosswordGenerator.Generate(pairs, body.GridSize);
        return Ok(new GenerateCrosswordResultDto(
            result.GridSize,
            result.Entries.Select(e => new PlacedWordDto(
                e.Answer, e.Clue, e.StartRow, e.StartCol, e.Direction, e.Number)).ToList(),
            result.Dropped));
    }

    [HttpPost("admin")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<ActionResult<CrosswordPuzzleSummaryDto>> Save(
        [FromBody] SaveCrosswordRequest body)
    {
        if (body.Entries.Count == 0)
            return BadRequest(new { error = "At least one entry is required." });

        var puzzle = new CrosswordPuzzle
        {
            Name = body.Name.Trim(),
            Description = (body.Description ?? "").Trim(),
            Category = string.IsNullOrWhiteSpace(body.Category) ? "general" : body.Category.Trim(),
            Difficulty = Math.Clamp(body.Difficulty, 1, 5),
            GridSize = Math.Clamp(body.GridSize, 8, 25),
            CreatedByUserId = Uid,
            IsPublished = body.IsPublished,
        };
        foreach (var p in body.Entries)
        {
            puzzle.Entries.Add(new CrosswordEntry
            {
                PuzzleId = puzzle.Id,
                Answer = (p.Answer ?? "").ToUpperInvariant(),
                Clue = p.Clue ?? string.Empty,
                StartRow = p.StartRow,
                StartCol = p.StartCol,
                Direction = p.Direction == "down" ? "down" : "across",
                Number = p.Number,
            });
        }
        _db.CrosswordPuzzles.Add(puzzle);
        await _db.SaveChangesAsync();
        return Ok(CrosswordPuzzleSummaryDto.From(puzzle, puzzle.Entries.Count, null));
    }

    [HttpGet("admin")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<ActionResult<IEnumerable<CrosswordPuzzleSummaryDto>>> ListAll()
    {
        var puzzles = await _db.CrosswordPuzzles.AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
        var ids = puzzles.Select(p => p.Id).ToList();
        var counts = (await _db.CrosswordEntries.AsNoTracking()
            .Where(e => ids.Contains(e.PuzzleId))
            .GroupBy(e => e.PuzzleId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToListAsync())
            .ToDictionary(x => x.Id, x => x.Count);
        return Ok(puzzles.Select(p => CrosswordPuzzleSummaryDto.From(
            p, counts.TryGetValue(p.Id, out var c) ? c : 0, null)));
    }

    [HttpPatch("admin/{id:guid}")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> UpdateMeta(Guid id,
        [FromBody] SaveCrosswordRequest body)
    {
        var p = await _db.CrosswordPuzzles.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(body.Name)) p.Name = body.Name.Trim();
        if (body.Description != null) p.Description = body.Description.Trim();
        if (!string.IsNullOrWhiteSpace(body.Category)) p.Category = body.Category.Trim();
        p.Difficulty = Math.Clamp(body.Difficulty, 1, 5);
        p.IsPublished = body.IsPublished;
        p.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("admin/{id:guid}")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var p = await _db.CrosswordPuzzles.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        _db.CrosswordPuzzles.Remove(p);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static IEnumerable<WordClue> ParseSource(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) yield break;
        var seps = new[] { ':', ',', '|', '\t' };
        foreach (var rawLine in source.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            var sepIdx = line.IndexOfAny(seps);
            if (sepIdx <= 0) continue;
            var word = line[..sepIdx].Trim();
            var clue = line[(sepIdx + 1)..].Trim();
            if (word.Length == 0 || clue.Length == 0) continue;
            yield return new WordClue(word, clue);
        }
    }
}
