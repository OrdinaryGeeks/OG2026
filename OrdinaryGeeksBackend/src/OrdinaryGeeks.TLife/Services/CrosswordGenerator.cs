namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Lays out a list of <see cref="WordClue"/> pairs on a square grid as
/// an interlocking crossword. Approach:
///
/// <list type="number">
///   <item>Sort words longest-first.</item>
///   <item>Place the longest word horizontally in the centre row.</item>
///   <item>For each subsequent word, scan every cell of every already-placed
///   word for letter matches, compute every legal placement that shares
///   that letter, and pick the placement with the highest intersection
///   count (the most interlocking).</item>
///   <item>If no legal placement exists, drop the word from the puzzle —
///   it is returned in <see cref="GeneratedCrossword.Dropped"/> so the
///   admin can see which inputs didn't fit.</item>
/// </list>
///
/// <para>"Legal" means every cell the word writes into is either empty
/// or already contains the matching letter, the cell before and after
/// the word are empty (so we don't accidentally extend a neighbouring
/// word), and no perpendicular neighbour of a newly-written cell is
/// non-empty (so the placement doesn't create unintended two-letter
/// adjacencies).</para>
///
/// <para>After placement, entries are numbered using the standard
/// crossword convention: scan the grid in row-major order, and any cell
/// that starts an across or down entry receives the next number.</para>
/// </summary>
public static class CrosswordGenerator
{
    public static GeneratedCrossword Generate(IEnumerable<WordClue> input, int gridSize = 15)
    {
        gridSize = Math.Clamp(gridSize, 8, 25);

        var clueByWord = new Dictionary<string, string>(StringComparer.Ordinal);
        var words = new List<string>();
        foreach (var pair in input)
        {
            var w = Normalize(pair.Word);
            if (w.Length < 2 || w.Length > gridSize) continue;
            if (clueByWord.ContainsKey(w)) continue; // dedupe
            clueByWord[w] = pair.Clue?.Trim() ?? string.Empty;
            words.Add(w);
        }

        words.Sort((a, b) => b.Length.CompareTo(a.Length));

        var grid = new char[gridSize, gridSize];
        var placed = new List<Placement>();
        var dropped = new List<string>();

        if (words.Count == 0)
        {
            return new GeneratedCrossword(gridSize, new List<GeneratedEntry>(), dropped);
        }

        // Seed: longest word horizontally in the middle, centered.
        var first = words[0];
        var midRow = gridSize / 2;
        var midCol = (gridSize - first.Length) / 2;
        Write(grid, first, midRow, midCol, 0, 1);
        placed.Add(new Placement(first, midRow, midCol, "across"));

        for (var i = 1; i < words.Count; i++)
        {
            var candidate = words[i];
            Placement? best = null;
            var bestScore = -1;

            foreach (var p in placed)
            {
                var (pdr, pdc) = DirVec(p.Direction);
                var newDir = p.Direction == "across" ? "down" : "across";
                var (ndr, ndc) = DirVec(newDir);

                for (var pi = 0; pi < p.Word.Length; pi++)
                {
                    var pRow = p.Row + pi * pdr;
                    var pCol = p.Col + pi * pdc;
                    var plet = p.Word[pi];

                    for (var li = 0; li < candidate.Length; li++)
                    {
                        if (candidate[li] != plet) continue;

                        // Position candidate so its li-th letter lands on (pRow, pCol).
                        var startRow = pRow - li * ndr;
                        var startCol = pCol - li * ndc;

                        if (!CanPlace(grid, gridSize, candidate, startRow, startCol, ndr, ndc))
                            continue;

                        var score = CountIntersections(grid, candidate, startRow, startCol, ndr, ndc);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = new Placement(candidate, startRow, startCol, newDir);
                        }
                    }
                }
            }

            if (best is not null)
            {
                var (dr, dc) = DirVec(best.Direction);
                Write(grid, best.Word, best.Row, best.Col, dr, dc);
                placed.Add(best);
            }
            else
            {
                dropped.Add(candidate);
            }
        }

        // Number the placed entries in standard crossword order: row by
        // row, left to right, every cell that is the start of an across
        // and/or down entry gets the next sequence number.
        var entries = NumberAndPackage(placed, clueByWord, grid, gridSize);

        return new GeneratedCrossword(gridSize, entries, dropped);
    }

    // ── Internals ─────────────────────────────────────────────────────────

    private static string Normalize(string w)
    {
        if (string.IsNullOrWhiteSpace(w)) return string.Empty;
        var chars = w.Where(char.IsLetter).Select(char.ToUpperInvariant);
        return new string(chars.ToArray());
    }

    private static (int dr, int dc) DirVec(string dir) =>
        dir == "across" ? (0, 1) : (1, 0);

    private static bool CanPlace(char[,] grid, int n, string word,
        int r0, int c0, int dr, int dc)
    {
        var len = word.Length;
        var rEnd = r0 + (len - 1) * dr;
        var cEnd = c0 + (len - 1) * dc;
        if (r0 < 0 || c0 < 0 || rEnd < 0 || cEnd < 0) return false;
        if (r0 >= n || c0 >= n || rEnd >= n || cEnd >= n) return false;

        // Cell immediately before the start must be empty (or off-grid).
        var beforeR = r0 - dr;
        var beforeC = c0 - dc;
        if (InBounds(beforeR, beforeC, n) && grid[beforeR, beforeC] != '\0') return false;

        // Cell immediately after the end must be empty (or off-grid).
        var afterR = rEnd + dr;
        var afterC = cEnd + dc;
        if (InBounds(afterR, afterC, n) && grid[afterR, afterC] != '\0') return false;

        // Perpendicular direction — used to check neighbouring cells.
        var (pdr, pdc) = dr == 0 ? (1, 0) : (0, 1);

        for (var i = 0; i < len; i++)
        {
            var r = r0 + i * dr;
            var c = c0 + i * dc;
            var existing = grid[r, c];

            if (existing == '\0')
            {
                // Writing into a blank — the two perpendicular neighbours must be blank too,
                // otherwise we'd create an accidental adjacent letter.
                if (InBounds(r + pdr, c + pdc, n) && grid[r + pdr, c + pdc] != '\0') return false;
                if (InBounds(r - pdr, c - pdc, n) && grid[r - pdr, c - pdc] != '\0') return false;
            }
            else if (existing != word[i])
            {
                return false;
            }
            // existing == word[i] — that's an intersection, no constraint on neighbours.
        }
        return true;
    }

    private static int CountIntersections(char[,] grid, string word,
        int r0, int c0, int dr, int dc)
    {
        var count = 0;
        for (var i = 0; i < word.Length; i++)
        {
            var r = r0 + i * dr;
            var c = c0 + i * dc;
            if (grid[r, c] == word[i]) count++;
        }
        return count;
    }

    private static void Write(char[,] grid, string word, int r0, int c0, int dr, int dc)
    {
        for (var i = 0; i < word.Length; i++)
        {
            grid[r0 + i * dr, c0 + i * dc] = word[i];
        }
    }

    private static bool InBounds(int r, int c, int n) =>
        r >= 0 && r < n && c >= 0 && c < n;

    private static IList<GeneratedEntry> NumberAndPackage(
        List<Placement> placed,
        Dictionary<string, string> clueByWord,
        char[,] grid,
        int n)
    {
        // A cell starts an across entry if it has a letter, its left
        // neighbour is empty or off-grid, and its right neighbour has a
        // letter (so a single-letter "entry" isn't numbered). Same idea
        // for down entries. Each starting cell gets the next number; an
        // across and a down starting on the same cell share that number.
        var number = 0;
        var numberByCell = new Dictionary<(int r, int c), int>();
        for (var r = 0; r < n; r++)
        {
            for (var c = 0; c < n; c++)
            {
                if (grid[r, c] == '\0') continue;
                var startsAcross = (c == 0 || grid[r, c - 1] == '\0')
                                   && c + 1 < n && grid[r, c + 1] != '\0';
                var startsDown = (r == 0 || grid[r - 1, c] == '\0')
                                 && r + 1 < n && grid[r + 1, c] != '\0';
                if (startsAcross || startsDown)
                {
                    number++;
                    numberByCell[(r, c)] = number;
                }
            }
        }

        var entries = new List<GeneratedEntry>(placed.Count);
        foreach (var p in placed)
        {
            var num = numberByCell.TryGetValue((p.Row, p.Col), out var n2) ? n2 : 0;
            entries.Add(new GeneratedEntry(
                p.Word,
                clueByWord.TryGetValue(p.Word, out var clue) ? clue : string.Empty,
                p.Row, p.Col, p.Direction, num));
        }
        // Sort entries by number, then across-before-down for the same number — the
        // order admin and player UIs both want.
        entries = entries
            .OrderBy(e => e.Number)
            .ThenBy(e => e.Direction == "across" ? 0 : 1)
            .ToList();
        return entries;
    }

    private record Placement(string Word, int Row, int Col, string Direction);
}

public record WordClue(string Word, string Clue);
public record GeneratedEntry(string Answer, string Clue, int StartRow, int StartCol, string Direction, int Number);
public record GeneratedCrossword(int GridSize, IList<GeneratedEntry> Entries, IList<string> Dropped);
