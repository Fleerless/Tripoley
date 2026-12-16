using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Tripoley.Api.Auth;

namespace Tripoley.Api.Tests.Auth;

public class SessionTokenIssuerTests
{
    private static readonly SymmetricSecurityKey Key =
        new(Encoding.UTF8.GetBytes(TestTokens.SigningKey));

    private static SessionTokenIssuer CreateIssuer(TimeProvider time, int sessionHours = 12) =>
        new(Key, Options.Create(new JwtOptions { SigningKey = TestTokens.SigningKey, SessionHours = sessionHours }), time);

    [Fact]
    public async Task Issue_ProducesAValidTokenCarryingTheSubjectAndClaims()
    {
        var issuer = CreateIssuer(new FakeTimeProvider());
        var subjectId = Guid.NewGuid().ToString();

        string token = issuer.Issue(subjectId, "Ada", isGuest: false);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = Key,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false,
        });

        Assert.True(result.IsValid);
        Assert.Equal(subjectId, result.ClaimsIdentity.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("Ada", result.ClaimsIdentity.FindFirst(SessionClaims.DisplayName)?.Value);
        Assert.Equal(SessionClaims.Account, result.ClaimsIdentity.FindFirst(SessionClaims.AccountType)?.Value);
    }

    [Fact]
    public void Issue_SetsExpiryToSessionHoursFromCurrentTime()
    {
        var time = new FakeTimeProvider();
        var issuer = CreateIssuer(time, sessionHours: 3);

        string token = issuer.Issue(Guid.NewGuid().ToString(), "Guest", isGuest: true);

        var expiry = new JsonWebTokenHandler().ReadJsonWebToken(token).ValidTo;
        Assert.Equal(time.GetUtcNow().UtcDateTime.AddHours(3), expiry, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Issue_MarksGuestTokensWithTheGuestAccountType()
    {
        var issuer = CreateIssuer(new FakeTimeProvider());

        string token = issuer.Issue(Guid.NewGuid().ToString(), "Guest", isGuest: true);

        var accountType = new JsonWebTokenHandler().ReadJsonWebToken(token).GetClaim(SessionClaims.AccountType).Value;
        Assert.Equal(SessionClaims.Guest, accountType);
    }
}
