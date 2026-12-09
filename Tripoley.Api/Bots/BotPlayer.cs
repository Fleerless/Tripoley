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
    int MyCommitted,
    double Aggression,
    Random Random);

public static class BotPlayer
{
    private const int StrengthSamples = 400;

    public static Card LowestLegal(IEnumerable<Card> legalPlays, int suitRotation) =>
        legalPlays
            .OrderBy(card => card.Rank)
            .ThenBy(card => ((int)card.Suit + suitRotation) % 4)
            .First();

    public static IReadOnlyList<Card> BestPokerHand(IReadOnlyList<Card> hand) => BestHand.Of(hand);

    public static (PokerActionType Action, int Amount) PokerAction(PokerBettingContext context)
    {
        double strength = HandStrength(context.Hand, context.OpponentCount, context.Random);
        return BetDecision(strength, context);
    }

    public static double Perceive(double trueStrength, double skill, Random random)
    {
        double bias = Lerp(OverestimateBias, 0.0, skill);
        double noise = (random.NextDouble() * 2.0 - 1.0) * Lerp(JudgmentNoise, 0.0, skill);
        return Math.Clamp(trueStrength + bias + noise, 0.0, 1.0);
    }

    public static double HandStrength(IReadOnlyList<Card> hand, int opponents, Random random, int samples = StrengthSamples)
    {
        PokerHandRank mine = PokerEvaluator.Evaluate(BestPokerHand(hand));
        Card[] unseen = [.. Deck.Where(card => !hand.Contains(card))];

        int perHand = Math.Min(hand.Count, unseen.Length);
        int field = Math.Clamp(opponents, 1, Math.Max(1, unseen.Length / Math.Max(1, perHand)));
        int needed = field * perHand;

        int[] order = [.. Enumerable.Range(0, unseen.Length)];
        var oppCards = new Card[perHand];
        int wins = 0;
        int ties = 0;

        for (int sample = 0; sample < samples; sample++)
        {
            for (int i = 0; i < needed; i++)
            {
                int j = random.Next(i, unseen.Length);
                (order[i], order[j]) = (order[j], order[i]);
            }

            bool beaten = false;
            bool tied = false;
            for (int opp = 0; opp < field && !beaten; opp++)
            {
                for (int c = 0; c < perHand; c++) oppCards[c] = unseen[order[opp * perHand + c]];
                int cmp = mine.CompareTo(PokerEvaluator.Evaluate(BestHand.Of(oppCards)));
                if (cmp < 0) beaten = true;
                else if (cmp == 0) tied = true;
            }

            if (beaten) continue;
            if (tied) ties++;
            else wins++;
        }

        return (wins + 0.5 * ties) / samples;
    }

    public static (PokerActionType Action, int Amount) BetDecision(double strength, PokerBettingContext context)
    {
        bool Legal(PokerActionType action) => context.LegalActions.Contains(action);

        double skill = Math.Clamp(context.Aggression, 0.0, 1.0);
        double betThreshold = BetThreshold(skill);
        double raiseThreshold = RaiseThreshold(skill);
        double callSlack = Lerp(0.0, 0.12, skill);

        int budget = CommitCeiling(strength, skill, context.BetLimit);
        int room = budget - context.MyCommitted;
        bool strong = strength >= raiseThreshold;
        bool slowPlay = strong && context.Random.NextDouble() < Lerp(0.0, MaxSlowPlayChance, skill);

        if (Legal(PokerActionType.Check))
        {
            if (Legal(PokerActionType.Bet) && strength >= betThreshold && !slowPlay && room >= 1)
            {
                int size = Math.Min(Sized(strength, betThreshold, skill, Math.Min(context.BetLimit, context.Chips)), room);
                if (size >= 1) return (PokerActionType.Bet, size);
            }
            return (PokerActionType.Check, 0);
        }

        if (context.MyCommitted + context.ToCall > budget)
        {
            return (PokerActionType.Fold, 0);
        }

        if (Legal(PokerActionType.Raise) && strong && !slowPlay)
        {
            int raiseMax = Math.Min(context.BetLimit, context.Chips - context.ToCall);
            int size = Math.Min(Sized(strength, raiseThreshold, skill, raiseMax), room - context.ToCall);
            if (size >= 1) return (PokerActionType.Raise, size);
        }

        if (Legal(PokerActionType.Call))
        {
            double potOdds = context.ToCall / (double)(context.Pot + context.ToCall);
            double perceived = Perceive(strength, skill, context.Random);
            if (strong || perceived + callSlack >= potOdds) return (PokerActionType.Call, 0);
        }

        return (PokerActionType.Fold, 0);
    }

    private const double OverestimateBias = 0.2;
    private const double JudgmentNoise = 0.15;
    private const double MaxSlowPlayChance = 0.2;
    private const double LowSkillRaises = 0.6;
    private const double HighSkillRaises = 20.0;
    private const double ZeroSkillExponent = 4.0;
    private const double FullSkillExponent = 1.0;

    private const double CautiousTier = 1.0 / 3.0;
    private const double ModerateTier = 2.0 / 3.0;
    private const double CautiousFraction = 0.25;
    private const double ModerateFraction = 0.6;
    private const double StrongFraction = 1.0;

    private static double BetThreshold(double skill) => Lerp(0.90, 0.15, skill);

    private static double RaiseThreshold(double skill) => Lerp(0.98, 0.25, skill);

    public static int CommitCeiling(double strength, double skill, int betLimit)
    {
        double exponent = Lerp(ZeroSkillExponent, FullSkillExponent, skill);
        double raises = Lerp(LowSkillRaises, HighSkillRaises, skill) * Math.Pow(Math.Clamp(strength, 0.0, 1.0), exponent);
        return Math.Max(1, (int)Math.Round(betLimit * raises, MidpointRounding.AwayFromZero));
    }

    private static int Sized(double strength, double threshold, double skill, int max)
    {
        double margin = Math.Clamp((strength - threshold) / (1.0 - threshold), 0.0, 1.0);
        double tierFraction = margin switch
        {
            < CautiousTier => CautiousFraction,
            < ModerateTier => ModerateFraction,
            _ => StrongFraction,
        };

        double skillScale = Lerp(0.2, 1.0, skill);
        int amount = (int)Math.Round(max * tierFraction * skillScale, MidpointRounding.AwayFromZero);
        return Math.Clamp(amount, 1, max);
    }

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;

    private static readonly Card[] Deck =
        [.. Enum.GetValues<Suit>().SelectMany(suit => Enum.GetValues<Rank>().Select(rank => new Card(suit, rank)))];
}
