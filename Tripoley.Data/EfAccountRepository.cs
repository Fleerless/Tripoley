using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class EfAccountRepository(TripoleyDbContext db, TimeProvider time) : IAccountRepository
{
    public Task<Account?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default) =>
        db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.ExternalSubject == externalSubject, cancellationToken);

    public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<Account> CreateAsync(string externalSubject, string username, string? email,
        CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var account = new Account
        {
            ExternalSubject = externalSubject,
            Username = username,
            Email = email,
            ChipBalance = Account.StartingChips,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Accounts.Add(account);
        db.AccountStats.Add(new AccountStats { AccountId = account.Id });
        await db.SaveChangesAsync(cancellationToken);
        return account;
    }

    public async Task<bool> UpdateProfileAsync(Guid id, string username, string? avatarKey,
        CancellationToken cancellationToken = default)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null) return false;

        account.Username = username;
        account.AvatarKey = avatarKey;
        account.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        int deleted = await db.Accounts.Where(a => a.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task UpdateEmailAsync(Guid id, string? email, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        await db.Accounts
            .Where(a => a.Id == id && a.Email != email)
            .ExecuteUpdateAsync(set => set
                .SetProperty(a => a.Email, email)
                .SetProperty(a => a.UpdatedAt, _ => now), cancellationToken);
    }

    private static readonly IReadOnlyDictionary<Guid, int> NoAmounts = new Dictionary<Guid, int>();

    public async Task<WithdrawAllResult> TryWithdrawAllAsync(IReadOnlyList<Guid> accountIds, int minimum,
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
            var amounts = new Dictionary<Guid, int>(accountIds.Count);
            foreach (var id in accountIds)
            {
                int? balance = await db.Accounts
                    .Where(a => a.Id == id)
                    .Select(a => (int?)a.ChipBalance)
                    .FirstOrDefaultAsync(token);
                if (balance is null)
                {
                    await transaction.RollbackAsync(token);
                    return new WithdrawAllResult(BuyInResult.UnknownAccount, NoAmounts);
                }
                if (balance < minimum)
                {
                    await transaction.RollbackAsync(token);
                    return new WithdrawAllResult(BuyInResult.InsufficientFunds, NoAmounts);
                }
                await db.Accounts
                    .Where(a => a.Id == id)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.ChipBalance, 0)
                        .SetProperty(a => a.UpdatedAt, _ => now), token);
                amounts[id] = balance.Value;
            }
            await transaction.CommitAsync(token);
            return new WithdrawAllResult(BuyInResult.Success, amounts);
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
