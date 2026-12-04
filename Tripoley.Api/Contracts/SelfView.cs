using Tripoley.Engine;

namespace Tripoley.Api.Contracts;

public sealed record SelfView(
    int? SeatIndex,
    IReadOnlyList<CardDto> Hand,
    IReadOnlyList<CardDto> LegalPlays,
    IReadOnlyList<CardDto>? PokerSelection,
    IReadOnlyList<PokerActionType> LegalPokerActions
);
