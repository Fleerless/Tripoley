using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tripoley.Api.Auth;

namespace Tripoley.Api.Tests.Auth;

internal static class TestTokens
{
    public const string SigningKey = "test-signing-key-at-least-32-bytes-long!!";

    public static string MintAccount(Guid accountId, string username) => Mint(
    [
        new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
        new Claim(SessionClaims.DisplayName, username),
        new Claim(SessionClaims.AccountType, SessionClaims.Account),
    ]);

    public static string MintGuest(string displayName) => MintGuest(Guid.NewGuid().ToString(), displayName);

    public static string MintGuest(string userId, string displayName) => Mint(
    [
        new Claim(ClaimTypes.NameIdentifier, userId),
        new Claim(SessionClaims.DisplayName, displayName),
        new Claim(SessionClaims.AccountType, SessionClaims.Guest),
    ]);

    private static string Mint(Claim[] claims)
    {
        var handler = new JsonWebTokenHandler();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });
    }
}
