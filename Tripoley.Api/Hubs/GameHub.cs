namespace Tripoley.Api.Hubs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Rooms;
using Tripoley.Api.Contracts;
using Tripoley.Engine;

[Authorize]
public sealed class GameHub(IRoomRegistry roomRegistry, ILogger<GameHub> logger) : Hub
{
    private const string LobbyGroup = "__lobby__";

    private string UserId => Context.UserIdentifier ?? throw new HubException("Not authenticated.");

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

    public async Task<RoomView> CreateRoom(string playerName)
    {
        var name = RequireName(playerName);
        RequireNotAlreadyInARoom();

        var room = roomRegistry.Create();
        room.AddMember(UserId, name);
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, LobbyGroup);
        logger.LogInformation("User {UserId} created room {RoomCode}.", UserId, room.Code);
        await BroadcastOpenRooms();
        return RoomView.FromRoom(room);
    }

    public async Task<RoomView> JoinRoom(string roomCode, string playerName)
    {
        var name = RequireName(playerName);
        var code = RequireCode(roomCode);
        RequireNotAlreadyInARoom();

        var room = roomRegistry.Find(code)
            ?? throw new HubException("No room with that code.");

        if (room.AddMember(UserId, name) is null)
            throw new HubException("Could not join: the room is full or the game has already started.");

        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, LobbyGroup);
        logger.LogInformation("User {UserId} joined room {RoomCode}.", UserId, room.Code);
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
        if (!room.StartGame())
            throw new HubException("Can't start: need at least two players, all marked ready.");

        await BroadcastLobby(room);
        await BroadcastGameState(room);
        await BroadcastOpenRooms();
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
            await BroadcastGameProgress(room);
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

    public async Task LeaveRoom()
    {
        var room = roomRegistry.Leave(UserId)
            ?? throw new HubException("You are not in a room.");
        logger.LogInformation("User {UserId} left room {RoomCode}.", UserId, room.Code);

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

    private static string RequireName(string playerName)
    {
        var name = (playerName ?? string.Empty).Trim();
        if (name.Length == 0) throw new HubException("Please enter a name.");
        return name;
    }

    private static string RequireCode(string roomCode)
    {
        var code = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (code.Length == 0) throw new HubException("Please enter a room code.");
        return code;
    }

    private void RequireNotAlreadyInARoom()
    {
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
            .Select(room => new OpenRoomView(room.Code, room.Members().Count, Game.MaxPlayerCount))
            .ToList();

    private Task BroadcastGameProgress(Room room) => GameBroadcaster.BroadcastProgressAsync(Clients, room);

    private Task BroadcastGameState(Room room) => GameBroadcaster.BroadcastGameStateAsync(Clients, room);
}
