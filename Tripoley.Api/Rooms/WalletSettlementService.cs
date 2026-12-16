namespace Tripoley.Api.Rooms;

using Microsoft.Extensions.DependencyInjection;
using Tripoley.Data;

public sealed class WalletSettlementService(
    IServiceScopeFactory scopeFactory,
    ILogger<WalletSettlementService> logger)
{
    public Task SettleAsync(Room room, bool force = false) =>
        CreditAll(room, room.SettleWallets(force));

    public Task CreditLeaverRefundAsync(Room room)
    {
        var refund = room.TakePendingLeaverRefund();
        return CreditAll(room, refund is { } single ? [single] : []);
    }

    private async Task CreditAll(Room room, IReadOnlyList<WalletSettlement> settlements)
    {
        if (settlements.Count == 0) return;

        using var scope = scopeFactory.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();

        foreach (var settlement in settlements)
        {
            if (settlement.Chips <= 0) continue;
            try
            {
                await accounts.CreditAsync(settlement.AccountId, settlement.Chips);
            }
            catch (Exception exception)
            {
                logger.LogError(exception,
                    "Failed to credit {Chips} chips to account {AccountId} settling room {RoomCode}.",
                    settlement.Chips, settlement.AccountId, room.Code);
            }
        }
    }
}
