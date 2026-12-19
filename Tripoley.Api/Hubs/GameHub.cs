namespace Tripoley.Api.Hubs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Analytics;
using Tripoley.Api.Auth;
using Tripoley.Api.Rooms;
using Tripoley.Api.Contracts;
using Tripoley.Data;
using Tripoley.Engine;

[Authorize]
public sealed class GameHub(
    IRoomRegistry roomRegistry,
    IAccountRepository accounts,
    WalletSettlementService settlement,
    IGameAnalytics analytics,
    ILogger<GameHub> logger) : Hub
{
    private const string LobbyGroup = "__lobby__";
    private const int MinAnteAmount = 1;
    private const int MaxAnteAmount = 5;
    private const int MinRaiseLimit = 1;
    private const int MaxRaiseLimit = 25;

    private string UserId => Context.UserIdentifier ?? throw new HubException("Not authenticated.");

    private Guid? AccountId =>
        Context.User?.FindFirst(SessionClaims.AccountType)?.Value == SessionClaims.Account
        && Guid.TryParse(UserId, out var id)
            ? id
            : null;

    public override async Task OnConnectedAsync()
    {
        var room = roomRegistry.FindByUserId(UserId);
        if (room is not null)
        {
            room.MarkConnected(UserId);
            await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
            logger.LogInformation("User {UserId} reconnected to room {RoomCode}.", UserId, room.Code);

            if (room.Game is not null)
            {
                await Clients.Caller.SendAsync(ClientEvents.LobbyUpdated, RoomView.FromRoom(room));
                await BroadcastGameState(room);
            }
            else
            {
                await BroadcastLobby(room);
            }
        }
        else
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, LobbyGroup);
            await Clients.Caller.SendAsync(ClientEvents.OpenRoomsUpdated, BuildOpenRooms());
        }

        await base.OnConnectedAsync();
    }

    public async Task<RoomView> CreateRoom(int anteAmount = Game.DefaultAnteAmount, int maxRaise = Game.DefaultBetLimit)
    {
        RequireNotAlreadyInARoom();

        int clampedAnte = Math.Clamp(anteAmount, MinAnteAmount, MaxAnteAmount);
        int clampedRaise = Math.Clamp(maxRaise, MinRaiseLimit, MaxRaiseLimit);

        var room = roomRegistry.Create(clampedAnte, clampedRaise);
        room.AddMember(UserId, DisplayName, AccountId);
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, LobbyGroup);
        logger.LogInformation("User {UserId} created room {RoomCode}.", UserId, room.Code);
        TrackCaller(AnalyticsEvents.RoomCreated, new Dictionary<string, object>
        {
            [AnalyticsProperties.AnteAmount] = clampedAnte,
            [AnalyticsProperties.MaxRaise] = clampedRaise,
        });
        await BroadcastOpenRooms();
        return RoomView.FromRoom(room);
    }

    public async Task<RoomView> JoinRoom(string roomCode)
    {
        var code = RequireCode(roomCode);
        RequireNotAlreadyInARoom();

        var room = roomRegistry.Find(code)
            ?? throw new HubException("No room with that code.");

        if (room.AddMember(UserId, DisplayName, AccountId) is null)
            throw new HubException("Could not join: the room is full or the game has already started.");

        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, LobbyGroup);
        logger.LogInformation("User {UserId} joined room {RoomCode}.", UserId, room.Code);
        TrackCaller(AnalyticsEvents.RoomJoined);
        await BroadcastLobby(room);
        await BroadcastOpenRooms();
        return RoomView.FromRoom(room);
    }

    public async Task SetReady(bool isReady)
    {
        var room = GetRoomOrThrow();
        room.SetReady(UserId, isReady);
        await BroadcastLobby(room);
    }

    public async Task StartGame()
    {
        var room = GetRoomOrThrow();
        if (!room.TryBeginStart())
            throw new HubException("Can't start: need at least two players, all marked ready.");

        await BuyInAndStart(room);
        TrackGameStarted(room);

        await BroadcastLobby(room);
        await BroadcastGameState(room);
        await BroadcastOpenRooms();
    }

    private async Task BuyInAndStart(Room room)
    {
        try
        {
            var buyIns = room.WalletAccountIds();
            if (buyIns.Count == 0)
            {
                if (!room.StartGame())
                    throw new HubException("Can't start: need at least two players, all marked ready.");
                return;
            }

            var result = await accounts.TryWithdrawAllAsync(buyIns, room.AntePerDeal);
            switch (result.Status)
            {
                case BuyInResult.UnknownAccount:
                    throw new HubException("Please sign in again.");
                case BuyInResult.InsufficientFunds:
                    throw new HubException($"You need at least {room.AntePerDeal} chips to join this table.");
            }

            room.ApplyBuyIns(result.Amounts);

            if (!room.StartGame())
            {
                await RefundAsync(result.Amounts);
                throw new HubException("Can't start: need at least two players, all marked ready.");
            }

            var seated = room.WalletAccountIds().ToHashSet();
            await RefundAsync(result.Amounts.Where(entry => !seated.Contains(entry.Key)));
        }
        catch
        {
            room.AbortStart();
            throw;
        }
    }

    private async Task RefundAsync(IEnumerable<KeyValuePair<Guid, int>> amounts)
    {
        foreach (var (accountId, amount) in amounts)
            await accounts.CreditAsync(accountId, amount);
    }

    public async Task AddBot()
    {
        var room = GetRoomOrThrow();
        if (room.AddBot() is null)
            throw new HubException("Can't add a bot: the room is full or the game has started.");

        await BroadcastLobby(room);
        await BroadcastOpenRooms();
    }

    public async Task RemoveBot(string botPlayerId)
    {
        var room = GetRoomOrThrow();
        if (!Guid.TryParse(botPlayerId, out var playerId) || !room.RemoveBot(playerId))
            throw new HubException("No such bot to remove.");

        await BroadcastLobby(room);
        await BroadcastOpenRooms();
    }

    public async Task SetBotStrength(double aggression)
    {
        var room = GetRoomOrThrow();
        room.SetBotAggression(aggression);
        await BroadcastLobby(room);
    }

    // This play functionality will need to be re-thought/expanded when new game phases are added
    public async Task PlayCard(CardDto card)
    {
        var room = GetRoomOrThrow();
        if (!room.TryPlayCard(UserId, new Card(card.Suit, card.Rank)))
            throw new HubException("That move isn't legal right now.");

        await BroadcastGameState(room);

        if (room.AdvanceToNextDeal())
        {
            await settlement.SettleAsync(room);
            await BroadcastGameProgress(room);
        }
    }

    public async Task SelectPokerCards(IReadOnlyList<CardDto> cards)
    {
        var room = GetRoomOrThrow();
        var selection = cards.Select(card => new Card(card.Suit, card.Rank)).ToList();
        if (!room.TrySelectPokerCards(UserId, selection))
            throw new HubException("That selection isn't legal right now.");

        await BroadcastGameState(room);
    }

    public async Task PokerAction(PokerActionType type, int amount)
    {
        var room = GetRoomOrThrow();
        if (!room.TryPokerAction(UserId, type, amount))
            throw new HubException("That move isn't legal right now.");

        await BroadcastGameState(room);
    }

    public async Task ConfirmPokerResult()
    {
        var room = GetRoomOrThrow();
        room.ConfirmPokerResult(UserId);

        await BroadcastGameState(room);
    }

    public async Task Ante()
    {
        var room = GetRoomOrThrow();
        if (!room.TryAnte(UserId))
            throw new HubException("You don't owe an ante right now.");

        TrackCaller(AnalyticsEvents.AnteClicked);
        await BroadcastGameState(room);
    }

    public async Task LeaveRoom()
    {
        var stage = roomRegistry.FindByUserId(UserId) is { } current ? DescribeStage(current) : null;
        var room = roomRegistry.Leave(UserId)
            ?? throw new HubException("You are not in a room.");
        logger.LogInformation("User {UserId} left room {RoomCode}.", UserId, room.Code);
        TrackCaller(AnalyticsEvents.PlayerLeftRoom, stage);

        await settlement.CreditLeaverRefundAsync(room);
        await settlement.SettleAsync(room);

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, room.Code);
        await Groups.AddToGroupAsync(Context.ConnectionId, LobbyGroup);
        await Clients.Caller.SendAsync(ClientEvents.OpenRoomsUpdated, BuildOpenRooms());

        if (room.Members().Count > 0)
        {
            if (room.Game is not null)
                await BroadcastGameProgress(room);
            else
                await BroadcastLobby(room);
        }

        await BroadcastOpenRooms();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var room = roomRegistry.FindByUserId(UserId);
        if (room is not null)
        {
            room.MarkDisconnected(UserId);
            room.GhostConfirmPoker(UserId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room.Code);
            logger.LogInformation("User {UserId} disconnected from room {RoomCode}; seat kept for reconnect.", UserId, room.Code);

            if (room.Game is not null)
                await BroadcastGameState(room);
            else
                await BroadcastLobby(room);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private string DisplayName =>
        Context.User?.FindFirst(SessionClaims.DisplayName)?.Value is { Length: > 0 } name ? name : "Player";

    private void TrackCaller(string eventName, Dictionary<string, object>? properties = null)
    {
        properties ??= [];
        properties[AnalyticsProperties.IsGuest] = AccountId is null;
        analytics.Track(UserId, eventName, properties);
    }

    private void TrackGameStarted(Room room)
    {
        var members = room.Members();
        int botCount = members.Count(member => member.IsBot);

        foreach (var member in members.Where(member => !member.IsBot))
        {
            var properties = new Dictionary<string, object>
            {
                [AnalyticsProperties.IsGuest] = member.AccountId is null,
                [AnalyticsProperties.PlayerCount] = members.Count,
                [AnalyticsProperties.BotCount] = botCount,
                [AnalyticsProperties.AnteAmount] = room.AnteAmount,
                [AnalyticsProperties.MaxRaise] = room.MaxRaise,
            };
            if (botCount > 0)
                properties[AnalyticsProperties.BotAggression] = room.BotAggression;

            analytics.Track(member.UserId, AnalyticsEvents.GameStarted, properties);
        }
    }

    private static Dictionary<string, object> DescribeStage(Room room)
    {
        var properties = new Dictionary<string, object> { [AnalyticsProperties.RoomState] = room.State.ToString() };
        if (room.Game is { } game)
            properties[AnalyticsProperties.GamePhase] = game.GamePhase.ToString();
        return properties;
    }

    private static string RequireCode(string roomCode)
    {
        var code = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (code.Length == 0) throw new HubException("Please enter a room code.");
        return code;
    }

    private void RequireNotAlreadyInARoom()
    {
        // UserId is the account id, so two tabs of one account share a seat and
        // can race this check against the join below. Accepted at the expected
        // near-zero concurrency rather than taking a lock across the registry.
        if (roomRegistry.FindByUserId(UserId) is not null)
            throw new HubException("You are already in a room.");
    }

    private Room GetRoomOrThrow() =>
        roomRegistry.FindByUserId(UserId)
            ?? throw new HubException("You are not in a room.");

    private Task BroadcastLobby(Room room) =>
        Clients.Group(room.Code).SendAsync(ClientEvents.LobbyUpdated, RoomView.FromRoom(room));

    private Task BroadcastOpenRooms() =>
        Clients.Group(LobbyGroup).SendAsync(ClientEvents.OpenRoomsUpdated, BuildOpenRooms());

    private IReadOnlyList<OpenRoomView> BuildOpenRooms() =>
        roomRegistry.OpenRooms()
            .Select(room => new OpenRoomView(room.Code, room.Members().Count, Game.MaxPlayerCount,
                room.AntePerDeal, room.MaxRaise))
            .ToList();

    private Task BroadcastGameProgress(Room room) => GameBroadcaster.BroadcastProgressAsync(Clients, room);

    private Task BroadcastGameState(Room room) => GameBroadcaster.BroadcastGameStateAsync(Clients, room);
}
