using Tripoley.Api.Stats;
using Tripoley.Data;
using Tripoley.Engine;

namespace Tripoley.Api.Tests.Stats;

public class AchievementEvaluatorTests
{
    private static readonly Guid Account = Guid.NewGuid();

    private static (StatsDelta Delta, IReadOnlyList<AchievementType> Unlocked) Win(
        int chips, PokerCategory category = PokerCategory.Pair, int beaten = 1) =>
        AchievementEvaluator.Evaluate(new PokerHandPlayed(Account, new PokerSeatResult(0, chips, category, beaten)));

    [Fact]
    public void GameStarted_CountsAGamePlayed()
    {
        var (delta, unlocked) = AchievementEvaluator.Evaluate(new GameStarted(Account));

        Assert.Equal(new StatsDelta(GamesPlayed: 1), delta);
        Assert.Empty(unlocked);
    }

    [Fact]
    public void MichiganRoundWin_CountsAWinAndUnlocksTheAchievement()
    {
        var (delta, unlocked) = AchievementEvaluator.Evaluate(new MichiganRoundWin(Account));

        Assert.Equal(new StatsDelta(MichiganRoundsWon: 1), delta);
        Assert.Equal([AchievementType.MichiganRoundWin], unlocked);
    }

    [Fact]
    public void PokerHand_Lost_CountsOnlyAHandPlayed()
    {
        var (delta, unlocked) = AchievementEvaluator.Evaluate(new PokerHandPlayed(Account, null));

        Assert.Equal(new StatsDelta(PokerHandsPlayed: 1), delta);
        Assert.Empty(unlocked);
    }

    [Theory]
    [InlineData(24, 0)]
    [InlineData(25, 1)]
    [InlineData(49, 1)]
    [InlineData(50, 2)]
    [InlineData(99, 2)]
    [InlineData(100, 3)]
    [InlineData(199, 3)]
    [InlineData(200, 4)]
    public void PokerWin_UnlocksEveryPotTierTheWinnerReached(int chips, int expectedTiers)
    {
        var (delta, unlocked) = Win(chips);

        Assert.Equal(new StatsDelta(PokerHandsPlayed: 1, PokerHandsWon: 1), delta);
        Assert.Equal(expectedTiers, unlocked.Count(type => type.ToString().StartsWith("PokerPot")));
    }

    [Theory]
    [InlineData(PokerCategory.FullHouse, AchievementType.PokerFullHouse)]
    [InlineData(PokerCategory.StraightFlush, AchievementType.PokerStraightFlush)]
    [InlineData(PokerCategory.FourOfAKind, AchievementType.PokerFourOfAKind)]
    public void PokerWin_WithAPremiumHand_UnlocksThatHandAchievement(PokerCategory category, AchievementType expected)
    {
        var (_, unlocked) = Win(chips: 1, category);

        Assert.Equal([expected], unlocked);
    }

    [Fact]
    public void PokerWin_WithAnOrdinaryHandOrNoShowdown_UnlocksNoHandAchievement()
    {
        Assert.Empty(Win(chips: 1, PokerCategory.Flush).Unlocked);
        Assert.Empty(AchievementEvaluator.Evaluate(new PokerHandPlayed(Account, new PokerSeatResult(0, 1, null, 0))).Unlocked);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void PokerWin_UnlocksBeatFourOnlyAtFourBeatenOpponents(int beaten, bool unlocksAchievement)
    {
        var (_, unlocked) = Win(chips: 1, beaten: beaten);

        Assert.Equal(unlocksAchievement, unlocked.Contains(AchievementType.PokerBeatFour));
    }

    [Fact]
    public void HeartsPayout_UnlocksTheSweepOnlyWhenAllFiveFaceCardPoolsAreHeld()
    {
        HashSet<ChipPoolType> all =
        [
            ChipPoolType.AceOfHearts, ChipPoolType.KingOfHearts, ChipPoolType.QueenOfHearts,
            ChipPoolType.JackOfHearts, ChipPoolType.KingQueenOfHearts,
        ];
        HashSet<ChipPoolType> missingOne = [.. all.Where(pool => pool != ChipPoolType.JackOfHearts)];

        Assert.Equal([AchievementType.HeartsFaceCardSweep], AchievementEvaluator.Evaluate(new HeartsPayout(Account, all)).Unlocked);
        Assert.Empty(AchievementEvaluator.Evaluate(new HeartsPayout(Account, missingOne)).Unlocked);
    }
}
