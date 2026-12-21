namespace Tripoley.Data;

public interface IChipPurchaseRepository
{
    Task<bool> ExistsAsync(string provider, string providerTransactionId, CancellationToken cancellationToken = default);

    Task<bool> TryRecordAsync(ChipPurchase purchase, bool creditWallet, CancellationToken cancellationToken = default);
}
