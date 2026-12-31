namespace Tripoley.Api.Contracts;

public sealed record MichiganSummaryView(
    int? WinnerSeatIndex,
    int ChipsWon,
    IReadOnlyList<MichiganPaymentView> Payments);

public sealed record MichiganPaymentView(int SeatIndex, int Chips);
