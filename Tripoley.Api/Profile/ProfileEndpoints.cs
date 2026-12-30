using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tripoley.Api.Auth;
using Tripoley.Api.Contracts;
using Tripoley.Api.Rooms;
using Tripoley.Data;

namespace Tripoley.Api.Profile;

public static class ProfileEndpoints
{
    public static void MapProfileEndpoints(this IEndpointRouteBuilder app, string rateLimitPolicy)
    {
        app.MapGet("/me/profile", GetProfile).RequireAuthorization();
        app.MapPut("/me/profile", UpdateProfile).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
        app.MapDelete("/me/account", DeleteAccount).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
    }

    private static async Task<IResult> GetProfile(ClaimsPrincipal user, IAccountStatsRepository stats,
        CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);

        AccountProfile? profile = await stats.GetProfileAsync(accountId, cancellationToken);
        return profile is null ? Results.NotFound() : Results.Ok(ToResponse(profile));
    }

    private static async Task<IResult> UpdateProfile(UpdateProfileRequest request, ClaimsPrincipal user,
        IAccountRepository accounts, IRoomRegistry registry, SessionTokenIssuer issuer,
        CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);

        if (!UsernameRules.TryNormalize(request.Username, out string username, out string error))
            return Results.BadRequest(new { error });

        if (!AvatarCatalog.IsValid(request.AvatarKey))
            return Results.BadRequest(new { error = "Unknown avatar." });

        if (registry.FindByUserId(accountId.ToString()) is not null)
            return Results.Conflict(new { error = "Leave your room before editing your profile." });

        try
        {
            if (!await accounts.UpdateProfileAsync(accountId, username, request.AvatarKey, cancellationToken))
                return Results.NotFound();
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { error = "That username is taken." });
        }

        return Results.Ok(new SessionResponse(issuer.Issue(accountId.ToString(), username, isGuest: false)));
    }

    private static async Task<IResult> DeleteAccount(ClaimsPrincipal user, IAccountRepository accounts,
        IRoomRegistry registry, CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);

        if (registry.FindByUserId(accountId.ToString()) is not null)
            return Results.Conflict(new { error = "Leave your room before deleting your account." });

        return await accounts.DeleteAsync(accountId, cancellationToken)
            ? Results.NoContent()
            : Results.NotFound();
    }

    private static ProfileResponse ToResponse(AccountProfile profile)
    {
        var unlocked = profile.Achievements.Select(achievement => achievement.Type).ToHashSet();
        var achievements = Enum.GetValues<AchievementType>()
            .Select(type => new AchievementView(type, unlocked.Contains(type), AchievementRewards.For(type)))
            .ToList();

        return new ProfileResponse(
            profile.Account.Username,
            profile.Account.Email,
            profile.Account.AvatarKey,
            profile.Account.ChipBalance,
            profile.Stats.GamesPlayed,
            profile.Stats.PokerHandsPlayed,
            profile.Stats.PokerHandsWon,
            profile.Stats.MichiganRoundsWon,
            achievements,
            AvatarCatalog.Keys);
    }
}
