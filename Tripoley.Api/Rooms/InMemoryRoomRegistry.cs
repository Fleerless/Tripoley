namespace Tripoley.Api.Rooms;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using Tripoley.Api.Stats;
using Tripoley.Engine;


public sealed class InMemoryRoomRegistry(TimeProvider? timeProvider = null,
    TimeSpan? dealAnimationDuration = null, TimeSpan? revealDuration = null,
    Random? random = null, OutcomeChannel? outcomes = null) : IRoomRegistry
{
    private readonly ConcurrentDictionary<string, Room> _rooms = new();
    private readonly ConcurrentDictionary<string, Room> _roomByUser = new();
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;

    public Room Create(int anteAmount = Game.DefaultAnteAmount, int betLimit = Game.DefaultBetLimit)
    {
        while (true)
        {
            string code = GenerateCode();
            var room = new Room(code, random: random, timeProvider: _time,
                dealAnimationDuration: dealAnimationDuration, revealDuration: revealDuration,
                anteAmount: anteAmount, betLimit: betLimit);
            room.MemberAdded += userId => _roomByUser[userId] = room;
            if (outcomes is not null) room.OutcomesProduced += outcomes.Publish;
            if (_rooms.TryAdd(code, room)) return room;
        }
    }
    public Room? Find(string code)
    {
        if (_rooms.TryGetValue(code, out var room))
            return room;

        return null;
    }
    public Room? FindByUserId(string userId)
    {
        return _roomByUser.TryGetValue(userId, out var room) ? room : null;
    }
    public Room? Leave(string userId)
    {
        if (!_roomByUser.TryGetValue(userId, out var room)) return null;

        room.Leave(userId);

        _roomByUser.TryRemove(new KeyValuePair<string, Room>(userId, room));
        if (!room.HasHumans())
            Remove(room.Code);
        return room;
    }
    public Room? CashOutAtGate(string userId)
    {
        if (!_roomByUser.TryGetValue(userId, out var room)) return null;

        room.CashOutAtGate(userId);

        _roomByUser.TryRemove(new KeyValuePair<string, Room>(userId, room));
        if (!room.HasHumans())
            Remove(room.Code);
        return room;
    }
    public IReadOnlyList<Room> OpenRooms()
    {
        return _rooms.Values.Where(room => room.State == RoomState.Lobby).ToList();
    }
    public IReadOnlyList<Room> InProgressRooms()
    {
        return _rooms.Values.Where(room => room.State == RoomState.InProgress).ToList();
    }
    public void Remove(string code)
    {
        if (_rooms.TryRemove(code, out var room))
            ForgetUsers(room);
    }
    public IReadOnlyList<Room> FindIdle(DateTimeOffset cutoff)
    {
        return _rooms.Values.Where(room => room.IsAbandonedSince(cutoff)).ToList();
    }
    private void ForgetUsers(Room room)
    {
        foreach (var member in room.Members())
            _roomByUser.TryRemove(new KeyValuePair<string, Room>(member.UserId, room));
    }
    private static string GenerateCode()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var code = new char[6];

    for (int index = 0; index < code.Length; index++)
        code[index] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];

    return new string(code);
}
}
