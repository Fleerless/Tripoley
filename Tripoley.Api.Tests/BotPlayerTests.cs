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

    private static PokerBettingContext Ctx(
        IReadOnlyList<PokerActionType> legal,
        double aggression = 0.5, int pot = 10, int toCall = 0, int betLimit = 10, int chips = 100) =>
        new(AnyHand, 1, legal, pot, toCall, betLimit, chips, aggression, new Random(1));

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
    public void PokerAction_BetsANutHandWhenChecked()
    {
        Card[] royalFlush =
        [
            new(Suit.Spades, Rank.Ten), new(Suit.Spades, Rank.Jack), new(Suit.Spades, Rank.Queen),
            new(Suit.Spades, Rank.King), new(Suit.Spades, Rank.Ace),
        ];
        var context = new PokerBettingContext(
            royalFlush, 1, [PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold],
            Pot: 10, ToCall: 0, BetLimit: 10, Chips: 100, Aggression: 0.5, Random: new Random(1));

        Assert.Equal(PokerActionType.Bet, BotPlayer.PokerAction(context).Action);
    }
}
