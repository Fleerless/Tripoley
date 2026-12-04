namespace Tripoley.Api.Contracts;

public sealed record PokerAwardView(int SeatIndex, int Chips, IReadOnlyList<CardDto> Hand);
