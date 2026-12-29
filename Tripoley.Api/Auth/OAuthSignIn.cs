namespace Tripoley.Api.Auth;

using Microsoft.EntityFrameworkCore;
using Tripoley.Api.Contracts;
using Tripoley.Data;

public static class OAuthSignIn
{
    public static async Task<IResult> ResolveAsync(string externalSubject, string? email,
        IAccountRepository accounts, SessionTokenIssuer issuer, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByExternalSubjectAsync(externalSubject, cancellationToken);
        if (account is null) return Results.Ok(new OAuthAuthResponse(NeedsUsername: true, Token: null));

        if (email is not null && email != account.Email)
            await accounts.UpdateEmailAsync(account.Id, email, cancellationToken);

        var token = issuer.Issue(account.Id.ToString(), account.Username, isGuest: false);
        return Results.Ok(new OAuthAuthResponse(NeedsUsername: false, Token: token));
    }

    public static async Task<IResult> CompleteAsync(string externalSubject, string? email, string requestedUsername,
        IAccountRepository accounts, SessionTokenIssuer issuer, CancellationToken cancellationToken)
    {
        if (!UsernameRules.TryNormalize(requestedUsername, out var username, out var error))
            return Results.BadRequest(new { error });

        var existing = await accounts.FindByExternalSubjectAsync(externalSubject, cancellationToken);
        if (existing is not null)
            return Results.Ok(new SessionResponse(issuer.Issue(existing.Id.ToString(), existing.Username, isGuest: false)));

        try
        {
            var account = await accounts.CreateAsync(externalSubject, username, email, cancellationToken);
            return Results.Ok(new SessionResponse(issuer.Issue(account.Id.ToString(), account.Username, isGuest: false)));
        }
        catch (DbUpdateException)
        {
            var raced = await accounts.FindByExternalSubjectAsync(externalSubject, cancellationToken);
            if (raced is not null)
                return Results.Ok(new SessionResponse(issuer.Issue(raced.Id.ToString(), raced.Username, isGuest: false)));
            return Results.Conflict(new { error = "That username is taken." });
        }
    }
}
