namespace Tripoley.Api.Auth;

public static class UsernameRules
{
    public const int MinLength = 3;
    public const int MaxLength = 20;

    private static readonly HashSet<string> Reserved =
        new(StringComparer.OrdinalIgnoreCase) { "admin", "administrator", "root", "system", "moderator", "tripoley", "guest" };

    public static bool TryNormalize(string? input, out string username, out string error)
    {
        username = (input ?? string.Empty).Trim();
        error = string.Empty;

        if (username.Length < MinLength || username.Length > MaxLength)
        {
            error = $"Username must be {MinLength}-{MaxLength} characters.";
            return false;
        }

        foreach (char c in username)
        {
            bool allowed = c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '_' or '-';
            if (!allowed)
            {
                error = "Username may only contain letters, numbers, hyphens, and underscores.";
                return false;
            }
        }

        if (Reserved.Contains(username))
        {
            error = "That username is reserved.";
            return false;
        }

        return true;
    }
}
