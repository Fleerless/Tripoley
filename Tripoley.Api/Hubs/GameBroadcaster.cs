namespace Tripoley.Api.Hubs;

using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;

public static class GameBroadcaster
{
    public static async Task BroadcastGameStateAsync(IHubClients<IClientProxy> clients, Room room)
    {
        var (state, hands) = room.ReadGame((game, members) =>
        {
            var connected = members.ToDictionary(member => member.Player.Id, member => member.IsConnected);
            var stateView = GameStateProjector.ToGameStateView(game, connected);
            var handViews = members
                .Select(member => (member.UserId, View: GameStateProjector.ToSelfView(game, member.Player.Id)))
                .ToList();
            return (stateView, handViews);
        });

        await clients.Group(room.Code).SendAsync(ClientEvents.GameStateUpdated, state);

        foreach (var (userId, view) in hands)
            await clients.User(userId).SendAsync(ClientEvents.HandUpdated, view);
    }
}
