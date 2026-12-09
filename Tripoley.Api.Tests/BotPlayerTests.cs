using Tripoley.Api.Bots;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class BotPlayerTests
{
    private static readonly Card[] AnyHand =
    [
        new(Suit.Spades, Rank.Nine), new(Suit.Hearts, Rank.Four), new(Suit.Clubs, Rank.Seven),
        new(Suit.Diamonds, Rank.Two), new(Suit.Spades, Rank.King),
    ];

    private sealed class StubRandom(double nextDouble, int seed = 1) : Random(seed)
    {
        public override double NextDouble() => nextDouble;
    }

    private static PokerBettingContext Ctx(
        IReadOnlyList<PokerActionType> legal,
        double aggression = 0.5, int pot = 10, int toCall = 0, int betLimit = 10, int chips = 100,
        int myCommitted = 0, Random? random = null) =>
        new(AnyHand, 1, legal, pot, toCall, betLimit, chips, myCommitted, aggression, random ?? new StubRandom(1.0));

    [Fact]
    public void LowestLegal_PicksTheLowestRank()
    {
        Card[] legal = [new(Suit.Spades, Rank.Nine), new(Suit.Hearts, Rank.Four), new(Suit.Clubs, Rank.Seven)];

        Assert.Equal(Rank.Four, BotPlayer.LowestLegal(legal, suitRotation: 0).Rank);
    }

    [Fact]
    public void LowestLegal_BreaksRankTies_ByRotatingSuit()
    {
        Card[] tied = [new(Suit.Hearts, Rank.Two), new(Suit.Spades, Rank.Two)];

        Assert.Equal(Suit.Hearts, BotPlayer.LowestLegal(tied, 0).Suit);
        Assert.Equal(Suit.Spades, BotPlayer.LowestLegal(tied, 1).Suit);
    }

    [Fact]
    public void BestPokerHand_MatchesBruteForceOverRandomHands()
    {
        Card[] deck =
        [
            .. Enum.GetValues<Suit>().SelectMany(suit => Enum.GetValues<Rank>().Select(rank => new Card(suit, rank))),
        ];
        var rng = new Random(20261208);

        for (int trial = 0; trial < 300; trial++)
        {
            int size = 5 + rng.Next(0, 14);
            Card[] shuffled = [.. deck.OrderBy(_ => rng.Next())];
            Card[] hand = [.. shuffled.Take(size)];

            var chosenFive = BotPlayer.BestPokerHand(hand);
            PokerHandRank chosen = PokerEvaluator.Evaluate(chosenFive);
            PokerHandRank brute = Combinations(hand, 5).Select(PokerEvaluator.Evaluate).Max()!;

            Assert.True(chosen.CompareTo(brute) == 0,
                $"hand: {string.Join(" ", hand.Select(c => $"{c.Rank}{c.Suit}"))}\n" +
                $"chosen: {chosen.Category} [{string.Join(",", chosen.Tiebreakers)}] from {string.Join(" ", chosenFive.Select(c => $"{c.Rank}{c.Suit}"))}\n" +
                $"brute:  {brute.Category} [{string.Join(",", brute.Tiebreakers)}]");
        }
    }

    private static IEnumerable<IReadOnlyList<Card>> Combinations(IReadOnlyList<Card> cards, int k)
    {
        int n = cards.Count;
        var idx = new int[k];
        for (int i = 0; i < k; i++) idx[i] = i;

        while (true)
        {
            yield return [.. idx.Select(i => cards[i])];

            int pivot = k - 1;
            while (pivot >= 0 && idx[pivot] == n - k + pivot) pivot--;
            if (pivot < 0) yield break;

            idx[pivot]++;
            for (int i = pivot + 1; i < k; i++) idx[i] = idx[i - 1] + 1;
        }
    }

    [Fact]
    public void BestPokerHand_KeepsTheStrongestFive()
    {
        Card[] hand =
        [
            new(Suit.Spades, Rank.Ace), new(Suit.Hearts, Rank.Ace),
            new(Suit.Clubs, Rank.King), new(Suit.Diamonds, Rank.Queen),
            new(Suit.Spades, Rank.Jack), new(Suit.Hearts, Rank.Nine), new(Suit.Clubs, Rank.Three),
        ];

        var best = BotPlayer.BestPokerHand(hand);

        Assert.Equal(5, best.Count);
        Assert.Equal(2, best.Count(card => card.Rank == Rank.Ace));
    }

    [Fact]
    public void BetDecision_BetsAStrongHandWhenChecked()
    {
        var (action, amount) = BotPlayer.BetDecision(
            0.95, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold]));

        Assert.Equal(PokerActionType.Bet, action);
        Assert.InRange(amount, 1, 10);
    }

    [Fact]
    public void BetDecision_ChecksAWeakHandWhenFree()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.1, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold]));

        Assert.Equal(PokerActionType.Check, action);
    }

    [Fact]
    public void BetDecision_RaisesAStrongHandFacingABet()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.95, Ctx([PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold], toCall: 5));

        Assert.Equal(PokerActionType.Raise, action);
    }

    [Fact]
    public void BetDecision_CallsWhenPotOddsBeatAMarginalHand()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.4, Ctx([PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold], pot: 90, toCall: 10));

        Assert.Equal(PokerActionType.Call, action);
    }

    [Fact]
    public void BetDecision_FoldsAWeakHandAgainstBadPotOdds()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.05, Ctx([PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold], pot: 10, toCall: 10));

        Assert.Equal(PokerActionType.Fold, action);
    }

    [Fact]
    public void BetDecision_IsMoreAggressiveAsTheKnobRises()
    {
        IReadOnlyList<PokerActionType> legal = [PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold];

        Assert.Equal(PokerActionType.Check, BotPlayer.BetDecision(0.5, Ctx(legal, aggression: 0.1)).Action);
        Assert.Equal(PokerActionType.Bet, BotPlayer.BetDecision(0.5, Ctx(legal, aggression: 0.95)).Action);
    }

    [Fact]
    public void BetDecision_FoldsWhenFoldingIsTheOnlyOption()
    {
        var (action, _) = BotPlayer.BetDecision(0.99, Ctx([PokerActionType.Fold], toCall: 10));

        Assert.Equal(PokerActionType.Fold, action);
    }

    [Fact]
    public void HandStrength_RatesANutHandNearCertain()
    {
        Card[] royalFlush =
        [
            new(Suit.Spades, Rank.Ten), new(Suit.Spades, Rank.Jack), new(Suit.Spades, Rank.Queen),
            new(Suit.Spades, Rank.King), new(Suit.Spades, Rank.Ace),
        ];

        Assert.True(BotPlayer.HandStrength(royalFlush, opponents: 1, new Random(1)) >= 0.99);
    }

    [Fact]
    public void HandStrength_RatesTheWorstHandNearHopeless()
    {
        Card[] trash =
        [
            new(Suit.Spades, Rank.Seven), new(Suit.Hearts, Rank.Five), new(Suit.Clubs, Rank.Four),
            new(Suit.Diamonds, Rank.Three), new(Suit.Spades, Rank.Two),
        ];

        Assert.True(BotPlayer.HandStrength(trash, opponents: 1, new Random(1)) < 0.2);
    }

    [Fact]
    public void HandStrength_FallsAsOpponentsIncrease()
    {
        Card[] pairOfKings =
        [
            new(Suit.Spades, Rank.King), new(Suit.Hearts, Rank.King), new(Suit.Clubs, Rank.Nine),
            new(Suit.Diamonds, Rank.Six), new(Suit.Spades, Rank.Two),
        ];

        double oneOpponent = BotPlayer.HandStrength(pairOfKings, opponents: 1, new Random(1));
        double threeOpponents = BotPlayer.HandStrength(pairOfKings, opponents: 3, new Random(1));

        Assert.True(oneOpponent > threeOpponents);
    }

    [Fact]
    public void Perceive_OverestimatesWhenUnskilled()
    {
        double perceived = BotPlayer.Perceive(0.5, skill: 0.0, new StubRandom(0.5));

        Assert.Equal(0.7, perceived, 3);
    }

    [Fact]
    public void Perceive_SeesClearlyWhenFullySkilled()
    {
        Assert.Equal(0.5, BotPlayer.Perceive(0.5, skill: 1.0, new StubRandom(0.0)), 3);
        Assert.Equal(0.5, BotPlayer.Perceive(0.5, skill: 1.0, new StubRandom(1.0)), 3);
    }

    [Fact]
    public void CommitCeiling_ReachesAbout200ForTheNutsAtMaxSkill()
    {
        Assert.InRange(BotPlayer.CommitCeiling(1.0, skill: 1.0, betLimit: 10), 195, 205);
    }

    [Fact]
    public void BetDecision_BetsAMadeHandAtFullAggression()
    {
        // A flush rates ~0.27 here (opponents play their best of many), so at max aggression the
        // bot should still lead out with it rather than check it down to an ante-sized pot.
        var (action, amount) = BotPlayer.BetDecision(
            0.27, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold], aggression: 1.0));

        Assert.Equal(PokerActionType.Bet, action);
        Assert.True(amount >= 1);
    }

    [Fact]
    public void CommitCeiling_MadeHandAtMaxSkill_CommitsWellBeyondTheAnte()
    {
        Assert.InRange(BotPlayer.CommitCeiling(0.27, skill: 1.0, betLimit: 10), 40, 70);
    }

    [Fact]
    public void CommitCeiling_RoyalAtZeroSkill_CapsNearSixPerPlayer()
    {
        Card[] royal =
        [
            new(Suit.Spades, Rank.Ten), new(Suit.Spades, Rank.Jack), new(Suit.Spades, Rank.Queen),
            new(Suit.Spades, Rank.King), new(Suit.Spades, Rank.Ace),
        ];
        double strength = BotPlayer.HandStrength(royal, opponents: 1, new Random(7));

        Assert.InRange(BotPlayer.CommitCeiling(strength, skill: 0.0, betLimit: 10), 5, 6);
    }

    [Fact]
    public void CommitCeiling_FullHouseAtZeroSkill_StaysAtTwoOrLessPerPlayer()
    {
        // A full-size hand whose best five is a modest full house (fives full of twos). Against
        // opponents who also play their best of many, that is only a middling hand, not the nuts.
        Card[] hand =
        [
            new(Suit.Clubs, Rank.Five), new(Suit.Diamonds, Rank.Five), new(Suit.Hearts, Rank.Five),
            new(Suit.Clubs, Rank.Two), new(Suit.Diamonds, Rank.Two),
            new(Suit.Spades, Rank.Three), new(Suit.Spades, Rank.Four), new(Suit.Hearts, Rank.Six),
            new(Suit.Hearts, Rank.Seven), new(Suit.Diamonds, Rank.Eight), new(Suit.Diamonds, Rank.Nine),
            new(Suit.Clubs, Rank.Ten), new(Suit.Clubs, Rank.Jack), new(Suit.Clubs, Rank.Queen),
        ];
        double strength = BotPlayer.HandStrength(hand, opponents: 1, new Random(7));

        Assert.InRange(BotPlayer.CommitCeiling(strength, skill: 0.0, betLimit: 10), 1, 2);
    }

    [Fact]
    public void CommitCeiling_IsSmallerForLesserHandsAndLowerSkill()
    {
        int nutsAtMax = BotPlayer.CommitCeiling(1.0, skill: 1.0, betLimit: 10);

        Assert.True(nutsAtMax > BotPlayer.CommitCeiling(0.8, skill: 1.0, betLimit: 10));
        Assert.True(nutsAtMax > BotPlayer.CommitCeiling(1.0, skill: 0.0, betLimit: 10));
    }

    [Fact]
    public void HandStrength_RatesAModestFullHouseLowerWhenOpponentsPlayBestOfMany()
    {
        Card[] fullHouseOnly =
        [
            new(Suit.Clubs, Rank.Five), new(Suit.Diamonds, Rank.Five), new(Suit.Hearts, Rank.Five),
            new(Suit.Clubs, Rank.King), new(Suit.Diamonds, Rank.King),
        ];
        Card[] fullHouseInABigHand =
        [
            .. fullHouseOnly,
            new(Suit.Spades, Rank.Two), new(Suit.Hearts, Rank.Three), new(Suit.Diamonds, Rank.Seven),
            new(Suit.Clubs, Rank.Eight), new(Suit.Spades, Rank.Nine),
        ];

        double naive = BotPlayer.HandStrength(fullHouseOnly, opponents: 1, new Random(7));
        double realistic = BotPlayer.HandStrength(fullHouseInABigHand, opponents: 1, new Random(7));

        Assert.True(realistic < naive);
        Assert.True(realistic < 0.85);
    }

    [Fact]
    public void PokerAction_BetsANutHandWhenChecked()
    {
        Card[] royalFlush =
        [
            new(Suit.Spades, Rank.Ten), new(Suit.Spades, Rank.Jack), new(Suit.Spades, Rank.Queen),
            new(Suit.Spades, Rank.King), new(Suit.Spades, Rank.Ace),
        ];
        var context = new PokerBettingContext(
            royalFlush, 1, [PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold],
            Pot: 10, ToCall: 0, BetLimit: 10, Chips: 100, MyCommitted: 0, Aggression: 0.5, Random: new StubRandom(1.0));

        Assert.Equal(PokerActionType.Bet, BotPlayer.PokerAction(context).Action);
    }

    [Fact]
    public void BetDecision_SizesTheBetHigherAsTheKnobRises()
    {
        IReadOnlyList<PokerActionType> legal = [PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold];

        int timid = BotPlayer.BetDecision(0.95, Ctx(legal, aggression: 0.1)).Amount;
        int bold = BotPlayer.BetDecision(0.95, Ctx(legal, aggression: 0.95)).Amount;

        Assert.True(bold > timid);
    }

    [Fact]
    public void BetDecision_ProbesSmallWithAHandJustOverTheBetThreshold()
    {
        var (action, amount) = BotPlayer.BetDecision(
            0.55, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold]));

        Assert.Equal(PokerActionType.Bet, action);
        Assert.True(amount <= 3);
    }

    [Fact]
    public void BetDecision_RoundsAHalfwaySizeAwayFromZero()
    {
        // strength 0.4 at full aggression sizes a cautious bet to 10 * 0.25 * 1.0 = 2.5;
        // away-from-zero rounds that to 3 (banker's rounding would give 2).
        var (action, amount) = BotPlayer.BetDecision(
            0.4, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold], aggression: 1.0));

        Assert.Equal(PokerActionType.Bet, action);
        Assert.Equal(3, amount);
    }

    [Fact]
    public void BetDecision_RaiseNeverExceedsTheAffordableIncrement()
    {
        var (action, amount) = BotPlayer.BetDecision(
            0.95, Ctx([PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold], aggression: 0.95, toCall: 5, chips: 8));

        Assert.Equal(PokerActionType.Raise, action);
        Assert.InRange(amount, 1, 3);
    }

    [Fact]
    public void BetDecision_SlowPlaysAStrongHandByChecking()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.95, Ctx([PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold], random: new StubRandom(0.0)));

        Assert.Equal(PokerActionType.Check, action);
    }

    [Fact]
    public void BetDecision_SlowPlaysAStrongHandByFlatCalling()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.95, Ctx([PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold], toCall: 5, random: new StubRandom(0.0)));

        Assert.Equal(PokerActionType.Call, action);
    }

    [Fact]
    public void BetDecision_FoldsWhenTheBetExceedsItsBudgetForTheHand()
    {
        var (action, _) = BotPlayer.BetDecision(
            0.5, Ctx([PokerActionType.Call, PokerActionType.Fold], toCall: 30, chips: 100));

        Assert.Equal(PokerActionType.Fold, action);
    }

    [Fact]
    public void BetDecision_FoldsAnExpensiveSpotWhenTimidButStaysInWhenBold()
    {
        IReadOnlyList<PokerActionType> legal = [PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold];

        var timid = BotPlayer.BetDecision(0.995, Ctx(legal, aggression: 0.0, toCall: 5, myCommitted: 10));
        var bold = BotPlayer.BetDecision(0.995, Ctx(legal, aggression: 1.0, toCall: 5, myCommitted: 10));

        Assert.Equal(PokerActionType.Fold, timid.Action);
        Assert.Equal(PokerActionType.Raise, bold.Action);
    }

    [Fact]
    public void PokerAction_ProducesAnActionTheEngineAccepts()
    {
        Player[] players = [new(100, "P0"), new(100, "P1")];
        Deal deal = Deal.Create(new Deck(), players);
        var pools = new ChipPools();
        var round = new PokerRound(deal, pools.Pot, firstActorIndex: 0, betLimit: 10);

        for (int seat = 0; seat < deal.Seats.Count; seat++)
            Assert.True(round.TrySelectCards(seat, BotPlayer.BestPokerHand(deal.Seats[seat].Hand.Cards)));

        Assert.Equal(PokerPhase.Betting, round.Phase);

        int actor = round.CurrentActorIndex;
        var context = new PokerBettingContext(
            round.SelectedCards(actor)!, OpponentCount: 1, round.LegalActions(actor),
            Pot: pools.Pot.ChipCount, ToCall: pools.Pot.AmountToCall(actor), BetLimit: round.BetLimit,
            Chips: deal.Seats[actor].Player.ChipCount, MyCommitted: pools.Pot.CommittedBy(actor),
            Aggression: 0.8, Random: new StubRandom(1.0));

        var (action, amount) = BotPlayer.PokerAction(context);

        Assert.True(round.TryAction(actor, action, amount));
    }
}
