namespace Tripoley.Api.Auth;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

public sealed record AppleIdentity(string Subject, string? Email);

public interface IAppleTokenValidator
{
    Task<AppleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

public sealed class AppleTokenValidator : IAppleTokenValidator
{
    private const string Issuer = "https://appleid.apple.com";
    private const string Metadata = "https://appleid.apple.com/.well-known/openid-configuration";

    private readonly IOptions<AppleOptions> _options;
    private readonly ILogger<AppleTokenValidator> _logger;
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configuration;
    private readonly JsonWebTokenHandler _handler = new();

    public AppleTokenValidator(IOptions<AppleOptions> options, ILogger<AppleTokenValidator> logger)
    {
        _options = options;
        _logger = logger;
        _configuration = new ConfigurationManager<OpenIdConnectConfiguration>(
            Metadata, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever());
    }

    public async Task<AppleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idToken)) return null;

        try
        {
            var configuration = await _configuration.GetConfigurationAsync(cancellationToken);
            var parameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudiences = _options.Value.ClientIds,
                IssuerSigningKeys = configuration.SigningKeys,
                ValidAlgorithms = ["RS256"],
                ValidateLifetime = true,
            };

            var result = await _handler.ValidateTokenAsync(idToken, parameters);
            if (!result.IsValid) return null;

            var subject = result.ClaimsIdentity.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(subject)) return null;

            var email = result.ClaimsIdentity.FindFirst("email")?.Value;
            return new AppleIdentity(subject, email);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Apple token validation failed (network, key fetch, or malformed token).");
            return null;
        }
    }
}
