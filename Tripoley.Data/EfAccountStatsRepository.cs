using Microsoft.EntityFrameworkCore;

namespace Tripoley.Data;

public sealed class EfAccountStatsRepository(TripoleyDbContext db, TimeProvider time) : IAccountStatsRepository
{
    public async Task<AccountProfile?> GetProfileAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var account = await db.Accounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);
        if (account is null) return null;

        var stats = await db.AccountStats.AsNoTracking()
            .FirstOrDefaultAsync(s => s.AccountId == accountId, cancellationToken)
            ?? new AccountStats { AccountId = accountId };

        var achievements = await db.AccountAchievements.AsNoTracking()
            .Where(a => a.AccountId == accountId)
            .ToListAsync(cancellationToken);

        return new AccountProfile(account, stats, achievements);
    }

    public async Task ApplyAsync(Guid accountId, StatsDelta delta, IReadOnlyCollection<AchievementType> unlocked,
        CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);

            await db.AccountStats
                .Where(s => s.AccountId == accountId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.GamesPlayed, s => s.GamesPlayed + delta.GamesPlayed)
                    .SetProperty(s => s.PokerHandsPlayed, s => s.PokerHandsPlayed + delta.PokerHandsPlayed)
                    .SetProperty(s => s.PokerHandsWon, s => s.PokerHandsWon + delta.PokerHandsWon)
                    .SetProperty(s => s.MichiganRoundsWon, s => s.MichiganRoundsWon + delta.MichiganRoundsWon), token);

            var reward = 0;
            foreach (var type in unlocked)
            {
                var inserted = await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    INSERT INTO "AccountAchievements" ("AccountId", "Type", "UnlockedAt")
                    VALUES ({accountId}, {type.ToString()}, {now})
                    ON CONFLICT DO NOTHING
                    """, token);
                if (inserted > 0) reward += AchievementRewards.For(type);
            }

            if (reward > 0)
            {
                await db.Accounts
                    .Where(a => a.Id == accountId)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.ChipBalance, a => a.ChipBalance + reward), token);
            }

            await transaction.CommitAsync(token);
        }, cancellationToken);
    }
}
