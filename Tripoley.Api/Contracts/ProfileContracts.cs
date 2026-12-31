using Tripoley.Data;

namespace Tripoley.Api.Contracts;

public sealed record AchievementView(AchievementType Type, bool Unlocked, int Reward);

public sealed record ProfileResponse(
    string Username,
    string? Email,
    string? AvatarKey,
    int ChipBalance,
    int GamesPlayed,
    int PokerHandsPlayed,
    int PokerHandsWon,
    int MichiganRoundsWon,
    IReadOnlyList<AchievementView> Achievements,
    IReadOnlyList<string> AvailableAvatars);

public sealed record UpdateProfileRequest(string Username, string? AvatarKey);
