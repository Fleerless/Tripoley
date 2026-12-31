# 2. In-memory room/game state behind `IRoomRegistry`

Status: Accepted (2026-12-31, documenting a decision made at project start)

## Context

A room wraps an in-progress engine `Game`: the deal, the pools, each player's
hand, whose turn it is. This is **in-flight state**: it changes on nearly every
intent, it is worthless once the game ends, and it is read and written under a
per-room lock so concurrent intents cannot corrupt it.

The game is turn-based with tiny per-game state, so the working set is small.
The real cost of a persistent store for this state would be serializing and
reloading the whole game on every move, plus turning the simple in-process room
lock into a distributed lock. Meanwhile the project does have durable data that
genuinely belongs in a database (accounts and the chip wallet), but that is a
different lifecycle from the game itself.

## Decision

Keep room and game state **in memory on the server**, and put it behind the
`IRoomRegistry` interface (`InMemoryRoomRegistry` is the only implementation
today). The hub depends on the interface, never on the concrete store. Durable
account and wallet data lives in PostgreSQL via a separate seam
(`IAccountRepository`); in-flight game state never touches the database.

## Consequences

- Reads and writes of game state are in-process and fast, guarded by a simple
  per-room lock rather than a distributed one.
- **A server restart or redeploy ends in-progress games.** State lives in
  process memory, so it does not survive a restart. This is an accepted
  trade-off at this stage, not an oversight.
- The `IRoomRegistry` seam means a persistent or shared store can be slotted in
  later without rewriting the hub. If horizontal scaling is ever justified, the
  preferred path is **room-affinity sharding** behind this seam (each room stays
  in memory on one instance, reconnects route to the owning instance) rather
  than fully distributed game state, which would introduce a distributed lock.
- This decision is coupled to the single-instance host in
  [ADR 3](0003-elastic-beanstalk-single-instance-hosting.md) and the
  reconnect identity in [ADR 6](0006-jwt-session-identity-for-reconnect.md):
  rooms are instance-local, so running more than one instance would need sticky
  sessions or a backplane before reconnect could find the room.

## Alternatives considered

- **Persist game state to a database (or Redis) per move.** Buys crash
  survival, but costs a serialize/reload on every move and converts the room
  lock into a distributed lock, for state that is disposable the moment the
  game ends. Not worth it for a turn-based game at this scale.
- **A SignalR Redis backplane as the "scaling" answer.** A backplane shares
  pub/sub across instances, not the in-memory `Room`/`Game` objects, so it does
  not by itself let a second instance serve a room created on the first. It
  solves a different problem than the one in-memory state creates.
