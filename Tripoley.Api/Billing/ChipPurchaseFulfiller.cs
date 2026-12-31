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
    IAccountRepository accounts,
    IRoomRegistry registry,
    IHubContext<GameHub> hub,
    ILogger<ChipPurchaseFulfiller> logger)
{
    public async Task FulfillAsync(PaidPurchase paid, CancellationToken cancellationToken)
    {
        if (await purchases.ExistsAsync(paid.Provider, paid.TransactionId, cancellationToken))
        {
            logger.LogInformation(
                "Purchase {Provider}:{TransactionId} already fulfilled; skipping duplicate delivery.",
                paid.Provider, paid.TransactionId);
            return;
        }

        Room? room = registry.FindByUserId(paid.AccountId.ToString());
        bool willSeat = room?.CanTopUp(paid.AccountId) ?? false;

        bool recorded = await purchases.TryRecordAsync(new ChipPurchase
        {
            AccountId = paid.AccountId,
            Provider = paid.Provider,
            ProviderTransactionId = paid.TransactionId,
            Sku = paid.Pack.Sku,
            Chips = paid.Pack.Chips,
            AmountCents = paid.AmountCents,
            Currency = paid.Currency,
        }, creditWallet: !willSeat, cancellationToken);

        if (!recorded)
        {
            logger.LogWarning(
                "Purchase {Provider}:{TransactionId} for account {AccountId} lost a concurrent insert race; no chips credited by this delivery.",
                paid.Provider, paid.TransactionId, paid.AccountId);
            return;
        }

        string purchaseId = $"{paid.Provider}:{paid.TransactionId}";
        bool seated = willSeat && room!.TryTopUp(paid.AccountId, purchaseId, paid.Pack.Chips);

        if (willSeat && !seated)
            await accounts.CreditAsync(paid.AccountId, paid.Pack.Chips, cancellationToken);

        logger.LogInformation(
            "Fulfilled purchase {Provider}:{TransactionId} for account {AccountId}: {Chips} chips ({Sku}) credited to {Destination}.",
            paid.Provider, paid.TransactionId, paid.AccountId, paid.Pack.Chips, paid.Pack.Sku, seated ? "seat" : "wallet");

        if (seated) await GameBroadcaster.BroadcastGameStateAsync(hub.Clients, room!);
    }
}
