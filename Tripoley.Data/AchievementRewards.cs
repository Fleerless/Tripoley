namespace Tripoley.Data;

public static class AchievementRewards
{
    public const int Min = 100;
    public const int Max = 500;

    private static readonly IReadOnlyDictionary<AchievementType, int> Rewards =
        new Dictionary<AchievementType, int>
        {
            [AchievementType.MichiganRoundWin] = 100,
            [AchievementType.PokerPot25] = 100,
            [AchievementType.PokerPot50] = 150,
            [AchievementType.PokerFullHouse] = 200,
            [AchievementType.PokerPot100] = 250,
            [AchievementType.PokerBeatFour] = 300,
            [AchievementType.HeartsFaceCardSweep] = 300,
            [AchievementType.PokerPot200] = 400,
            [AchievementType.PokerFourOfAKind] = 400,
            [AchievementType.PokerStraightFlush] = 500,
        };

    public static int For(AchievementType type) => Rewards[type];
}
