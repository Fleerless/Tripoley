namespace Tripoley.Engine.Tests;

public class GameAdvancePhaseTests
{
    [Fact]
    public void AdvancePhase_FromDealComplete_StartsTheHeartsPhase()
    {
        Game game = CreateDealtGame();

        Assert.True(game.AdvancePhase());
        Assert.Equal(GamePhase.HeartsInProgress, game.GamePhase);
    }

    [Fact]
    public void AdvancePhase_FromHeartsInProgress_StartsThePokerPhase()
    {
        Game game = CreateDealtGame();
        game.StartHeartsPhase();

        Assert.True(game.AdvancePhase());
        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);
    }

    [Fact]
    public void AdvancePhase_FromMichiganComplete_ReturnsToWaitingForDeal()
    {
        Game game = CreateDealtGame();
        ReplaceHands(game, [new Card(Suit.Clubs, Rank.King)], [new Card(Suit.Hearts, Rank.Two)]);
        game.StartHeartsPhase();
        game.StartPokerPhase();
        game.StartMichiganRound(firstLeaderIndex: 1);
        game.TryPlayCard(1, new Card(Suit.Hearts, Rank.Two));
        Assert.Equal(GamePhase.MichiganComplete, game.GamePhase);

        Assert.True(game.AdvancePhase());
        Assert.Equal(GamePhase.WaitingForDeal, game.GamePhase);
    }

    [Theory]
    [InlineData(GamePhase.WaitingForDeal)]
    [InlineData(GamePhase.PokerInProgress)]
    public void AdvancePhase_FromAPhaseWithNoAutomaticTransition_DoesNothing(GamePhase expected)
    {
        Game game = new Game([new Player(chipCount: 100, name: "Jeff"), new Player(chipCount: 100, name: "Ann")]);
        if (expected == GamePhase.PokerInProgress)
        {
            game.StartNewDeal();
            game.StartHeartsPhase();
            game.StartPokerPhase();
        }
        Assert.Equal(expected, game.GamePhase);

        Assert.False(game.AdvancePhase());
        Assert.Equal(expected, game.GamePhase);
    }

    private static Game CreateDealtGame()
    {
        Game game = new Game([new Player(chipCount: 100, name: "Jeff"), new Player(chipCount: 100, name: "Ann")]);
        game.StartNewDeal();
        return game;
    }

    private static void ReplaceHands(Game game, params Card[][] handsBySeat)
    {
        Deal deal = game.CurrentDeal!;
        foreach (Seat seat in deal.Seats) Clear(seat.Hand);
        Clear(deal.Widow);
        for (int seatIndex = 0; seatIndex < handsBySeat.Length; seatIndex++)
            foreach (Card card in handsBySeat[seatIndex])
                deal.Seats[seatIndex].Hand.AddCard(card);
    }

    private static void Clear(Hand hand)
    {
        foreach (Suit suit in Enum.GetValues<Suit>())
            foreach (Rank rank in Enum.GetValues<Rank>())
                hand.TryRemoveCard(new Card(suit, rank));
    }
}
