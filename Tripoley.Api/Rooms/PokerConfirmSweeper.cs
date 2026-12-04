namespace Tripoley.Api.Rooms;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Tripoley.Api.Hubs;

public sealed class PokerConfirmSweeper(
    IRoomRegistry registry,
    IHubContext<GameHub> hub,
    TimeProvider time,
    ILogger<PokerConfirmSweeper> logger) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (Room room in registry.InProgressRooms())
                {
                    if (room.ForcePokerConfirmIfExpired())
                    {
                        logger.LogInformation("Forced the poker confirmation gate in room {RoomCode} past its deadline.", room.Code);
                        await GameBroadcaster.BroadcastGameStateAsync(hub.Clients, room);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
