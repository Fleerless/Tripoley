using Tripoley.Engine;

namespace Tripoley.Api.Contracts;

public sealed record PokerStateView(
    PokerPhase Phase,
    int Pot,
    int CurrentBet,
    int BetLimit,
    int? CurrentActorSeatIndex,
    IReadOnlyList<PokerSeatView> Seats
);
