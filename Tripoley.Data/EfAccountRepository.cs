using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class EfAccountRepository(TripoleyDbContext db, TimeProvider time) : IAccountRepository
{
    public Task<Account?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default) =>
        db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.GoogleSubject == googleSubject, cancellationToken);

    public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<Account> CreateAsync(string googleSubject, string username, string? email,
        CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var account = new Account
        {
            GoogleSubject = googleSubject,
            Username = username,
            Email = email,
            ChipBalance = Account.StartingChips,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Accounts.Add(account);
        await db.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task<BuyInResult> TryBuyInAsync(IReadOnlyList<Guid> accountIds, int amount,
        CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        // ExecuteUpdateAsync is itself a retriable operation, so the whole buy-in
        // must run through the execution strategy; EnableRetryOnFailure forbids a
        // bare BeginTransactionAsync.
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            foreach (var id in accountIds)
            {
                int rows = await db.Accounts
                    .Where(a => a.Id == id && a.ChipBalance >= amount)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.ChipBalance, a => a.ChipBalance - amount)
                        .SetProperty(a => a.UpdatedAt, _ => now), token);
                if (rows != 1)
                {
                    await transaction.RollbackAsync(token);
                    bool exists = await db.Accounts.AnyAsync(a => a.Id == id, token);
                    return exists ? BuyInResult.InsufficientFunds : BuyInResult.UnknownAccount;
                }
            }
            await transaction.CommitAsync(token);
            return BuyInResult.Success;
        }, cancellationToken);
    }

    public async Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        await db.Accounts
            .Where(a => a.Id == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(a => a.ChipBalance, a => a.ChipBalance + amount)
                .SetProperty(a => a.UpdatedAt, _ => now), cancellationToken);
    }
}
