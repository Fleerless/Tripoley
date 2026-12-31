using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class EfChipPurchaseRepository(TripoleyDbContext db, TimeProvider time) : IChipPurchaseRepository
{
    public Task<bool> ExistsAsync(string provider, string providerTransactionId,
        CancellationToken cancellationToken = default) =>
        db.ChipPurchases.AnyAsync(
            p => p.Provider == provider && p.ProviderTransactionId == providerTransactionId, cancellationToken);

    public async Task<bool> TryRecordAsync(ChipPurchase purchase, bool creditWallet,
        CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);

            int inserted = await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO "ChipPurchases"
                    ("Id", "AccountId", "Provider", "ProviderTransactionId", "Sku", "Chips", "AmountCents", "Currency", "CreatedAt")
                VALUES
                    ({purchase.Id}, {purchase.AccountId}, {purchase.Provider}, {purchase.ProviderTransactionId},
                     {purchase.Sku}, {purchase.Chips}, {purchase.AmountCents}, {purchase.Currency}, {now})
                ON CONFLICT ("Provider", "ProviderTransactionId") DO NOTHING
                """, token);

            if (inserted == 0)
            {
                await transaction.RollbackAsync(token);
                return false;
            }

            if (creditWallet)
            {
                await db.Accounts
                    .Where(a => a.Id == purchase.AccountId)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.ChipBalance, a => a.ChipBalance + purchase.Chips)
                        .SetProperty(a => a.UpdatedAt, _ => now), token);
            }

            await transaction.CommitAsync(token);
            return true;
        }, cancellationToken);
    }
}
