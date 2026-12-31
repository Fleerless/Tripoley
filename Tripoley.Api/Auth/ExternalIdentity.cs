namespace Tripoley.Api.Auth;

public static class ExternalIdentity
{
    public const string Google = "google";
    public const string Apple = "apple";

    public static string Key(string provider, string subject) => $"{provider}:{subject}";
}
