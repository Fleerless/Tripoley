namespace Tripoley.Api.Rooms;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Tripoley.Api.Hubs;

public sealed class AnteSweeper(
    IRoomRegistry registry,
    IHubContext<GameHub> hub,
    WalletSettlementService settlement,
    TimeProvider time,
    ILogger<AnteSweeper> logger) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await Task.WhenAll(registry.InProgressRooms().Select(SweepRoomAsync));
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task SweepRoomAsync(Room room)
    {
        IReadOnlyList<string> overdue = room.OverdueAnteUserIds();
        if (overdue.Count == 0) return;

        foreach (string userId in overdue)
        {
            registry.CashOutAtGate(userId);
            logger.LogInformation("Removed user {UserId} from room {RoomCode} for not anteing in time; chips refunded to their wallet.", userId, room.Code);
        }

        await settlement.CreditLeaverRefundAsync(room);
        await settlement.SettleAsync(room);
        await GameBroadcaster.BroadcastProgressAsync(hub.Clients, room);
    }
}
