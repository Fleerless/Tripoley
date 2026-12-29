namespace Tripoley.Api.Auth;

public sealed class AppleOptions
{
    public const string SectionName = "Apple";

    public string[] ClientIds { get; init; } = [];
}
