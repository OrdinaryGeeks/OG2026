namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Pure generator for word-search puzzles. Picks a square grid sized
/// to comfortably hold every input word, places each word in a random
/// direction (8 directions, including reverses, configurable), and
/// fills the remaining cells with random letters.
///
/// <para>
/// The placement algorithm is "longest-first, try N random spots":
/// longer words tend to fail more if placed last, so we place them
/// first when the grid is empty. If a single word can't be placed
/// after MaxAttemptsPerWord retries it is dropped from the puzzle —
/// the caller gets the list of words actually placed in
/// <see cref="WordSearchPuzzle.Words"/>.
/// </para>
/// </summary>
public static class WordSearchGenerator
{
    private const int MaxAttemptsPerWord = 200;

    /// <summary>(deltaRow, deltaCol) pairs for the 8 directions.</summary>
    private static readonly (int dr, int dc)[] Directions =
    {
        (0, 1),   // right
        (0, -1),  // left
        (1, 0),   // down
        (-1, 0),  // up
        (1, 1),   // down-right
        (-1, -1), // up-left
        (1, -1),  // down-left
        (-1, 1),  // up-right
    };

    public static WordSearchPuzzle Generate(IEnumerable<string> wordsInput, int size = 12, int? seed = null)
    {
        var rng = seed.HasValue ? new Random(seed.Value) : Random.Shared;

        var words = wordsInput
            .Select(w => (w ?? "").Trim().ToUpperInvariant())
            .Where(w => w.Length > 0 && w.All(char.IsLetter))
            .Distinct()
            .OrderByDescending(w => w.Length)
            .ToList();

        // Make sure the grid can hold the longest word.
        var longest = words.Count == 0 ? 0 : words[0].Length;
        if (size < longest + 1) size = longest + 1;

        var grid = new char[size][];
        for (var r = 0; r < size; r++)
        {
            grid[r] = new char[size];
            for (var c = 0; c < size; c++) grid[r][c] = '\0';
        }

        var placed = new List<string>();
        foreach (var word in words)
        {
            if (TryPlace(grid, size, word, rng))
                placed.Add(word);
        }

        // Fill empty cells with random uppercase letters.
        for (var r = 0; r < size; r++)
        {
            for (var c = 0; c < size; c++)
            {
                if (grid[r][c] == '\0')
                    grid[r][c] = (char)('A' + rng.Next(26));
            }
        }

        return new WordSearchPuzzle(size, grid, placed);
    }

    private static bool TryPlace(char[][] grid, int size, string word, Random rng)
    {
        for (var attempt = 0; attempt < MaxAttemptsPerWord; attempt++)
        {
            var (dr, dc) = Directions[rng.Next(Directions.Length)];

            // Valid start positions are those where the whole word fits.
            // Compute the inclusive range and pick a uniform spot inside.
            var rMin = dr < 0 ? (word.Length - 1) : 0;
            var rMax = dr > 0 ? size - word.Length : size - 1;
            var cMin = dc < 0 ? (word.Length - 1) : 0;
            var cMax = dc > 0 ? size - word.Length : size - 1;
            if (rMin > rMax || cMin > cMax) continue;

            var r = rng.Next(rMin, rMax + 1);
            var c = rng.Next(cMin, cMax + 1);

            if (FitsAt(grid, word, r, c, dr, dc))
            {
                WriteAt(grid, word, r, c, dr, dc);
                return true;
            }
        }
        return false;
    }

    private static bool FitsAt(char[][] grid, string word, int r, int c, int dr, int dc)
    {
        for (var i = 0; i < word.Length; i++)
        {
            var ch = grid[r + i * dr][c + i * dc];
            // Empty cell is fine; existing cell must match (so crossings work).
            if (ch != '\0' && ch != word[i]) return false;
        }
        return true;
    }

    private static void WriteAt(char[][] grid, string word, int r, int c, int dr, int dc)
    {
        for (var i = 0; i < word.Length; i++)
        {
            grid[r + i * dr][c + i * dc] = word[i];
        }
    }
}

/// <summary>Result of <see cref="WordSearchGenerator.Generate"/>.</summary>
public record WordSearchPuzzle(int Size, char[][] Grid, IList<string> Words);
