namespace Tripoley.Engine;

public static class PokerEvaluator
{
    private const int HandSize = 5;

    public static PokerHandRank Evaluate(IReadOnlyList<Card> five)
    {
        ArgumentNullException.ThrowIfNull(five);
        if (five.Count != HandSize)
            throw new ArgumentException($"A poker hand must have exactly {HandSize} cards.", nameof(five));

        bool isFlush = five.Select(card => card.Suit).Distinct().Count() == 1;
        Rank? straightHigh = StraightHigh(five);

        List<IGrouping<Rank, Card>> groups = [.. five
            .GroupBy(card => card.Rank)
            .OrderByDescending(group => group.Count())
            .ThenByDescending(group => group.Key)];

        int[] counts = [.. groups.Select(group => group.Count())];
        Rank[] ranksByGroup = [.. groups.Select(group => group.Key)];

        if (straightHigh is { } straightFlushHigh && isFlush)
            return new PokerHandRank(PokerCategory.StraightFlush, [straightFlushHigh]);

        if (counts[0] == 4)
            return new PokerHandRank(PokerCategory.FourOfAKind, ranksByGroup);

        if (counts[0] == 3 && counts[1] == 2)
            return new PokerHandRank(PokerCategory.FullHouse, ranksByGroup);

        if (isFlush)
            return new PokerHandRank(PokerCategory.Flush, RanksDescending(five));

        if (straightHigh is { } high)
            return new PokerHandRank(PokerCategory.Straight, [high]);

        if (counts[0] == 3)
            return new PokerHandRank(PokerCategory.ThreeOfAKind, ranksByGroup);

        if (counts[0] == 2 && counts[1] == 2)
            return new PokerHandRank(PokerCategory.TwoPair, ranksByGroup);

        if (counts[0] == 2)
            return new PokerHandRank(PokerCategory.Pair, ranksByGroup);

        return new PokerHandRank(PokerCategory.HighCard, RanksDescending(five));
    }

    private static Rank? StraightHigh(IReadOnlyList<Card> cards)
    {
        List<Rank> ranks = [.. cards.Select(card => card.Rank).Distinct().OrderBy(rank => rank)];
        if (ranks.Count != HandSize) return null;

        if (ranks is [Rank.Two, Rank.Three, Rank.Four, Rank.Five, Rank.Ace])
            return Rank.Five;

        for (int i = 1; i < ranks.Count; i++)
            if ((int)ranks[i] != (int)ranks[i - 1] + 1) return null;

        return ranks[^1];
    }

    private static IReadOnlyList<Rank> RanksDescending(IReadOnlyList<Card> cards) =>
        [.. cards.Select(card => card.Rank).OrderByDescending(rank => rank)];
}
