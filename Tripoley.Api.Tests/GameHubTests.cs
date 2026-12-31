using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Tripoley.Api.Analytics;
using Tripoley.Api.Contracts;
using Tripoley.Api.Hubs;
using Tripoley.Api.Rooms;
using Tripoley.Data;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class GameHubTests
{
    private static GameHub BuildHub(
        IRoomRegistry registry,
        string identity,
        out IHubCallerClients clients,
        out IGroupManager groups)
        => BuildHub(registry, identity, TestServices.NoAccounts(), out clients, out groups);

    private static GameHub BuildHub(
        IRoomRegistry registry,
        string identity,
        IAccountRepository accounts,
        out IHubCallerClients clients,
        out IGroupManager groups,
        IGameAnalytics? analytics = null)
    {
        var caller = Substitute.For<ISingleClientProxy>();
        var clientProxies = new Dictionary<string, ISingleClientProxy>();
        var userProxies = new Dictionary<string, ISingleClientProxy>();
        var groupProxies = new Dictionary<string, IClientProxy>();

        clients = Substitute.For<IHubCallerClients>();
        clients.Caller.Returns(caller);
        clients.Client(Arg.Any<string>())
            .Returns(call => Cached(clientProxies, (string)call[0]!, () => Substitute.For<ISingleClientProxy>()));
        clients.User(Arg.Any<string>())
            .Returns(call => Cached(userProxies, (string)call[0]!, () => Substitute.For<ISingleClientProxy>()));
        clients.Group(Arg.Any<string>())
            .Returns(call => Cached(groupProxies, (string)call[0]!, () => Substitute.For<IClientProxy>()));

        groups = Substitute.For<IGroupManager>();

        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns(identity);
        context.UserIdentifier.Returns(identity);

        return new GameHub(registry, accounts, TestServices.Settlement(), analytics ?? new NullGameAnalytics(), NullLogger<GameHub>.Instance)
        { Clients = clients, Groups = groups, Context = context };
    }

    private static TProxy Cached<TProxy>(Dictionary<string, TProxy> cache, string key, Func<TProxy> factory)
    {
        if (!cache.TryGetValue(key, out TProxy? proxy))
        {
            proxy = factory();
            cache[key] = proxy;
        }
        return proxy;
    }

    private static T LastMessage<T>(IClientProxy proxy, string eventName)
    {
        object?[] payload = proxy.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(IClientProxy.SendCoreAsync))
            .Select(call => call.GetArguments())
            .Where(args => (string)args[0]! == eventName)
            .Select(args => (object?[])args[1]!)
            .Last();
        return (T)payload[0]!;
    }

    private const string LobbyGroup = "__lobby__";

    private static InMemoryRoomRegistry NewRegistry() =>
        new(dealAnimationDuration: TimeSpan.Zero, revealDuration: TimeSpan.Zero, random: new Random(1));

    private static Room StartedRoom(IRoomRegistry registry)
    {
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        Assert.True(room.StartGame());
        PokerTestDriver.DriveToMichigan(room);
        return room;
    }

    [Fact]
    public async Task CreateRoom_RegistersTheRoomAndJoinsItsGroup()
    {
        var registry = NewRegistry();
        var hub = BuildHub(registry, "c1", out _, out var groups);

        RoomView view = await hub.CreateRoom();

        Assert.False(string.IsNullOrWhiteSpace(view.Code));
        Room? room = registry.Find(view.Code);
        Assert.NotNull(room);
        Assert.NotNull(room!.FindMember("c1"));
        await groups.Received().AddToGroupAsync("c1", view.Code, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateRoom_CarriesTheChosenStakesOntoTheRoomAndView()
    {
        var registry = NewRegistry();
        var hub = BuildHub(registry, "c1", out _, out _);

        RoomView view = await hub.CreateRoom(anteAmount: 2, maxRaise: 20);

        Assert.Equal(2 * ChipPools.PoolCount, view.AntePerDeal);
        Assert.Equal(20, view.MaxRaise);
        Assert.Equal(2, registry.Find(view.Code)!.AnteAmount);
        Assert.Equal(20, registry.Find(view.Code)!.MaxRaise);
    }

    [Fact]
    public async Task CreateRoom_ClampsOutOfRangeStakes()
    {
        var registry = NewRegistry();
        var hub = BuildHub(registry, "c1", out _, out _);

        RoomView view = await hub.CreateRoom(anteAmount: 999, maxRaise: 0);

        Assert.Equal(5 * ChipPools.PoolCount, view.AntePerDeal);
        Assert.Equal(1, view.MaxRaise);
    }

    [Fact]
    public async Task CreateRoom_WhenAlreadyInARoom_Throws()
    {
        var registry = NewRegistry();
        var hub = BuildHub(registry, "c1", out _, out _);
        await hub.CreateRoom();

        await Assert.ThrowsAsync<HubException>(() => hub.CreateRoom());
    }

    [Fact]
    public async Task JoinRoom_WithBlankCode_Throws()
    {
        var hub = BuildHub(NewRegistry(), "c1", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.JoinRoom("   "));
    }

    [Fact]
    public async Task JoinRoom_WithUnknownCode_Throws()
    {
        var hub = BuildHub(NewRegistry(), "c1", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.JoinRoom("ZZZZZZ"));
    }

    [Fact]
    public async Task JoinRoom_WithAnOpenRoom_AddsTheMember()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var hub = BuildHub(registry, "c1", out _, out _);

        RoomView view = await hub.JoinRoom(room.Code);

        Assert.Equal(room.Code, view.Code);
        Assert.NotNull(room.FindMember("c1"));
    }

    [Fact]
    public async Task SetReady_InALobby_MarksTheMemberReady()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c1", "Alice");
        var hub = BuildHub(registry, "c1", out _, out _);

        await hub.SetReady(true);

        Assert.True(room.FindMember("c1")!.IsReady);
    }

    [Fact]
    public async Task JoinRoom_WhenTheGameHasStarted_Throws()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        var hub = BuildHub(registry, "late", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.JoinRoom(room.Code));
    }

    [Fact]
    public async Task SetReady_WhenNotInARoom_Throws()
    {
        var hub = BuildHub(NewRegistry(), "nobody", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.SetReady(true));
    }

    [Fact]
    public async Task StartGame_WhenNotInARoom_Throws()
    {
        var hub = BuildHub(NewRegistry(), "nobody", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.StartGame());
    }

    [Fact]
    public async Task PlayCard_WhenNotInARoom_Throws()
    {
        var hub = BuildHub(NewRegistry(), "nobody", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.PlayCard(new CardDto(Suit.Spades, Rank.Two)));
    }

    [Fact]
    public async Task Ante_WhenNotInARoom_Throws()
    {
        var hub = BuildHub(NewRegistry(), "nobody", out _, out _);
        await Assert.ThrowsAsync<HubException>(() => hub.Ante());
    }

    [Fact]
    public async Task Ante_WhenNoAnteIsOwed_Throws()
    {
        var registry = NewRegistry();
        StartedRoom(registry);
        var hub = BuildHub(registry, "c0", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.Ante());
    }

    [Fact]
    public async Task StartGame_WithoutEnoughReadyPlayers_Throws()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var hub = BuildHub(registry, "c0", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.StartGame());
    }

    [Fact]
    public async Task StartGame_WithReadyPlayers_StartsTheGame()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        var hub = BuildHub(registry, "c0", out _, out _);

        await hub.StartGame();

        Assert.Equal(RoomState.InProgress, room.State);
    }

    private static (IRoomRegistry registry, Room room) AccountRoom(BuyInResult buyIn, out IAccountRepository accounts)
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice", Guid.NewGuid());
        room.AddMember("c1", "Bob", Guid.NewGuid());
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        accounts = Substitute.For<IAccountRepository>();
        accounts.TryWithdrawAllAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new WithdrawAllResult(buyIn, new Dictionary<Guid, int>()));
        return (registry, room);
    }

    [Fact]
    public async Task StartGame_WithAccountsThatCanAfford_DebitsAndStarts()
    {
        var (registry, room) = AccountRoom(BuyInResult.Success, out var accounts);
        var hub = BuildHub(registry, "c0", accounts, out _, out _);

        await hub.StartGame();

        Assert.Equal(RoomState.InProgress, room.State);
        await accounts.Received(1).TryWithdrawAllAsync(
            Arg.Is<IReadOnlyList<Guid>>(ids => ids.Count == 2), room.AntePerDeal, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartGame_WhenAnAccountCannotAfford_FailsWithoutStarting()
    {
        var (registry, room) = AccountRoom(BuyInResult.InsufficientFunds, out var accounts);
        var hub = BuildHub(registry, "c0", accounts, out _, out _);

        var ex = await Assert.ThrowsAsync<HubException>(() => hub.StartGame());

        Assert.Contains("chips", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(RoomState.Lobby, room.State);
    }

    [Fact]
    public async Task StartGame_WhenAnAccountHasNoRow_AsksToSignInAgain()
    {
        var (registry, room) = AccountRoom(BuyInResult.UnknownAccount, out var accounts);
        var hub = BuildHub(registry, "c0", accounts, out _, out _);

        var ex = await Assert.ThrowsAsync<HubException>(() => hub.StartGame());

        Assert.Contains("sign in again", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(RoomState.Lobby, room.State);
    }

    [Fact]
    public async Task StartGame_WhenAWalletMemberLeavesDuringBuyIn_RefundsOnlyTheirWithdrawnChips()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var carol = Guid.NewGuid();
        room.AddMember("c0", "Alice", alice);
        room.AddMember("c1", "Bob", bob);
        room.AddMember("c2", "Carol", carol);
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        room.SetReady("c2", true);

        var amounts = new Dictionary<Guid, int> { [alice] = 300, [bob] = 300, [carol] = 300 };
        var accounts = Substitute.For<IAccountRepository>();
        accounts.TryWithdrawAllAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                room.Leave("c2");
                return new WithdrawAllResult(BuyInResult.Success, amounts);
            });
        var hub = BuildHub(registry, "c0", accounts, out _, out _);

        await hub.StartGame();

        Assert.Equal(RoomState.InProgress, room.State);
        await accounts.Received(1).CreditAsync(carol, 300, Arg.Any<CancellationToken>());
        await accounts.DidNotReceive().CreditAsync(alice, Arg.Any<int>(), Arg.Any<CancellationToken>());
        await accounts.DidNotReceive().CreditAsync(bob, Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartGame_WhenStartFailsAfterBuyIn_RefundsEveryWithdrawnAmount()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        room.AddMember("c0", "Alice", alice);
        room.AddMember("c1", "Bob", bob);
        room.SetReady("c0", true);
        room.SetReady("c1", true);

        var amounts = new Dictionary<Guid, int> { [alice] = 150, [bob] = 250 };
        var accounts = Substitute.For<IAccountRepository>();
        accounts.TryWithdrawAllAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                room.SetReady("c1", false);
                return new WithdrawAllResult(BuyInResult.Success, amounts);
            });
        var hub = BuildHub(registry, "c0", accounts, out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.StartGame());

        Assert.Equal(RoomState.Lobby, room.State);
        await accounts.Received(1).CreditAsync(alice, 150, Arg.Any<CancellationToken>());
        await accounts.Received(1).CreditAsync(bob, 250, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PlayCard_WithAnIllegalMove_Throws()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        var hub = BuildHub(registry, "c0", out _, out _);

        Guid c0Id = room.Members().First(member => member.UserId == "c0").Player.Id;
        var c0Hand = room.Game!.CurrentDeal!.Seats.First(seat => seat.Player.Id == c0Id).Hand.Cards;
        CardDto notHeld = (
            from Suit suit in Enum.GetValues<Suit>()
            from Rank rank in Enum.GetValues<Rank>()
            where !c0Hand.Any(card => card.Suit == suit && card.Rank == rank)
            select new CardDto(suit, rank)).First();

        await Assert.ThrowsAsync<HubException>(() => hub.PlayCard(notHeld));
    }

    [Fact]
    public async Task PlayCard_WithALegalLead_IsAccepted()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        Game game = room.Game!;
        int leaderIndex = game.CurrentMichiganRound!.CurrentLeaderIndex;
        Seat leaderSeat = game.CurrentDeal!.Seats[leaderIndex];
        Card lead = leaderSeat.Hand.Cards.First(card => RunEngine.CanLeadRun(leaderSeat.Hand, card));
        RoomMember leader = room.Members().First(member => member.Player.Id == leaderSeat.Player.Id);
        var hub = BuildHub(registry, leader.UserId, out _, out _);

        await hub.PlayCard(new CardDto(lead.Suit, lead.Rank));

        Assert.DoesNotContain(lead, leaderSeat.Hand.Cards);
    }

    [Fact]
    public async Task PlayCard_SendsEachMemberOnlyTheirOwnHand()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        Game game = room.Game!;
        int leaderIndex = game.CurrentMichiganRound!.CurrentLeaderIndex;
        Seat leaderSeat = game.CurrentDeal!.Seats[leaderIndex];
        Card lead = leaderSeat.Hand.Cards.First(card => RunEngine.CanLeadRun(leaderSeat.Hand, card));
        RoomMember leader = room.Members().First(member => member.Player.Id == leaderSeat.Player.Id);
        var hub = BuildHub(registry, leader.UserId, out var clients, out _);

        await hub.PlayCard(new CardDto(lead.Suit, lead.Rank));

        foreach (RoomMember member in room.Members())
        {
            Seat seat = game.CurrentDeal!.Seats.First(s => s.Player.Id == member.Player.Id);
            var expected = seat.Hand.Cards.Select(card => new CardDto(card.Suit, card.Rank)).ToList();
            SelfView self = LastMessage<SelfView>(clients.User(member.UserId), ClientEvents.HandUpdated);
            Assert.Equal(expected, self.Hand);
        }
    }

    [Fact]
    public async Task PlayCard_GivesDifferentMembersDifferentHands()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        Game game = room.Game!;
        int leaderIndex = game.CurrentMichiganRound!.CurrentLeaderIndex;
        Seat leaderSeat = game.CurrentDeal!.Seats[leaderIndex];
        Card lead = leaderSeat.Hand.Cards.First(card => RunEngine.CanLeadRun(leaderSeat.Hand, card));
        RoomMember leader = room.Members().First(member => member.Player.Id == leaderSeat.Player.Id);
        var hub = BuildHub(registry, leader.UserId, out var clients, out _);

        await hub.PlayCard(new CardDto(lead.Suit, lead.Rank));

        SelfView alice = LastMessage<SelfView>(clients.User("c0"), ClientEvents.HandUpdated);
        SelfView bob = LastMessage<SelfView>(clients.User("c1"), ClientEvents.HandUpdated);
        Assert.NotEqual(alice.Hand, bob.Hand);
    }

    [Fact]
    public async Task CreateRoom_BroadcastsTheOpenRoomToTheLobby()
    {
        var registry = NewRegistry();
        var hub = BuildHub(registry, "c1", out var clients, out _);

        RoomView view = await hub.CreateRoom();

        var rooms = LastMessage<IReadOnlyList<OpenRoomView>>(clients.Group(LobbyGroup), ClientEvents.OpenRoomsUpdated);
        Assert.Contains(rooms, room => room.Code == view.Code);
    }

    [Fact]
    public async Task JoinRoom_BroadcastsTheUpdatedLobbyToTheRoom()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var hub = BuildHub(registry, "c1", out var clients, out _);

        await hub.JoinRoom(room.Code);

        RoomView lobby = LastMessage<RoomView>(clients.Group(room.Code), ClientEvents.LobbyUpdated);
        Assert.Equal(2, lobby.Members.Count);
        Assert.Contains(lobby.Members, member => member.Name == "Alice");
    }

    [Fact]
    public async Task AddBot_InTheLobby_AddsABotToTheRoom()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var hub = BuildHub(registry, "c0", out var clients, out _);

        await hub.AddBot();

        RoomView lobby = LastMessage<RoomView>(clients.Group(room.Code), ClientEvents.LobbyUpdated);
        Assert.Contains(lobby.Members, member => member.IsBot);
    }

    [Fact]
    public async Task RemoveBot_DropsTheBotFromTheRoom()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var bot = room.AddBot()!;
        var hub = BuildHub(registry, "c0", out var clients, out _);

        await hub.RemoveBot(bot.Player.Id.ToString());

        RoomView lobby = LastMessage<RoomView>(clients.Group(room.Code), ClientEvents.LobbyUpdated);
        Assert.DoesNotContain(lobby.Members, member => member.IsBot);
    }

    [Fact]
    public async Task SetBotStrength_BroadcastsTheSharedAggressionToTheRoom()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var hub = BuildHub(registry, "c0", out var clients, out _);

        await hub.SetBotStrength(0.8);

        RoomView lobby = LastMessage<RoomView>(clients.Group(room.Code), ClientEvents.LobbyUpdated);
        Assert.Equal(0.8, lobby.BotAggression);
    }

    [Fact]
    public async Task StartGame_BroadcastsGameStateToTheRoomAndHandsToEachMember()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        var hub = BuildHub(registry, "c0", out var clients, out _);

        await hub.StartGame();

        GameStateView state = LastMessage<GameStateView>(clients.Group(room.Code), ClientEvents.GameStateUpdated);
        Assert.Equal(GamePhase.DealComplete, state.Phase);
        Assert.True(state.Sequence > 0);
        SelfView alice = LastMessage<SelfView>(clients.User("c0"), ClientEvents.HandUpdated);
        SelfView bob = LastMessage<SelfView>(clients.User("c1"), ClientEvents.HandUpdated);
        Assert.NotEmpty(alice.Hand);
        Assert.NotEmpty(bob.Hand);
    }

    [Fact]
    public async Task LeaveRoom_WhenNotInARoom_Throws()
    {
        var hub = BuildHub(NewRegistry(), "nobody", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.LeaveRoom());
    }

    [Fact]
    public async Task LeaveRoom_FromALobby_ReturnsTheCallerToTheLobbyGroup()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        var hub = BuildHub(registry, "c1", out var clients, out var groups);

        await hub.LeaveRoom();

        Assert.Null(room.FindMember("c1"));
        await groups.Received().RemoveFromGroupAsync("c1", room.Code, Arg.Any<CancellationToken>());
        await groups.Received().AddToGroupAsync("c1", LobbyGroup, Arg.Any<CancellationToken>());
        var open = LastMessage<IReadOnlyList<OpenRoomView>>(clients.Caller, ClientEvents.OpenRoomsUpdated);
        Assert.NotNull(open);
    }

    [Fact]
    public async Task LeaveRoom_DuringALiveGame_MovesTheCallerToTheLobbyAndShowsTheSeatLeftToTheOthers()
    {
        var registry = NewRegistry();
        Room room = ThreePlayerStartedRoom(registry);
        var hub = BuildHub(registry, "c0", out var clients, out var groups);

        await hub.LeaveRoom();

        Assert.Null(room.FindMember("c0"));
        await groups.Received().RemoveFromGroupAsync("c0", room.Code, Arg.Any<CancellationToken>());
        await groups.Received().AddToGroupAsync("c0", LobbyGroup, Arg.Any<CancellationToken>());
        GameStateView state = LastMessage<GameStateView>(clients.Group(room.Code), ClientEvents.GameStateUpdated);
        Assert.Equal(SeatPresence.Abandoned, state.Seats[0].Presence);
    }

    [Fact]
    public async Task LeaveRoom_WhenOnlyOnePlayerRemains_BroadcastsTheCompletedGame()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        var hub = BuildHub(registry, "c0", out var clients, out _);

        await hub.LeaveRoom();

        Assert.Null(room.FindMember("c0"));
        Assert.Equal(RoomState.Completed, room.State);
        GameStateView state = LastMessage<GameStateView>(clients.Group(room.Code), ClientEvents.GameStateUpdated);
        Assert.Equal(GamePhase.GameComplete, state.Phase);
        RoomView lobby = LastMessage<RoomView>(clients.Group(room.Code), ClientEvents.LobbyUpdated);
        Assert.Equal(RoomState.Completed, lobby.State);
    }

    private static bool HasProperty(IReadOnlyDictionary<string, object>? properties, string key, object expected) =>
        properties is not null && properties.TryGetValue(key, out object? actual) && Equals(actual, expected);

    [Fact]
    public async Task CreateRoom_TracksRoomCreatedWithTheClampedStakesAndGuestFlag()
    {
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(NewRegistry(), "c1", TestServices.NoAccounts(), out _, out _, analytics);

        await hub.CreateRoom(anteAmount: 999, maxRaise: 10);

        analytics.Received(1).Track("c1", AnalyticsEvents.RoomCreated, Arg.Is<IReadOnlyDictionary<string, object>>(properties =>
            HasProperty(properties, AnalyticsProperties.AnteAmount, 5)
            && HasProperty(properties, AnalyticsProperties.MaxRaise, 10)
            && HasProperty(properties, AnalyticsProperties.IsGuest, true)));
    }

    [Fact]
    public async Task JoinRoom_TracksRoomJoined()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c1", TestServices.NoAccounts(), out _, out _, analytics);

        await hub.JoinRoom(room.Code);

        analytics.Received(1).Track("c1", AnalyticsEvents.RoomJoined, Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task StartGame_TracksGameStartedForEachHumanButNotBots()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddBot();
        room.SetReady("c0", true);
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c0", TestServices.NoAccounts(), out _, out _, analytics);

        await hub.StartGame();

        analytics.Received(1).Track(Arg.Any<string>(), AnalyticsEvents.GameStarted, Arg.Any<IReadOnlyDictionary<string, object>>());
        analytics.Received(1).Track("c0", AnalyticsEvents.GameStarted, Arg.Is<IReadOnlyDictionary<string, object>>(properties =>
            HasProperty(properties, AnalyticsProperties.PlayerCount, 2)
            && HasProperty(properties, AnalyticsProperties.BotCount, 1)
            && properties.ContainsKey(AnalyticsProperties.BotAggression)));
    }

    [Fact]
    public async Task JoinRoom_WhenTheRoomCannotBeJoined_TracksNothing()
    {
        var registry = NewRegistry();
        Room room = StartedRoom(registry);
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "late", TestServices.NoAccounts(), out _, out _, analytics);

        await Assert.ThrowsAsync<HubException>(() => hub.JoinRoom(room.Code));

        analytics.DidNotReceiveWithAnyArgs().Track(default!, default!, default);
    }

    [Fact]
    public async Task Ante_WhenNoAnteIsOwed_TracksNothing()
    {
        var registry = NewRegistry();
        StartedRoom(registry);
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c0", TestServices.NoAccounts(), out _, out _, analytics);

        await Assert.ThrowsAsync<HubException>(() => hub.Ante());

        analytics.DidNotReceiveWithAnyArgs().Track(default!, default!, default);
    }

    [Fact]
    public async Task LeaveRoom_WhenNotInARoom_TracksNothing()
    {
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(NewRegistry(), "nobody", TestServices.NoAccounts(), out _, out _, analytics);

        await Assert.ThrowsAsync<HubException>(() => hub.LeaveRoom());

        analytics.DidNotReceiveWithAnyArgs().Track(default!, default!, default);
    }

    [Fact]
    public async Task StartGame_WhenItCannotStart_TracksNothing()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c0", TestServices.NoAccounts(), out _, out _, analytics);

        await Assert.ThrowsAsync<HubException>(() => hub.StartGame());

        analytics.DidNotReceive().Track(Arg.Any<string>(), AnalyticsEvents.GameStarted, Arg.Any<IReadOnlyDictionary<string, object>>());
    }

    [Fact]
    public async Task LeaveRoom_FromALobby_TracksTheLobbyStage()
    {
        var registry = NewRegistry();
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c1", TestServices.NoAccounts(), out _, out _, analytics);

        await hub.LeaveRoom();

        analytics.Received(1).Track("c1", AnalyticsEvents.PlayerLeftRoom, Arg.Is<IReadOnlyDictionary<string, object>>(properties =>
            HasProperty(properties, AnalyticsProperties.RoomState, nameof(RoomState.Lobby)) && !properties.ContainsKey(AnalyticsProperties.GamePhase)));
    }

    [Fact]
    public async Task LeaveRoom_DuringALiveGame_TracksTheStageTheGameWasIn()
    {
        var registry = NewRegistry();
        Room room = ThreePlayerStartedRoom(registry);
        var analytics = Substitute.For<IGameAnalytics>();
        var hub = BuildHub(registry, "c0", TestServices.NoAccounts(), out _, out _, analytics);
        string phaseBeforeLeaving = room.Game!.GamePhase.ToString();

        await hub.LeaveRoom();

        analytics.Received(1).Track("c0", AnalyticsEvents.PlayerLeftRoom, Arg.Is<IReadOnlyDictionary<string, object>>(properties =>
            HasProperty(properties, AnalyticsProperties.RoomState, nameof(RoomState.InProgress))
            && HasProperty(properties, AnalyticsProperties.GamePhase, phaseBeforeLeaving)));
    }

    [Fact]
    public async Task SelectPokerCards_WithFiveCardsFromTheHand_IsAccepted()
    {
        var registry = NewRegistry();
        Room room = StartedPokerRoom(registry);
        Seat seat = room.Game!.CurrentDeal!.Seats[0];
        var five = seat.Hand.Cards.Take(5).Select(card => new CardDto(card.Suit, card.Rank)).ToList();
        var hub = BuildHub(registry, "c0", out _, out _);

        await hub.SelectPokerCards(five);

        Assert.NotNull(room.Game.CurrentPokerRound!.SelectedCards(0));
    }

    [Fact]
    public async Task SelectPokerCards_WithAnIllegalSelection_Throws()
    {
        var registry = NewRegistry();
        StartedPokerRoom(registry);
        var hub = BuildHub(registry, "c0", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.SelectPokerCards([new CardDto(Suit.Clubs, Rank.Two)]));
    }

    [Fact]
    public async Task PokerAction_DuringCardSelection_Throws()
    {
        var registry = NewRegistry();
        StartedPokerRoom(registry);
        var hub = BuildHub(registry, "c0", out _, out _);

        await Assert.ThrowsAsync<HubException>(() => hub.PokerAction(PokerActionType.Check, 0));
    }

    private static Room StartedPokerRoom(IRoomRegistry registry)
    {
        var room = registry.Create();
        room.AddMember("c0", "Alice");
        room.AddMember("c1", "Bob");
        room.SetReady("c0", true);
        room.SetReady("c1", true);
        Assert.True(room.StartGame());
        PokerTestDriver.DriveThroughDealTransition(room);
        return room;
    }

    private static Room ThreePlayerStartedRoom(IRoomRegistry registry)
    {
        var room = registry.Create();
        foreach ((string id, string name) in new[] { ("c0", "Alice"), ("c1", "Bob"), ("c2", "Cara") })
        {
            room.AddMember(id, name);
            room.SetReady(id, true);
        }
        Assert.True(room.StartGame());
        PokerTestDriver.DriveToMichigan(room);
        return room;
    }
}
