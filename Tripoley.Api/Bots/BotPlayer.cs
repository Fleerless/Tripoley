namespace Tripoley.Api.Bots;

using Tripoley.Engine;

public sealed record PokerBettingContext(
    IReadOnlyList<Card> Hand,
    int OpponentCount,
    IReadOnlyList<PokerActionType> LegalActions,
    int Pot,
    int ToCall,
    int BetLimit,
    int Chips,
    double Aggression,
    Random Random);

public static class BotPlayer
{
    private const int StrengthSamples = 500;

    public static Card LowestLegal(IEnumerable<Card> legalPlays, int suitRotation) =>
        legalPlays
            .OrderBy(card => card.Rank)
            .ThenBy(card => ((int)card.Suit + suitRotation) % 4)
            .First();

    public static IReadOnlyList<Card> BestPokerHand(IReadOnlyList<Card> hand) =>
        Combinations(hand, 5).MaxBy(PokerEvaluator.Evaluate)!;

    public static (PokerActionType Action, int Amount) PokerAction(PokerBettingContext context)
    {
        double strength = HandStrength(context.Hand, context.OpponentCount, context.Random);
        return BetDecision(strength, context);
    }

    public static double HandStrength(IReadOnlyList<Card> hand, int opponents, Random random, int samples = StrengthSamples)
    {
        PokerHandRank mine = PokerEvaluator.Evaluate(hand);
        Card[] unseen = [.. Deck.Where(card => !hand.Contains(card))];

        int[] order = [.. Enumerable.Range(0, unseen.Length)];
        var draw = new Card[5];
        int wins = 0;
        int ties = 0;

        for (int sample = 0; sample < samples; sample++)
        {
            for (int i = 0; i < 5; i++)
            {
                int j = random.Next(i, unseen.Length);
                (order[i], order[j]) = (order[j], order[i]);
                draw[i] = unseen[order[i]];
            }

            int comparison = mine.CompareTo(PokerEvaluator.Evaluate(draw));
            if (comparison > 0) wins++;
            else if (comparison == 0) ties++;
        }

        double beatsOne = (wins + 0.5 * ties) / samples;
        return Math.Pow(beatsOne, Math.Max(1, opponents));
    }

    public static (PokerActionType Action, int Amount) BetDecision(double strength, PokerBettingContext context)
    {
        bool Legal(PokerActionType action) => context.LegalActions.Contains(action);

        double aggression = Math.Clamp(context.Aggression, 0.0, 1.0);
        double betThreshold = Lerp(0.72, 0.42, aggression);
        double raiseThreshold = Lerp(0.88, 0.60, aggression);
        double callSlack = Lerp(0.0, 0.12, aggression);

        if (Legal(PokerActionType.Check))
        {
            return Legal(PokerActionType.Bet) && strength >= betThreshold
                ? (PokerActionType.Bet, Sized(strength, Math.Min(context.BetLimit, context.Chips)))
                : (PokerActionType.Check, 0);
        }

        if (Legal(PokerActionType.Raise) && strength >= raiseThreshold)
        {
            return (PokerActionType.Raise, Sized(strength, Math.Min(context.BetLimit, context.Chips - context.ToCall)));
        }

        if (Legal(PokerActionType.Call))
        {
            double potOdds = context.ToCall / (double)(context.Pot + context.ToCall);
            if (strength + callSlack >= potOdds) return (PokerActionType.Call, 0);
        }

        return (PokerActionType.Fold, 0);
    }

    private static int Sized(double strength, int max) =>
        Math.Clamp((int)Math.Round(max * strength), 1, Math.Max(1, max));

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;

    private static readonly Card[] Deck =
        [.. Enum.GetValues<Suit>().SelectMany(suit => Enum.GetValues<Rank>().Select(rank => new Card(suit, rank)))];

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
