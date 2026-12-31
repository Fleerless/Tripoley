using Microsoft.Extensions.Time.Testing;
using Tripoley.Api.Contracts;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class RoomTests
{
    [Fact]
    public void AddMember_InLobby_AddsAndReturnsTheStoredMember()
    {
        Room room = new("ABCD");

        RoomMember? member = room.AddMember(userId: "user-1", name: "Jeff");

        Assert.NotNull(member);
        Assert.Equal("user-1", member.UserId);
        Assert.Equal("Jeff", member.Player.Name);
        Assert.False(member.IsReady);
        Assert.True(member.IsConnected);
        Assert.Same(member, room.FindMember("user-1"));
    }

    [Fact]
    public void AddMember_GivesEachPlayerTheStartingChips()
    {
        Room room = new("ABCD");

        RoomMember member = room.AddMember("user-1", "Jeff")!;

        Assert.Equal(Game.StartingChips, member.Player.ChipCount);
    }

    [Fact]
    public void AddMember_BeyondMaxPlayerCount_ReturnsNull()
    {
        Room room = new("ABCD");
        for (int seat = 0; seat < Game.MaxPlayerCount; seat++)
            Assert.NotNull(room.AddMember($"user-{seat}", $"Player {seat}"));

        RoomMember? overflow = room.AddMember("user-extra", "Latecomer");

        Assert.Null(overflow);
    }

    [Fact]
    public void AddMember_WhenNotInLobby_ReturnsNull()
    {
        Room room = CreateStartedRoom();

        Assert.Null(room.AddMember("user-late", "Latecomer"));
    }

    [Fact]
    public void SetReady_TogglesTheStoredMember()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");

        bool set = room.SetReady("user-1", true);

        Assert.True(set);
        Assert.True(room.FindMember("user-1")!.IsReady);
    }

    [Fact]
    public void SetReady_UnknownUser_ReturnsFalse()
    {
        Room room = new("ABCD");

        Assert.False(room.SetReady("user-unknown", true));
    }

    [Fact]
    public void MarkDisconnected_KeepsTheSeatButFlagsItAway()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");

        RoomMember? member = room.MarkDisconnected("user-1");

        Assert.NotNull(member);
        Assert.False(member.IsConnected);
        Assert.Same(member, room.FindMember("user-1"));
    }

    [Fact]
    public void MarkDisconnected_UnknownUser_ReturnsNull()
    {
        Room room = new("ABCD");

        Assert.Null(room.MarkDisconnected("user-unknown"));
    }

    [Fact]
    public void MarkConnected_ReclaimsAnAwaySeat()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");
        room.MarkDisconnected("user-1");

        RoomMember? member = room.MarkConnected("user-1");

        Assert.NotNull(member);
        Assert.True(member.IsConnected);
    }

    [Fact]
    public void Room_IsAbandoned_OnlyOnceEveryMemberIsAwayAndPastTheCutoff()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", timeProvider: time);
        room.AddMember("user-1", "Jeff");
        room.AddMember("user-2", "Ann");

        room.MarkDisconnected("user-1");
        Assert.False(room.IsAbandonedSince(time.GetUtcNow()));

        room.MarkDisconnected("user-2");
        DateTimeOffset wentIdle = time.GetUtcNow();
        time.Advance(TimeSpan.FromMinutes(31));

        Assert.False(room.IsAbandonedSince(wentIdle - TimeSpan.FromMinutes(1)));
        Assert.True(room.IsAbandonedSince(time.GetUtcNow() - TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public void Room_Reconnecting_ClearsTheAbandonedClock()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", timeProvider: time);
        room.AddMember("user-1", "Jeff");
        room.MarkDisconnected("user-1");
        time.Advance(TimeSpan.FromHours(1));

        room.MarkConnected("user-1");

        Assert.False(room.IsAbandonedSince(time.GetUtcNow()));
    }

    [Fact]
    public void StartGame_WhenAllReadyAndEnoughPlayers_BeginsTheGame()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");

        bool started = room.StartGame();

        Assert.True(started);
        Assert.Equal(RoomState.InProgress, room.State);
        Assert.NotNull(room.Game);
    }

    [Fact]
    public void ReadGameSequenced_AssignsAStrictlyIncreasingSequencePerCall()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();

        (_, long first) = room.ReadGameSequenced((_, _) => 0);
        (_, long second) = room.ReadGameSequenced((_, _) => 0);
        (_, long third) = room.ReadGameSequenced((_, _) => 0);

        Assert.True(first < second && second < third);
    }

    [Fact]
    public void StartGame_WithFewerThanMinPlayers_ReturnsFalseAndStaysInLobby()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");

        bool started = room.StartGame();

        Assert.False(started);
        Assert.Equal(RoomState.Lobby, room.State);
        Assert.Null(room.Game);
    }

    [Fact]
    public void StartGame_WhenNotEveryoneIsReady_ReturnsFalseAndStaysInLobby()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");
        room.AddMember("user-2", "Ann");

        bool started = room.StartGame();

        Assert.False(started);
        Assert.Equal(RoomState.Lobby, room.State);
        Assert.Null(room.Game);
    }

    [Fact]
    public void StartGame_WhenAlreadyInProgress_ReturnsFalse()
    {
        Room room = CreateStartedRoom();

        Assert.False(room.StartGame());
    }

    [Fact]
    public void StartGame_WhenAReadyMemberIsAway_ReturnsFalseAndStaysInLobby()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.MarkDisconnected("user-2");

        bool started = room.StartGame();

        Assert.False(started);
        Assert.Equal(RoomState.Lobby, room.State);
    }

    [Fact]
    public void StartGame_AfterAnAwayMemberReconnects_BeginsTheGame()
    {
        Room room = new("ABCD");
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.MarkDisconnected("user-2");
        room.MarkConnected("user-2");

        Assert.True(room.StartGame());
        Assert.Equal(RoomState.InProgress, room.State);
    }

    [Fact]
    public void TryPlayCard_WhenStillInLobby_ReturnsFalse()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");

        Assert.False(room.TryPlayCard("user-1", new Card(Suit.Hearts, Rank.Two)));
    }

    [Fact]
    public void TryPlayCard_FromAnUnknownUser_ReturnsFalse()
    {
        Room room = CreateStartedRoom();

        Assert.False(room.TryPlayCard("user-unknown", new Card(Suit.Hearts, Rank.Two)));
    }

    [Fact]
    public void TryPlayCard_WhenTheLeaderPlaysALegalOpeningCard_ReturnsTrue()
    {
        Room room = CreateStartedRoom();
        Game game = room.Game!;

        int leaderIndex = game.CurrentMichiganRound!.CurrentLeaderIndex;
        Seat leaderSeat = game.CurrentDeal!.Seats[leaderIndex];

        Card legalLead = leaderSeat.Hand.Cards.OrderBy(card => card.Suit).ThenBy(card => card.Rank).First();
        string leaderUser = room.Members()
            .First(member => member.Player.Id == leaderSeat.Player.Id).UserId;

        Assert.True(room.TryPlayCard(leaderUser, legalLead));
    }

    [Fact]
    public void AdvanceToNextDeal_WhenStillInLobby_ReturnsFalse()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");

        Assert.False(room.AdvanceToNextDeal());
        Assert.Equal(RoomState.Lobby, room.State);
    }

    [Fact]
    public void AdvanceToNextDeal_MidRound_ReturnsFalseAndLeavesTheRoundRunning()
    {
        Room room = CreateStartedRoom();

        bool advanced = room.AdvanceToNextDeal();

        Assert.False(advanced);
        Assert.Equal(RoomState.InProgress, room.State);
        Assert.Equal(GamePhase.MichiganRummyInProgress, room.Game!.GamePhase);
    }

    [Fact]
    public void AdvanceToNextDeal_AfterARoundSettles_StartsAFreshRound()
    {
        Room room = CreateStartedRoom();
        PlayOutRound(room);
        Assert.Equal(GamePhase.WaitingForDeal, room.Game!.GamePhase);

        bool advanced = room.AdvanceToNextDeal();
        PokerTestDriver.AnteAll(room);
        PokerTestDriver.DriveThroughDealTransition(room);

        Assert.True(advanced);
        Assert.Equal(RoomState.InProgress, room.State);
        Assert.Equal(GamePhase.PokerInProgress, room.Game.GamePhase);
        Assert.NotNull(room.Game.CurrentPokerRound);
    }

    [Fact]
    public void AdvanceToNextDeal_OnLaterDeals_WaitsAtTheAnteGateInsteadOfDealing()
    {
        Room room = CreateStartedRoom();
        int dealtNumber = room.Game!.DealNumber;
        PlayOutRound(room);

        bool advanced = room.AdvanceToNextDeal();

        Assert.True(advanced);
        Assert.Equal(GamePhase.AwaitingAntes, room.Game.GamePhase);
        Assert.Equal(dealtNumber, room.Game.DealNumber);

        AnteGateView? gate = GameStateProjector.ToGameStateView(room.Game).AnteGate;
        Assert.NotNull(gate);
        Assert.Equal(room.Game.Pools.AnteCost, gate!.Cost);
        Assert.Equal(room.Game.CurrentDeal!.Seats.Count, gate.SeatsOwing.Count);
    }

    [Fact]
    public void AdvanceToNextDeal_AntesBotsAutomaticallySoOnlyHumansOweAtTheGate()
    {
        Room room = new("ABCD", new Random(1), dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "human", "Jeff");
        RoomMember bot = room.AddBot()!;
        room.StartGame();
        PlayOutRound(room);

        room.AdvanceToNextDeal();

        Assert.Equal(GamePhase.AwaitingAntes, room.Game!.GamePhase);
        Guid humanId = room.FindMember("human")!.Player.Id;
        Assert.False(room.Game.OwesAnte(bot.Player.Id));
        Assert.True(room.Game.OwesAnte(humanId));
    }

    [Fact]
    public void OverdueAnteUserIds_ReportsOwingHumansOnlyAfterTheDeadlinePasses()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", new Random(1), time, TimeSpan.Zero, TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PlayOutRound(room);
        room.AdvanceToNextDeal();

        Assert.Empty(room.OverdueAnteUserIds());

        time.Advance(TimeSpan.FromSeconds(31));

        Assert.Equal(["user-1", "user-2"], room.OverdueAnteUserIds().OrderBy(id => id));
    }

    [Fact]
    public void AdvanceToNextDeal_HoldsABrokeAccountAtTheGateUntilTheyTopUpAndAnte()
    {
        Room room = CreateStartedRoomWithAccounts(out _, out Guid bobAccount, new FakeTimeProvider());
        PlayOutRound(room);
        DrainChips(room, "user-bob");

        room.AdvanceToNextDeal();

        Assert.Equal(GamePhase.AwaitingAntes, room.Game!.GamePhase);
        Assert.True(room.TryAnte("user-alice"));
        Assert.False(room.TryAnte("user-bob"));

        Assert.True(room.TryTopUp(bobAccount, "stripe:cs_1", 100));

        Assert.True(room.TryAnte("user-bob"));
        Assert.Equal(GamePhase.DealComplete, room.Game.GamePhase);
    }

    [Fact]
    public void OverdueAnteUserIds_IncludesABrokeAccountWhoNeverTopsUp()
    {
        FakeTimeProvider time = new();
        Room room = CreateStartedRoomWithAccounts(out _, out _, time);
        PlayOutRound(room);
        DrainChips(room, "user-bob");
        room.AdvanceToNextDeal();
        room.TryAnte("user-alice");

        time.Advance(TimeSpan.FromSeconds(31));

        Assert.Equal(["user-bob"], room.OverdueAnteUserIds());
    }

    [Fact]
    public void CashOutAtGate_WhenEveryGateHumanTimesOut_RefundsAllChipsIncludingTheAutoWinnersSweptPools()
    {
        FakeTimeProvider time = new();
        Room room = CreateStartedRoomWithAccounts(out Guid aliceAccount, out Guid bobAccount, time);
        PlayOutRound(room);
        room.AdvanceToNextDeal();

        int totalBefore = TotalChips(room);
        time.Advance(TimeSpan.FromSeconds(31));

        foreach (string userId in room.OverdueAnteUserIds())
            room.CashOutAtGate(userId);

        var refunds = room.TakePendingLeaverRefunds();
        Assert.Equal(new HashSet<Guid> { aliceAccount, bobAccount }, refunds.Select(r => r.AccountId).ToHashSet());
        Assert.Equal(totalBefore, refunds.Sum(r => r.Chips));
        Assert.Empty(room.Members());
    }

    [Fact]
    public void TryTopUp_WhenTheRoomIsNotInProgressOrTheAccountIsNotSeated_ReturnsFalse()
    {
        Room lobby = new("ABCD");
        Guid account = Guid.NewGuid();
        lobby.AddMember("user-alice", "Alice", account);
        Room started = CreateStartedRoomWithAccounts(out _, out _, new FakeTimeProvider());

        Assert.False(lobby.TryTopUp(account, "stripe:cs_1", 100));
        Assert.False(started.TryTopUp(Guid.NewGuid(), "stripe:cs_2", 100));
    }

    [Fact]
    public void TryTopUp_AddsChipsOnceForTheSamePurchase()
    {
        Room room = CreateStartedRoomWithAccounts(out Guid aliceAccount, out _, new FakeTimeProvider());
        int before = room.FindMember("user-alice")!.Player.ChipCount;

        Assert.True(room.TryTopUp(aliceAccount, "stripe:cs_1", 100));
        Assert.True(room.TryTopUp(aliceAccount, "stripe:cs_1", 100));

        Assert.Equal(before + 100, room.FindMember("user-alice")!.Player.ChipCount);
    }

    [Fact]
    public void TryTopUp_AfterTheWalletsSettled_ReturnsFalseSoTheChipsGoToTheWalletInstead()
    {
        Room room = CreateStartedRoomWithAccounts(out Guid aliceAccount, out _, new FakeTimeProvider());
        room.SettleWallets(force: true);
        int before = room.FindMember("user-alice")!.Player.ChipCount;

        Assert.False(room.TryTopUp(aliceAccount, "stripe:cs_1", 100));
        Assert.Equal(before, room.FindMember("user-alice")!.Player.ChipCount);
    }

    [Fact]
    public void AnteSecondsRemaining_CountsDownFromTheGateDeadlineAndIsNullOtherwise()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", new Random(1), time, TimeSpan.Zero, TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PlayOutRound(room);

        Assert.Null(room.AnteSecondsRemaining());

        room.AdvanceToNextDeal();
        Assert.Equal(30, room.AnteSecondsRemaining());

        time.Advance(TimeSpan.FromSeconds(21));
        Assert.Equal(9, room.AnteSecondsRemaining());
    }

    [Fact]
    public void TryAnte_ByEveryoneAtTheGate_DealsTheNextHand()
    {
        Room room = CreateStartedRoom();
        PlayOutRound(room);
        room.AdvanceToNextDeal();

        foreach (RoomMember member in room.Members())
            room.TryAnte(member.UserId);

        Assert.Equal(GamePhase.DealComplete, room.Game!.GamePhase);
        Assert.Empty(room.OverdueAnteUserIds());
    }

    [Fact]
    public void PlayingAFullGame_EndsCompletedWithACleanFinalProjection()
    {
        const int seed = 1;
        Room room = CreateStartedRoom(new Random(seed));

        int safety = 0;
        while (room.State == RoomState.InProgress && safety++ < 100)
        {
            PlayOutRound(room);
            room.AdvanceToNextDeal();
            PokerTestDriver.AnteAll(room);
        }

        Assert.True(room.State == RoomState.Completed, $"Seed {seed}: game never completed within {safety} deals.");
        Assert.Equal(GamePhase.GameComplete, room.Game!.GamePhase);
        Assert.NotNull(room.Game.CurrentMichiganRound);

        GameStateView view = GameStateProjector.ToGameStateView(room.Game);
        Assert.Equal(GamePhase.GameComplete, view.Phase);
        Assert.Empty(view.Seats);
        Assert.Null(view.CurrentLeaderIndex);
        Assert.Null(view.LastPlayedCard);
        Assert.Null(view.WinnerIndex);
    }

    [Fact]
    public void NoWinnerRound_OnlyHappensWhenEveryHandHoldsOnlyTheStoppedSuit()
    {
        for (int seed = 0; seed < 40; seed++)
        {
            Room room = CreateStartedRoom(new Random(seed));
            while (room.State == RoomState.InProgress)
            {
                Game g = room.Game!;
                PlayOutRound(room);
                MichiganRound round = g.CurrentMichiganRound!;
                if (round.WinnerIndex is null && g.CurrentDeal is { } deal && round.LastPlayedCard is { } last)
                {
                    foreach (Seat seat in deal.Seats)
                        Assert.True(
                            seat.Hand.Cards.All(c => c.Suit == last.Suit),
                            $"Seed {seed}: draw while a seat still holds a non-{last.Suit} card: "
                                + string.Join(",", seat.Hand.Cards.Select(c => $"{c.Rank}{c.Suit}")));
                }
                room.AdvanceToNextDeal();
                PokerTestDriver.AnteAll(room);
            }
        }
    }

    [Fact]
    public void Leave_UnknownUser_ReturnsFalse()
    {
        Room room = new("ABCD");

        Assert.False(room.Leave("user-unknown"));
    }

    [Fact]
    public void Leave_WhileStillInTheLobby_RemovesTheMember()
    {
        Room room = new("ABCD");
        room.AddMember("user-1", "Jeff");
        room.AddMember("user-2", "Ann");

        bool left = room.Leave("user-1");

        Assert.True(left);
        Assert.Null(room.FindMember("user-1"));
        Assert.Single(room.Members());
        Assert.Equal(RoomState.Lobby, room.State);
    }

    [Fact]
    public void Leave_DuringALiveGame_AbandonsTheSeatAndRemovesTheMember()
    {
        Room room = CreateThreePlayerRoom();
        Guid leaverId = room.FindMember("user-1")!.Player.Id;

        bool left = room.Leave("user-1");

        Assert.True(left);
        Assert.Null(room.FindMember("user-1"));
        Assert.Equal(RoomState.InProgress, room.State);
        Assert.Equal(GamePhase.MichiganRummyInProgress, room.Game!.GamePhase);
        // The engine still marks the seat so the remaining players see it as "left".
        Assert.True(room.Game.IsAbandoned(leaverId));
    }

    [Fact]
    public void Leave_WhenOnlyOnePlayerRemains_CompletesViaWalkoverAndSweepsPoolsToTheSurvivor()
    {
        Room room = CreateStartedRoom();
        Player survivor = room.FindMember("user-2")!.Player;

        bool left = room.Leave("user-1");

        Assert.True(left);
        Assert.Equal(RoomState.Completed, room.State);
        Assert.Equal(GamePhase.GameComplete, room.Game!.GamePhase);
        // Leaver forfeits their 91-chip stack into the pools (18 + 91 = 109); the survivor sweeps it all.
        Assert.Equal(200, survivor.ChipCount);
        Assert.All(Enum.GetValues<ChipPoolType>(), type => Assert.Equal(0, room.Game.Pools.Get(type).ChipCount));
    }

    [Fact]
    public void ForcePokerConfirmIfExpired_ForcesTheGatePastThe30SecondDeadline()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", new Random(1), time, TimeSpan.Zero, TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PokerTestDriver.DriveToShowdownGate(room);
        Assert.Equal(PokerPhase.AwaitingConfirmation, room.Game!.CurrentPokerRound!.Phase);

        Assert.False(room.ForcePokerConfirmIfExpired());
        time.Advance(TimeSpan.FromSeconds(31));
        Assert.True(room.ForcePokerConfirmIfExpired());

        Assert.Equal(GamePhase.MichiganRummyInProgress, room.Game.GamePhase);
    }

    [Fact]
    public void DealTransition_RestsAtEachBeatUntilItsServerTimerElapses()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", new Random(1), time,
            dealAnimationDuration: TimeSpan.FromSeconds(2), revealDuration: TimeSpan.FromSeconds(7));
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();

        Assert.Equal(GamePhase.DealComplete, room.Game!.GamePhase);
        Assert.False(room.AdvanceTransitionIfDue());

        time.Advance(TimeSpan.FromSeconds(2));
        Assert.True(room.AdvanceTransitionIfDue());
        Assert.Equal(GamePhase.HeartsInProgress, room.Game.GamePhase);

        Assert.False(room.AdvanceTransitionIfDue());
        time.Advance(TimeSpan.FromSeconds(7));
        Assert.True(room.AdvanceTransitionIfDue());
        Assert.Equal(GamePhase.PokerInProgress, room.Game.GamePhase);
    }

    [Fact]
    public void Michigan_HoldsAtTheSummaryUntilAdvanced_ThenOpensTheNextAnteGate()
    {
        Room room = new("ABCD", new Random(1), dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PokerTestDriver.PlayMichiganToSettlement(room);

        Assert.Equal(GamePhase.MichiganComplete, room.Game!.GamePhase);
        Assert.NotNull(room.Game.CurrentMichiganSettlement);

        Assert.True(room.AdvanceTransitionIfDue());
        Assert.Equal(GamePhase.AwaitingAntes, room.Game.GamePhase);
    }

    [Fact]
    public void Michigan_RevealTransition_CompletesTheGameWhenTooFewCanAnte()
    {
        Room room = new("ABCD", new Random(1), dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PokerTestDriver.PlayMichiganToSettlement(room);
        DrainChips(room, "user-2");

        Assert.True(room.AdvanceTransitionIfDue());
        Assert.Equal(RoomState.Completed, room.State);
        Assert.Equal(GamePhase.GameComplete, room.Game!.GamePhase);
    }

    [Fact]
    public void GhostConfirmPoker_AtTheGate_LetsTheTableAdvanceWithoutTheDisconnectedPlayer()
    {
        Room room = new("ABCD", new Random(1), dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PokerTestDriver.DriveToShowdownGate(room);

        Assert.True(room.ConfirmPokerResult("user-1"));
        Assert.Equal(GamePhase.PokerInProgress, room.Game!.GamePhase);
        Assert.True(room.GhostConfirmPoker("user-2"));

        Assert.Equal(GamePhase.MichiganRummyInProgress, room.Game.GamePhase);
    }

    private static Room CreateThreePlayerRoom(Random? random = null)
    {
        Room room = new("ABCD", random, dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        AddReadyMember(room, "user-3", "Cy");
        room.StartGame();
        PokerTestDriver.DriveToMichigan(room);
        return room;
    }

    private static Room CreateStartedRoom() => CreateStartedRoom(random: null);

    private static Room CreateStartedRoom(Random? random)
    {
        Room room = new("ABCD", random, dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero);
        AddReadyMember(room, "user-1", "Jeff");
        AddReadyMember(room, "user-2", "Ann");
        room.StartGame();
        PokerTestDriver.DriveToMichigan(room);
        return room;
    }

    [Fact]
    public void Constructor_DefaultsToTheStandardAnteAndRaise()
    {
        Room room = new("ABCD");

        Assert.Equal(Game.DefaultAnteAmount, room.AnteAmount);
        Assert.Equal(Game.DefaultBetLimit, room.MaxRaise);
        Assert.Equal(Game.DefaultAnteAmount * ChipPools.PoolCount, room.AntePerDeal);
    }

    [Fact]
    public void StartGame_ForwardsTheConfiguredAnteToTheGamePools()
    {
        Room room = new("ABCD", anteAmount: 3, betLimit: 15);
        AddReadyMember(room, "c0", "Alice");
        AddReadyMember(room, "c1", "Bob");

        Assert.True(room.StartGame());

        Assert.Equal(3, room.Game!.Pools.AnteAmount);
        Assert.Equal(3 * ChipPools.PoolCount, room.Game.Pools.AnteCost);
        Assert.Equal(3 * ChipPools.PoolCount, room.AntePerDeal);
        Assert.Equal(15, room.MaxRaise);
    }

    [Fact]
    public void ApplyBuyIns_SetsEachWalletSeatStackToItsWithdrawnAmountAndLeavesGuestsAlone()
    {
        Room room = new("ABCD");
        Guid alice = Guid.NewGuid();
        Guid bob = Guid.NewGuid();
        room.AddMember("c0", "Alice", alice);
        room.AddMember("c1", "Bob", bob);
        room.AddMember("c2", "Guest");

        room.ApplyBuyIns(new Dictionary<Guid, int> { [alice] = 250, [bob] = 30 });

        Assert.Equal(250, room.FindMember("c0")!.Player.ChipCount);
        Assert.Equal(30, room.FindMember("c1")!.Player.ChipCount);
        Assert.Equal(Game.StartingChips, room.FindMember("c2")!.Player.ChipCount);
    }

    private static Room CreateStartedRoomWithAccounts(out Guid aliceAccount, out Guid bobAccount, TimeProvider time)
    {
        aliceAccount = Guid.NewGuid();
        bobAccount = Guid.NewGuid();
        Room room = new("ABCD", new Random(1), time, TimeSpan.Zero, TimeSpan.Zero);
        room.AddMember("user-alice", "Alice", aliceAccount);
        room.AddMember("user-bob", "Bob", bobAccount);
        room.SetReady("user-alice", true);
        room.SetReady("user-bob", true);
        room.StartGame();
        return room;
    }

    private static void DrainChips(Room room, string userId)
    {
        Player player = room.FindMember(userId)!.Player;
        player.TryRemoveChips(player.ChipCount);
    }

    private static int TotalChips(Room room) =>
        room.Members().Sum(member => member.Player.ChipCount)
        + Enum.GetValues<ChipPoolType>().Sum(type => room.Game!.Pools.Get(type).ChipCount);

    private static void AddReadyMember(Room room, string userId, string name)
    {
        room.AddMember(userId, name);
        room.SetReady(userId, true);
    }

    private static void PlayOutRound(Room room)
    {
        PokerTestDriver.PlayMichiganToSettlement(room);
        room.Game!.EndMichiganSummary();
    }
}
