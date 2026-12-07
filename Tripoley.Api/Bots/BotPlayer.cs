namespace Tripoley.Api.Bots;

using Tripoley.Engine;

public static class BotPlayer
{
    public static Card LowestLegal(IEnumerable<Card> legalPlays, int suitRotation) =>
        legalPlays
            .OrderBy(card => card.Rank)
            .ThenBy(card => ((int)card.Suit + suitRotation) % 4)
            .First();

    public static IReadOnlyList<Card> BestPokerHand(IReadOnlyList<Card> hand) =>
        Combinations(hand, 5).MaxBy(PokerEvaluator.Evaluate)!;

    public static (PokerActionType Action, int Amount) PokerAction(IReadOnlyList<PokerActionType> legalActions)
    {
        if (legalActions.Contains(PokerActionType.Check)) return (PokerActionType.Check, 0);
        if (legalActions.Contains(PokerActionType.Call)) return (PokerActionType.Call, 0);
        return (PokerActionType.Fold, 0);
    }

    private static IEnumerable<IReadOnlyList<Card>> Combinations(IReadOnlyList<Card> cards, int k)
    {
        int n = cards.Count;
        if (k > n) yield break;

        var indices = new int[k];
        for (int i = 0; i < k; i++) indices[i] = i;

        while (true)
        {
            yield return indices.Select(i => cards[i]).ToList();

            int pivot = k - 1;
            while (pivot >= 0 && indices[pivot] == n - k + pivot) pivot--;
            if (pivot < 0) yield break;

            indices[pivot]++;
            for (int i = pivot + 1; i < k; i++) indices[i] = indices[i - 1] + 1;
        }
    }
}
