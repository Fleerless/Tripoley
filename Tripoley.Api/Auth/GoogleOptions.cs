namespace Tripoley.Api.Auth;

public sealed class GoogleOptions
{
    public const string SectionName = "Google";

    public string ClientId { get; init; } = "";
}
