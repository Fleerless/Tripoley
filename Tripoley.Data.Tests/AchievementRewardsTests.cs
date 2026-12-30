namespace Tripoley.Data.Tests;

public sealed class AchievementRewardsTests
{
    [Fact]
    public void EveryAchievementHasARewardWithinBounds()
    {
        foreach (var type in Enum.GetValues<AchievementType>())
            Assert.InRange(AchievementRewards.For(type), AchievementRewards.Min, AchievementRewards.Max);
    }
}
