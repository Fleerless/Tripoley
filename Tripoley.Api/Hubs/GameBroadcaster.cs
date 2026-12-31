namespace Tripoley.Api.Hubs;

using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Contracts;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;

public static class GameBroadcaster
{
    public static async Task BroadcastProgressAsync(IHubClients<IClientProxy> clients, Room room)
    {
        await BroadcastGameStateAsync(clients, room);
        if (room.State == RoomState.Completed)
            await clients.Group(room.Code).SendAsync(ClientEvents.LobbyUpdated, RoomView.FromRoom(room));
    }

    public static async Task BroadcastGameStateAsync(IHubClients<IClientProxy> clients, Room room)
    {
        int? anteSecondsRemaining = room.AnteSecondsRemaining();
        var ((state, hands), sequence) = room.ReadGameSequenced((game, members) =>
        {
            var connected = members.ToDictionary(member => member.Player.Id, member => member.IsConnected);
            var botIds = members.Where(member => member.IsBot).Select(member => member.Player.Id).ToHashSet();
            var stateView = GameStateProjector.ToGameStateView(game, connected, botIds, anteSecondsRemaining);
            var handViews = members
                .Select(member => (member.UserId, View: GameStateProjector.ToSelfView(game, member.Player.Id)))
                .ToList();
            return (stateView, handViews);
        });

        await clients.Group(room.Code).SendAsync(ClientEvents.GameStateUpdated, state with { Sequence = sequence });

        foreach (var (userId, view) in hands)
            await clients.User(userId).SendAsync(ClientEvents.HandUpdated, view);
    }
}
