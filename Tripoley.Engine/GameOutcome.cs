namespace Tripoley.Engine;

public abstract record GameOutcome;

public sealed record MichiganRoundWon(int SeatIndex) : GameOutcome;

public sealed record HeartsSettled(IReadOnlyList<HeartsAward> Awards) : GameOutcome;

public sealed record PokerRoundResolved(IReadOnlyList<int> DealtInSeats, IReadOnlyList<PokerSeatResult> Winners) : GameOutcome;

public sealed record PokerSeatResult(int SeatIndex, int ChipsWon, PokerCategory? Category, int OpponentsBeaten);
