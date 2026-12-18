namespace Tripoley.Api.Contracts;

public sealed record AnteGateView(
    int Cost,
    IReadOnlyList<int> SeatsOwing,
    int? SecondsRemaining
);
