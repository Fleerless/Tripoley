namespace Tripoley.Engine;

public sealed record PokerAward(int SeatIndex, int Chips, IReadOnlyList<Card> Hand);
