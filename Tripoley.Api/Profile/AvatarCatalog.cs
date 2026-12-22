namespace Tripoley.Api.Profile;

public static class AvatarCatalog
{
    public static IReadOnlyList<string> Keys { get; } =
    [
        "neon-cat",
        "synth-wave",
        "vhs-tape",
        "boombox",
        "arcade-ghost",
        "rubik-cube",
        "pixel-heart",
        "chrome-skull",
        "laser-grid",
        "sunset-palm",
        "cassette",
        "retro-robot",
    ];

    public static bool IsValid(string? key) => key is null || Keys.Contains(key);
}
