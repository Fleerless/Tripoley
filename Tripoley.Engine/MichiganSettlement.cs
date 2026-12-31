namespace Tripoley.Engine;

public sealed record MichiganSettlement(int? WinnerSeatIndex, int KittyChips, IReadOnlyList<MichiganPayment> Payments);

public sealed record MichiganPayment(int SeatIndex, int Chips);
