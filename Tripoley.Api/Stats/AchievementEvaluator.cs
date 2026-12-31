using Tripoley.Data;
using Tripoley.Engine;

namespace Tripoley.Api.Stats;

public static class AchievementEvaluator
{
    public const int BeatenOpponentsForAchievement = 4;

    private static readonly (int MinChips, AchievementType Achievement)[] PotTiers =
    [
        (25, AchievementType.PokerPot25),
        (50, AchievementType.PokerPot50),
        (100, AchievementType.PokerPot100),
        (200, AchievementType.PokerPot200),
    ];

    private static readonly ChipPoolType[] FaceCardPools =
    [
        ChipPoolType.AceOfHearts,
        ChipPoolType.KingOfHearts,
        ChipPoolType.QueenOfHearts,
        ChipPoolType.JackOfHearts,
        ChipPoolType.KingQueenOfHearts,
    ];

    public static (StatsDelta Delta, IReadOnlyList<AchievementType> Unlocked) Evaluate(AccountEvent accountEvent) =>
        accountEvent switch
        {
            GameStarted => (new StatsDelta(GamesPlayed: 1), []),
            MichiganRoundWin => (new StatsDelta(MichiganRoundsWon: 1), [AchievementType.MichiganRoundWin]),
            HeartsPayout payout => (new StatsDelta(), FaceCardPools.All(payout.PoolsWon.Contains) ? [AchievementType.HeartsFaceCardSweep] : []),
            PokerHandPlayed played => EvaluatePokerHand(played),
            _ => throw new ArgumentOutOfRangeException(nameof(accountEvent), accountEvent, "Unknown account event."),
        };

    private static (StatsDelta, IReadOnlyList<AchievementType>) EvaluatePokerHand(PokerHandPlayed played)
    {
        if (played.Win is not { } win)
            return (new StatsDelta(PokerHandsPlayed: 1), []);

        var unlocked = PotTiers
            .Where(tier => win.ChipsWon >= tier.MinChips)
            .Select(tier => tier.Achievement)
            .ToList();

        switch (win.Category)
        {
            case PokerCategory.FullHouse: unlocked.Add(AchievementType.PokerFullHouse); break;
            case PokerCategory.StraightFlush: unlocked.Add(AchievementType.PokerStraightFlush); break;
            case PokerCategory.FourOfAKind: unlocked.Add(AchievementType.PokerFourOfAKind); break;
        }

        if (win.OpponentsBeaten >= BeatenOpponentsForAchievement)
            unlocked.Add(AchievementType.PokerBeatFour);

        return (new StatsDelta(PokerHandsPlayed: 1, PokerHandsWon: 1), unlocked);
    }
}
