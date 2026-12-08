using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Contracts;

public sealed record RoomView(string Code, RoomState State, IReadOnlyList<RoomMemberView> Members, int MaxPlayers, double BotAggression)
{
    public static RoomView FromRoom(Room room)
    {
        var members = room.Members().Select(member => new RoomMemberView(member.Player.Id, member.Player.Name, member.IsReady, member.IsConnected, member.IsBot)).ToList();
        return new RoomView(room.Code, room.State, members, Game.MaxPlayerCount, room.BotAggression);
    }
};
public sealed record RoomMemberView(Guid PlayerId, string Name, bool IsReady, bool IsConnected, bool IsBot);