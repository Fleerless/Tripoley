using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Hubs;
using Tripoley.Api.Rooms;
using Tripoley.Data;

namespace Tripoley.Api.Billing;

public sealed record PaidPurchase(
    Guid AccountId,
    ChipPack Pack,
    string Provider,
    string TransactionId,
    int AmountCents,
    string Currency);

public sealed class ChipPurchaseFulfiller(
    IChipPurchaseRepository purchases,
    IRoomRegistry registry,
    IHubContext<GameHub> hub)
{
    public async Task FulfillAsync(PaidPurchase paid, CancellationToken cancellationToken)
    {
        if (await purchases.ExistsAsync(paid.Provider, paid.TransactionId, cancellationToken)) return;

        Room? room = registry.FindByUserId(paid.AccountId.ToString());
        string purchaseId = $"{paid.Provider}:{paid.TransactionId}";
        bool seated = room?.TryTopUp(paid.AccountId, purchaseId, paid.Pack.Chips) ?? false;

        bool recorded = await purchases.TryRecordAsync(new ChipPurchase
        {
            AccountId = paid.AccountId,
            Provider = paid.Provider,
            ProviderTransactionId = paid.TransactionId,
            Sku = paid.Pack.Sku,
            Chips = paid.Pack.Chips,
            AmountCents = paid.AmountCents,
            Currency = paid.Currency,
        }, creditWallet: !seated, cancellationToken);

        if (recorded && seated) await GameBroadcaster.BroadcastGameStateAsync(hub.Clients, room!);
    }
}
