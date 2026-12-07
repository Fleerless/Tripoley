namespace Tripoley.Api.Bots;

public static class BotNames
{
    private static readonly IReadOnlyList<string> Pool =
    [
        "Bender", "R2-D2", "C-3PO", "T-800", "HAL 9000", "WALL-E", "Optimus",
        "Data", "Marvin", "Johnny 5", "Tik-Tok", "Robby", "GLaDOS", "Baymax", "Ultron",
    ];

    public static string PickUnused(IEnumerable<string> takenNames, Random random)
    {
        var used = takenNames.ToHashSet();
        var available = Pool.Where(name => !used.Contains(name)).ToList();
        return available.Count == 0 ? $"Bot {used.Count + 1}" : available[random.Next(available.Count)];
    }
}
