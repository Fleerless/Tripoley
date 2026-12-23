namespace Tripoley.Api.Rooms;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Tripoley.Api.Hubs;

public sealed class DealTransitionSweeper(
    IRoomRegistry registry,
    IHubContext<GameHub> hub,
    WalletSettlementService settlement,
    TimeProvider time) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (Room room in registry.InProgressRooms())
                {
                    bool advanced = false;
                    while (room.AdvanceTransitionIfDue()) advanced = true;
                    if (!advanced) continue;

                    if (room.State == RoomState.Completed)
                    {
                        await settlement.SettleAsync(room);
                        await GameBroadcaster.BroadcastProgressAsync(hub.Clients, room);
                    }
                    else
                    {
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
