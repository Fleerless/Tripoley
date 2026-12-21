namespace Tripoley.Data;

public sealed record AccountProfile(
    Account Account,
    AccountStats Stats,
    IReadOnlyList<AccountAchievement> Achievements);

public interface IAccountStatsRepository
{
    Task<AccountProfile?> GetProfileAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task ApplyAsync(Guid accountId, StatsDelta delta, IReadOnlyCollection<AchievementType> unlocked,
        CancellationToken cancellationToken = default);
}
