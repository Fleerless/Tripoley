using Tripoley.Api.Contracts;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class GameStateProjectorTests
{
    [Fact]
    public void ToGameStateView_OnAStartedGame_ReflectsPhasePoolsAndSeatCounts()
    {
        Game game = StartedGame(out Player[] players);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.Equal(game.GamePhase, view.Phase);
        Assert.Equal(players.Length, view.Seats.Count);
        Assert.Equal(Enum.GetValues<ChipPoolType>().Length, view.Pools.Count);

        for (int index = 0; index < view.Seats.Count; index++)
            Assert.Equal(game.CurrentDeal!.Seats[index].Hand.CardsRemaining, view.Seats[index].CardsRemaining);
    }

    [Fact]
    public void ToGameStateView_MarksConnectedSeatsActiveAndDisconnectedSeatsAway()
    {
        Game game = StartedGame(out Player[] players);
        var connected = new Dictionary<Guid, bool>
        {
            [players[0].Id] = true,
            [players[1].Id] = false,
        };

        GameStateView view = GameStateProjector.ToGameStateView(game, connectedByPlayerId: connected);

        Assert.Equal(SeatPresence.Active, view.Seats.First(seat => seat.Name == players[0].Name).Presence);
        Assert.Equal(SeatPresence.Away, view.Seats.First(seat => seat.Name == players[1].Name).Presence);
    }

    [Fact]
    public void ToGameStateView_WithoutConnectionInfo_DefaultsSeatsToAway()
    {
        Game game = StartedGame(out _);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.All(view.Seats, seat => Assert.Equal(SeatPresence.Away, seat.Presence));
    }

    [Fact]
    public void ToGameStateView_MarksAbandonedSeatsAbandoned_EvenWhenConnectedInfoIsAbsentOrStale()
    {
        Game game = StartedGame(out Player[] players);
        game.Abandon(players[0].Id);
        // players[0] abandoned (and no longer a member, so absent from the map); players[1] merely disconnected.
        var connected = new Dictionary<Guid, bool> { [players[1].Id] = false };

        GameStateView view = GameStateProjector.ToGameStateView(game, connectedByPlayerId: connected);

        Assert.Equal(SeatPresence.Abandoned, view.Seats.First(seat => seat.Name == players[0].Name).Presence);
        Assert.Equal(SeatPresence.Away, view.Seats.First(seat => seat.Name == players[1].Name).Presence);
    }

    [Fact]
    public void ToGameStateView_BeforeAnyDeal_HasEmptySeatsAndNullRoundFields()
    {
        Game game = new([new Player(100, "Jeff"), new Player(100, "Ann")]);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.Equal(GamePhase.WaitingForDeal, view.Phase);
        Assert.Empty(view.Seats);
        Assert.Null(view.CurrentLeaderIndex);
        Assert.Null(view.LastPlayedCard);
        Assert.Null(view.WinnerIndex);
        Assert.Equal(Enum.GetValues<ChipPoolType>().Length, view.Pools.Count);
    }

    [Fact]
    public void ToSelfView_ReturnsOnlyTheViewersOwnHand()
    {
        Game game = StartedGame(out Player[] players);
        Player viewer = players[0];

        Seat seat = game.CurrentDeal!.Seats.First(seat => seat.Player.Id == viewer.Id);
        var expected = seat.Hand.Cards.Select(card => new CardDto(card.Suit, card.Rank)).ToList();

        SelfView self = GameStateProjector.ToSelfView(game, viewer.Id);

        Assert.Equal(expected, self.Hand);
    }

    [Fact]
    public void ToSelfView_ForSomeoneNotInTheDeal_ReturnsAnEmptyHand()
    {
        Game game = StartedGame(out _);

        SelfView self = GameStateProjector.ToSelfView(game, Guid.NewGuid());

        Assert.Empty(self.Hand);
    }

    [Fact]
    public void ToGameStateView_WhenGameComplete_ReportsNoActiveRoundOrSeats()
    {
        Game game = new([new Player(100, "Jeff"), new Player(5, "Broke Betty")]);
        game.StartNewDeal();
        Assert.Equal(GamePhase.GameComplete, game.GamePhase);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.Equal(GamePhase.GameComplete, view.Phase);
        Assert.Empty(view.Seats);
        Assert.Null(view.CurrentLeaderIndex);
        Assert.Null(view.LastPlayedCard);
        Assert.Null(view.WinnerIndex);
        Assert.Null(view.HeartsAwards);
        Assert.Equal(0, view.DealNumber);
    }

    [Fact]
    public void ToGameStateView_AfterTheHeartsPhase_CarriesTheDealNumberAndMapsTheSettledAwards()
    {
        Game game = StartedGame(out _);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.Equal(1, view.DealNumber);
        Assert.NotNull(view.HeartsAwards);
        Assert.Equal(game.CurrentHeartsAwards!.Count, view.HeartsAwards!.Count);
        for (int index = 0; index < view.HeartsAwards.Count; index++)
        {
            HeartsAward engineAward = game.CurrentHeartsAwards[index];
            HeartsAwardView viewAward = view.HeartsAwards[index];
            Assert.Equal(engineAward.Pool, viewAward.Pool);
            Assert.Equal(engineAward.SeatIndex, viewAward.SeatIndex);
            Assert.Equal(engineAward.Chips, viewAward.Chips);
            Assert.Equal(
                engineAward.Cards.Select(card => new CardDto(card.Suit, card.Rank)),
                viewAward.Cards);
        }
    }

    [Fact]
    public void ToGameStateView_DuringPokerBetting_ProjectsLiveStateAndExposesOnlyWhetherSeatsHaveSelected()
    {
        Room room = PokerRoom(3);
        SelectAll(room);
        Game game = room.Game!;
        int actor = game.CurrentPokerRound!.CurrentActorIndex;
        room.TryPokerAction(UserIdOf(room, game.CurrentDeal!.Seats[actor]), PokerActionType.Bet, 5);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.NotNull(view.Poker);
        Assert.Equal(PokerPhase.Betting, view.Poker!.Phase);
        Assert.Equal(8, view.Poker.Pot);
        Assert.Equal(5, view.Poker.CurrentBet);
        Assert.Equal(5, view.Poker.Seats[actor].Committed);
        Assert.NotEqual(actor, view.Poker.CurrentActorSeatIndex);
        Assert.All(view.Poker.Seats, seat => Assert.True(seat.HasSelected));
        Assert.Null(view.PokerShowdown);
    }

    [Fact]
    public void ToGameStateView_AtAContestedShowdown_RevealsEveryContendersHandAndConservesTheChips()
    {
        Room room = PokerRoom(3);
        PokerTestDriver.DriveToShowdownGate(room);
        Game game = room.Game!;

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.NotNull(view.PokerShowdown);
        Assert.Equal(3, view.PokerShowdown!.Awards.Count);
        Assert.All(view.PokerShowdown.Awards, award => Assert.Equal(5, award.Hand.Count));
        Assert.All(view.PokerShowdown.Awards, award =>
            Assert.Equal(PokerEvaluator.Evaluate(award.Hand.Select(c => new Card(c.Suit, c.Rank)).ToList()).Category, award.Category));
        Assert.Equal(game.Pools.Pot.ChipCount, view.PokerShowdown.Carryover);
        Assert.Equal(3, view.PokerShowdown.Awards.Sum(award => award.Chips) + view.PokerShowdown.Carryover);
    }

    [Fact]
    public void ToGameStateView_AfterAnUncontestedPot_CarriesNoPokerPayloadIntoMichigan()
    {
        Room room = PokerRoom(3);
        SelectAll(room);
        Game game = room.Game!;
        FoldAllButTheBettor(room, game);

        GameStateView view = GameStateProjector.ToGameStateView(game);

        Assert.Equal(GamePhase.MichiganRummyInProgress, view.Phase);
        Assert.Null(view.Poker);
        Assert.Null(view.PokerShowdown);
    }

    [Fact]
    public void ToSelfView_DuringPoker_ShowsTheViewersOwnSelectionAndLegalActions()
    {
        Room room = PokerRoom(3);
        Game game = room.Game!;
        var expected = game.CurrentDeal!.Seats[1].Hand.Cards.Take(5)
            .Select(card => new CardDto(card.Suit, card.Rank)).ToList();
        SelectAll(room);

        SelfView actorView = GameStateProjector.ToSelfView(game, game.CurrentDeal.Seats[1].Player.Id);
        Assert.Equal(expected, actorView.PokerSelection);
        Assert.Contains(PokerActionType.Bet, actorView.LegalPokerActions);
        Assert.Contains(PokerActionType.Check, actorView.LegalPokerActions);

        SelfView idleView = GameStateProjector.ToSelfView(game, game.CurrentDeal.Seats[0].Player.Id);
        Assert.Empty(idleView.LegalPokerActions);
    }

    [Fact]
    public void ToSelfView_DuringPoker_GivesEachViewerOnlyItsOwnSelection()
    {
        Room room = PokerRoom(3);
        Game game = room.Game!;
        Seat seatA = game.CurrentDeal!.Seats[0];
        Seat seatB = game.CurrentDeal.Seats[1];
        var expectedA = seatA.Hand.Cards.Take(5).Select(card => new CardDto(card.Suit, card.Rank)).ToList();
        var expectedB = seatB.Hand.Cards.Take(5).Select(card => new CardDto(card.Suit, card.Rank)).ToList();
        SelectAll(room);

        SelfView viewA = GameStateProjector.ToSelfView(game, seatA.Player.Id);
        SelfView viewB = GameStateProjector.ToSelfView(game, seatB.Player.Id);

        Assert.Equal(expectedA, viewA.PokerSelection);
        Assert.Equal(expectedB, viewB.PokerSelection);
        Assert.All(expectedB, card => Assert.DoesNotContain(card, viewA.PokerSelection!));
        Assert.All(expectedA, card => Assert.DoesNotContain(card, viewB.PokerSelection!));
    }

    [Fact]
    public void ToGameStateView_AtTheMichiganSummary_MapsTheSettlementToTheView()
    {
        Room room = PokerRoom(2);
        PokerTestDriver.PlayMichiganToSettlement(room);
        Game game = room.Game!;

        Assert.Equal(GamePhase.MichiganComplete, game.GamePhase);
        MichiganSettlement settlement = game.CurrentMichiganSettlement!;

        GameStateView view = GameStateProjector.ToGameStateView(game);

        MichiganSummaryView summary = view.MichiganSummary!;
        Assert.Equal(settlement.WinnerSeatIndex, summary.WinnerSeatIndex);
        int expectedChipsWon = settlement.WinnerSeatIndex is null
            ? settlement.KittyChips
            : settlement.KittyChips + settlement.Payments.Sum(payment => payment.Chips);
        Assert.Equal(expectedChipsWon, summary.ChipsWon);
        Assert.Equal(
            settlement.Payments.Select(payment => (payment.SeatIndex, payment.Chips)),
            summary.Payments.Select(payment => (payment.SeatIndex, payment.Chips)));
    }

    [Fact]
    public void ToGameStateView_OutsideTheMichiganSummary_CarriesNoSummary()
    {
        Room room = PokerRoom(2);

        Assert.Null(GameStateProjector.ToGameStateView(room.Game!).MichiganSummary);
    }

    private static Room PokerRoom(int players)
    {
        Room room = new("ABCD", new Random(1), dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        for (int seat = 0; seat < players; seat++)
        {
            room.AddMember($"u{seat}", $"P{seat}");
            room.SetReady($"u{seat}", true);
        }
        room.StartGame();
        PokerTestDriver.DriveThroughDealTransition(room);
        return room;
    }

    private static void SelectAll(Room room)
    {
        Game game = room.Game!;
        foreach (Seat seat in game.CurrentDeal!.Seats)
            room.TrySelectPokerCards(UserIdOf(room, seat), seat.Hand.Cards.Take(5).ToList());
    }

    private static void FoldAllButTheBettor(Room room, Game game)
    {
        int bettor = game.CurrentPokerRound!.CurrentActorIndex;
        room.TryPokerAction(UserIdOf(room, game.CurrentDeal!.Seats[bettor]), PokerActionType.Bet, 5);
        while (game.GamePhase == GamePhase.PokerInProgress && game.CurrentPokerRound.Phase == PokerPhase.Betting)
        {
            Seat actor = game.CurrentDeal.Seats[game.CurrentPokerRound.CurrentActorIndex];
            room.TryPokerAction(UserIdOf(room, actor), PokerActionType.Fold, 0);
        }
    }

    private static string UserIdOf(Room room, Seat seat) =>
        room.Members().First(member => member.Player.Id == seat.Player.Id).UserId;

    private static Game StartedGame(out Player[] players)
    {
        players = [new Player(100, "Jeff"), new Player(100, "Ann")];
        Game game = new(players);
        game.StartNewDeal();
        game.StartHeartsPhase();
        game.StartPokerPhase();
        game.StartMichiganRound();
        return game;
    }
}
