namespace Tripoley.Data;

public sealed class AccountStats
{
    public Guid AccountId { get; init; }
    public int GamesPlayed { get; set; }
    public int PokerHandsPlayed { get; set; }
    public int PokerHandsWon { get; set; }
    public int MichiganRoundsWon { get; set; }
}

public sealed record StatsDelta(
    int GamesPlayed = 0,
    int PokerHandsPlayed = 0,
    int PokerHandsWon = 0,
    int MichiganRoundsWon = 0);
