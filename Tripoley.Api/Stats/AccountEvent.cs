using Tripoley.Engine;

namespace Tripoley.Api.Stats;

public abstract record AccountEvent(Guid AccountId);

public sealed record GameStarted(Guid AccountId) : AccountEvent(AccountId);

public sealed record MichiganRoundWin(Guid AccountId) : AccountEvent(AccountId);

public sealed record HeartsPayout(Guid AccountId, IReadOnlySet<ChipPoolType> PoolsWon) : AccountEvent(AccountId);

public sealed record PokerHandPlayed(Guid AccountId, PokerSeatResult? Win) : AccountEvent(AccountId);
