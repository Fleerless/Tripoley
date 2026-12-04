namespace Tripoley.Api.Contracts;

public sealed record PokerSeatView(int SeatIndex, int Committed, bool Folded, bool HasSelected);
