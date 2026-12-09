namespace Tripoley.Api.Bots;

using Tripoley.Engine;

internal static class BestHand
{
    public static IReadOnlyList<Card> Of(IReadOnlyList<Card> cards)
    {
        List<IGrouping<Suit, Card>> flushSuits = [.. cards.GroupBy(card => card.Suit).Where(group => group.Count() >= 5)];

        Rank? bestStraightFlushHigh = null;
        IGrouping<Suit, Card>? bestStraightFlushSuit = null;
        foreach (var suited in flushSuits)
        {
            if (HighestStraight(suited.Select(card => card.Rank)) is { } high &&
                (bestStraightFlushHigh is null || high > bestStraightFlushHigh))
            {
                bestStraightFlushHigh = high;
                bestStraightFlushSuit = suited;
            }
        }
        if (bestStraightFlushHigh is { } sfHigh) return StraightCards(bestStraightFlushSuit!, sfHigh);

        List<(Rank Rank, int Count, List<Card> Cards)> byRank = [.. cards
            .GroupBy(card => card.Rank)
            .Select(group => (Rank: group.Key, Count: group.Count(), Cards: group.ToList()))
            .OrderByDescending(group => group.Count)
            .ThenByDescending(group => group.Rank)];

        var quad = byRank.FirstOrDefault(group => group.Count >= 4);
        if (quad.Count >= 4)
            return [.. quad.Cards.Take(4), .. Kickers(cards, 1, quad.Rank)];

        if (byRank[0].Count >= 3)
        {
            var pair = byRank.Where(group => group.Rank != byRank[0].Rank && group.Count >= 2)
                .OrderByDescending(group => group.Rank)
                .FirstOrDefault();
            if (pair.Count >= 2)
                return [.. byRank[0].Cards.Take(3), .. pair.Cards.Take(2)];
        }

        if (flushSuits.Count > 0)
        {
            return flushSuits
                .Select(suited => (IReadOnlyList<Card>)[.. suited.OrderByDescending(card => card.Rank).Take(5)])
                .MaxBy(PokerEvaluator.Evaluate)!;
        }

        if (HighestStraight(cards.Select(card => card.Rank)) is { } straightHigh)
            return StraightCards(cards, straightHigh);

        if (byRank[0].Count == 3)
            return [.. byRank[0].Cards.Take(3), .. Kickers(cards, 2, byRank[0].Rank)];

        var pairs = byRank.Where(group => group.Count >= 2).ToList();
        if (pairs.Count >= 2)
            return [.. pairs[0].Cards.Take(2), .. pairs[1].Cards.Take(2), .. Kickers(cards, 1, pairs[0].Rank, pairs[1].Rank)];

        if (byRank[0].Count == 2)
            return [.. byRank[0].Cards.Take(2), .. Kickers(cards, 3, byRank[0].Rank)];

        return [.. Kickers(cards, 5)];
    }

    private static IEnumerable<Card> Kickers(IReadOnlyList<Card> cards, int count, params Rank[] excluded) =>
        cards.Where(card => !excluded.Contains(card.Rank)).OrderByDescending(card => card.Rank).Take(count);

    private static Rank? HighestStraight(IEnumerable<Rank> ranks)
    {
        HashSet<int> set = [.. ranks.Select(rank => (int)rank)];
        for (int high = 14; high >= 6; high--)
        {
            if (set.Contains(high) && set.Contains(high - 1) && set.Contains(high - 2) && set.Contains(high - 3) && set.Contains(high - 4))
                return (Rank)high;
        }
        if (set.Contains(14) && set.Contains(2) && set.Contains(3) && set.Contains(4) && set.Contains(5))
            return Rank.Five;
        return null;
    }

    private static IReadOnlyList<Card> StraightCards(IEnumerable<Card> pool, Rank high)
    {
        int[] wanted = high == Rank.Five
            ? [14, 5, 4, 3, 2]
            : [(int)high, (int)high - 1, (int)high - 2, (int)high - 3, (int)high - 4];
        List<Card> available = [.. pool];
        return [.. wanted.Select(rank => available.First(card => (int)card.Rank == rank))];
    }
}
