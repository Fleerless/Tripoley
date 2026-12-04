namespace Tripoley.Engine.Tests;

public class GamePokerTests
{
    [Fact]
    public void StartPokerPhase_BeforeHearts_Throws()
    {
        Game game = CreateDealtGame(CreatePlayers(2));

        Assert.Throws<InvalidOperationException>(() => game.StartPokerPhase());
    }

    [Fact]
    public void StartPokerPhase_AfterHearts_EntersPokerInProgress()
    {
        Game game = CreateDealtGame(CreatePlayers(2));
        game.StartHeartsPhase();

        game.StartPokerPhase();

        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);
        Assert.NotNull(game.CurrentPokerRound);
    }

    [Fact]
    public void StartMichiganRound_BeforePoker_Throws()
    {
        Game game = CreateDealtGame(CreatePlayers(2));
        game.StartHeartsPhase();

        Assert.Throws<InvalidOperationException>(() => game.StartMichiganRound(0));
    }

    [Fact]
    public void StartPokerPhase_SetsTheFirstActorToTheSeatLeftOfTheDealer()
    {
        string[] hands = ["2c 3c 4c 5c 6c", "2d 3d 4d 5d 6d"];
        Game game = EnterPoker(CreatePlayers(2), hands);

        SelectAll(game, hands);

        Assert.Equal(PokerPhase.Betting, game.CurrentPokerRound!.Phase);
        Assert.Equal(1, game.CurrentPokerRound.CurrentActorIndex);
    }

    [Fact]
    public void Poker_ContestedShowdown_SettlesThenWaitsForAcksBeforeMichigan()
    {
        string[] hands = ["Ks Kd 2c 7c 9c", "4d 5s 6s 7s 8d"];   // seat 0 pair, seat 1 straight
        Game game = EnterPoker(CreatePlayers(2), hands);
        SelectAll(game, hands);

        Assert.True(game.TryPokerAction(1, PokerActionType.Check));
        Assert.True(game.TryPokerAction(0, PokerActionType.Check));

        // Pot settled at betting close, but Michigan waits behind the confirmation gate.
        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);
        Assert.Null(game.CurrentMichiganRound);
        Assert.NotNull(game.CurrentPokerAwards);

        game.ConfirmPokerResult(1);
        game.ConfirmPokerResult(0);

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
        Assert.Equal(1, game.CurrentMichiganRound!.CurrentLeaderIndex);
    }

    [Fact]
    public void Poker_OnATie_MichiganLeadsFromTheFirstTiedSeatClockwiseOfDealerLeft()
    {
        // Seats 0 and 2 tie for best; the dealer is seat 0 so betting and the lead scan start at seat 1.
        string[] hands = ["As Ks Qs Jd 9c", "2c 3d 5s 7d 8c", "Ad Kd Qd Js 9h"];
        Game game = EnterPoker(CreatePlayers(3), hands);
        SelectAll(game, hands);

        game.TryPokerAction(1, PokerActionType.Check);
        game.TryPokerAction(2, PokerActionType.Check);
        game.TryPokerAction(0, PokerActionType.Check);

        // Pot held three antes; a two-way split pays one each and the odd chip carries over.
        Assert.Equal(1, game.Pools.Pot.ChipCount);
        Assert.Equal(2, game.CurrentPokerAwards!.Sum(award => award.Chips));

        game.ConfirmPokerResult(0);
        game.ConfirmPokerResult(1);
        game.ConfirmPokerResult(2);

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
        Assert.Equal(2, game.CurrentMichiganRound!.CurrentLeaderIndex);
    }

    [Fact]
    public void Poker_FoldToOne_SkipsTheGateSweepsThePotAndLeadsMichigan()
    {
        string[] hands = ["2c 3c 4c 5c 6c", "2d 3d 4d 5d 6d", "2h 3h 4h 5h 6h"];
        Player[] players = CreatePlayers(3);
        Game game = EnterPoker(players, hands);
        SelectAll(game, hands);

        Assert.True(game.TryPokerAction(1, PokerActionType.Bet, 5));
        Assert.True(game.TryPokerAction(2, PokerActionType.Fold));
        Assert.True(game.TryPokerAction(0, PokerActionType.Fold));

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
        Assert.Equal(1, game.CurrentMichiganRound!.CurrentLeaderIndex);
        Assert.Null(game.CurrentPokerAwards);
        Assert.Equal(0, game.Pools.Pot.ChipCount);
        // Seat 1: 100 - 9 ante - 5 bet + 8 pot = 94.
        Assert.Equal(94, players[1].ChipCount);
    }

    [Fact]
    public void ForcePokerConfirmTimeout_ForcesMichiganToStart()
    {
        string[] hands = ["Ks Kd 2c 7c 9c", "4d 5s 6s 7s 8d"];
        Game game = EnterPoker(CreatePlayers(2), hands);
        SelectAll(game, hands);
        game.TryPokerAction(1, PokerActionType.Check);
        game.TryPokerAction(0, PokerActionType.Check);
        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);

        game.ForcePokerConfirmTimeout();

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
        Assert.Equal(1, game.CurrentMichiganRound!.CurrentLeaderIndex);
    }

    [Fact]
    public void GhostConfirmPokerResult_CountsTowardTheGateLikeAClick()
    {
        string[] hands = ["Ks Kd 2c 7c 9c", "4d 5s 6s 7s 8d"];
        Game game = EnterPoker(CreatePlayers(2), hands);
        SelectAll(game, hands);
        game.TryPokerAction(1, PokerActionType.Check);
        game.TryPokerAction(0, PokerActionType.Check);
        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);

        game.ConfirmPokerResult(1);
        game.GhostConfirmPokerResult(0);

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
    }

    [Fact]
    public void Abandon_DuringPokerBetting_FoldsTheLeaverAndResolvesTheRound()
    {
        string[] hands = ["2c 3c 4c 5c 6c", "2d 3d 4d 5d 6d", "2h 3h 4h 5h 6h"];
        Player[] players = CreatePlayers(3);
        Game game = EnterPoker(players, hands);
        SelectAll(game, hands);

        Assert.True(game.TryPokerAction(1, PokerActionType.Bet, 5));
        game.Abandon(players[2].Id);

        Assert.Equal(GamePhase.PokerInProgress, game.GamePhase);
        Assert.Equal(0, game.CurrentPokerRound!.CurrentActorIndex);

        Assert.True(game.TryPokerAction(0, PokerActionType.Fold));

        Assert.Equal(GamePhase.MichiganRummyInProgress, game.GamePhase);
        Assert.Equal(1, game.CurrentMichiganRound!.CurrentLeaderIndex);
    }

    private static Game EnterPoker(Player[] players, string[] handsBySeat)
    {
        Game game = CreateDealtGame(players);
        SetHands(game, handsBySeat);
        game.StartHeartsPhase();
        game.StartPokerPhase();
        return game;
    }

    private static Game CreateDealtGame(Player[] players)
    {
        Game game = new Game(players);
        game.StartNewDeal();
        return game;
    }

    private static Player[] CreatePlayers(int count) =>
        [.. Enumerable.Range(1, count).Select(index => new Player(chipCount: 100, name: $"Player {index}"))];

    private static void SetHands(Game game, string[] handsBySeat)
    {
        Deal deal = game.CurrentDeal!;
        foreach (Seat seat in deal.Seats) ClearHand(seat.Hand);
        ClearHand(deal.Widow);
        for (int seat = 0; seat < handsBySeat.Length; seat++)
            foreach (Card card in Parse(handsBySeat[seat]))
                deal.Seats[seat].Hand.AddCard(card);
    }

    private static void SelectAll(Game game, string[] handsBySeat)
    {
        for (int seat = 0; seat < handsBySeat.Length; seat++)
            Assert.True(game.TrySelectPokerCards(seat, Parse(handsBySeat[seat])));
    }

    private static void ClearHand(Hand hand)
    {
        foreach (Suit suit in Enum.GetValues<Suit>())
            foreach (Rank rank in Enum.GetValues<Rank>())
                hand.TryRemoveCard(new Card(suit, rank));
    }

    private static IReadOnlyList<Card> Parse(string cards) =>
        [.. cards.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseCard)];

    private static Card ParseCard(string token)
    {
        Rank rank = token[0] switch
        {
            '2' => Rank.Two,
            '3' => Rank.Three,
            '4' => Rank.Four,
            '5' => Rank.Five,
            '6' => Rank.Six,
            '7' => Rank.Seven,
            '8' => Rank.Eight,
            '9' => Rank.Nine,
            'T' => Rank.Ten,
            'J' => Rank.Jack,
            'Q' => Rank.Queen,
            'K' => Rank.King,
            'A' => Rank.Ace,
            _ => throw new FormatException($"Unknown rank in '{token}'."),
        };
        Suit suit = char.ToUpperInvariant(token[1]) switch
        {
            'C' => Suit.Clubs,
            'D' => Suit.Diamonds,
            'H' => Suit.Hearts,
            'S' => Suit.Spades,
            _ => throw new FormatException($"Unknown suit in '{token}'."),
        };
        return new Card(suit, rank);
    }
}
