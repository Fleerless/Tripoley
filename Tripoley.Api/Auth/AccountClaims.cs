using System.Security.Claims;

namespace Tripoley.Api.Auth;

public static class AccountClaims
{
    public static bool TryGetAccountId(this ClaimsPrincipal user, out Guid accountId)
    {
        accountId = Guid.Empty;
        return user.FindFirstValue(SessionClaims.AccountType) == SessionClaims.Account
            && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out accountId);
    }
}
