namespace Tripoley.Api.Contracts;

public sealed record PokerShowdownView(IReadOnlyList<PokerAwardView> Awards, int Carryover);
