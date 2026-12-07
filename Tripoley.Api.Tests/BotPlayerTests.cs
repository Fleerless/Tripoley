using Tripoley.Api.Bots;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class BotPlayerTests
{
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

    [Theory]
    [InlineData(new[] { PokerActionType.Check, PokerActionType.Bet, PokerActionType.Fold }, PokerActionType.Check)]
    [InlineData(new[] { PokerActionType.Call, PokerActionType.Raise, PokerActionType.Fold }, PokerActionType.Call)]
    [InlineData(new[] { PokerActionType.Fold }, PokerActionType.Fold)]
    public void PokerAction_PrefersCheckThenCallThenFold(PokerActionType[] legal, PokerActionType expected)
    {
        Assert.Equal(expected, BotPlayer.PokerAction(legal).Action);
    }
}
