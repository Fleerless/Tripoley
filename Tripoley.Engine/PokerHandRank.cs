namespace Tripoley.Engine;

public enum PokerCategory
{
    HighCard,
    Pair,
    TwoPair,
    ThreeOfAKind,
    Straight,
    Flush,
    FullHouse,
    FourOfAKind,
    StraightFlush
}

public sealed record PokerHandRank(PokerCategory Category, IReadOnlyList<Rank> Tiebreakers)
    : IComparable<PokerHandRank>
{
    public int CompareTo(PokerHandRank? other)
    {
        if (other is null) return 1;

        int byCategory = Category.CompareTo(other.Category);
        if (byCategory != 0) return byCategory;

        int shared = Math.Min(Tiebreakers.Count, other.Tiebreakers.Count);
        for (int i = 0; i < shared; i++)
        {
            int byRank = Tiebreakers[i].CompareTo(other.Tiebreakers[i]);
            if (byRank != 0) return byRank;
        }
        return Tiebreakers.Count.CompareTo(other.Tiebreakers.Count);
    }
}
