namespace OrdinaryGeeks.ShuffleUp.Engine;

/// <summary>
/// A multi-deck shoe. Cards are dealt off the top; when the shoe runs low it is
/// rebuilt and reshuffled between rounds (see <see cref="MaybeReshuffle"/>). The
/// RNG is injectable so tests can deal a deterministic sequence.
/// </summary>
public sealed class Deck
{
    private readonly List<Card> _cards = new();
    private readonly int _deckCount;
    private readonly Random _rng;
    private int _next;

    public Deck(int deckCount = 6, Random? rng = null)
    {
        _deckCount = deckCount;
        _rng = rng ?? Random.Shared;
        Rebuild();
    }

    public int Remaining => _cards.Count - _next;

    private void Rebuild()
    {
        _cards.Clear();
        for (var d = 0; d < _deckCount; d++)
            foreach (var s in Enum.GetValues<Suit>())
                foreach (var r in Enum.GetValues<Rank>())
                    _cards.Add(new Card(r, s));
        Shuffle();
    }

    private void Shuffle()
    {
        for (var i = _cards.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
        _next = 0;
    }

    /// <summary>Rebuild + shuffle the shoe if penetration is past ~75%. Call this
    /// between rounds only, never mid-deal — reshuffling mid-round would put
    /// already-seen cards back in play.</summary>
    public void MaybeReshuffle()
    {
        if (Remaining < _cards.Count / 4) Rebuild();
    }

    public Card Draw()
    {
        if (Remaining <= 0) Rebuild();
        return _cards[_next++];
    }
}
