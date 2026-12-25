namespace Tripoley.Data;

public sealed class AccountAchievement
{
    public Guid AccountId { get; init; }
    public AchievementType Type { get; init; }
    public DateTimeOffset UnlockedAt { get; init; }
}
