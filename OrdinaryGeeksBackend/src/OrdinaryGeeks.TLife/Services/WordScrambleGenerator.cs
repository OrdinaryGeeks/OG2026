namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Pure generator for word-scramble puzzles. Each word's letters are
/// shuffled with the Fisher-Yates algorithm; if shuffling produces the
/// original word back (which is statistically possible on short words)
/// we re-shuffle up to a few times before accepting.
/// </summary>
public static class WordScrambleGenerator
{
    public static IList<(string Original, string Scrambled)> Generate(
        IEnumerable<string> wordsInput, int? seed = null)
    {
        var rng = seed.HasValue ? new Random(seed.Value) : Random.Shared;

        var words = wordsInput
            .Select(w => (w ?? "").Trim().ToUpperInvariant())
            .Where(w => w.Length > 1 && w.All(char.IsLetter))
            .Distinct()
            .ToList();

        var result = new List<(string, string)>(words.Count);
        foreach (var word in words)
        {
            string scrambled = word;
            // Avoid returning the same letters in the same order. Bail
            // after a few attempts to avoid pathological loops on
            // palindrome-like inputs (very short same-letter words).
            for (var attempt = 0; attempt < 8 && scrambled == word; attempt++)
            {
                scrambled = Shuffle(word, rng);
            }
            result.Add((word, scrambled));
        }
        return result;
    }

    private static string Shuffle(string s, Random rng)
    {
        var chars = s.ToCharArray();
        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }
        return new string(chars);
    }
}
