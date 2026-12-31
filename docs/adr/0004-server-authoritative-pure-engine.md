# 4. Server-authoritative pure game engine

Status: Accepted (2026-12-31, documenting a decision made at project start)

## Context

Tripoley has hidden information: each player's hand and the undealt widow must
stay secret, and only the server can be trusted to enforce the rules. A client
that could compute legal moves could also read the data it computed them from.
At the same time, game rules are intricate (three phases: Hearts, Poker,
Michigan Rummy) and are the part of the system most worth testing in isolation,
away from networking, timers, and I/O.

## Decision

Keep the rules in a **pure C# class library, `Tripoley.Engine`, with no I/O**.
Given a game state and a proposed move, it returns the next state or rejects the
move; it reads no clock, no network, no database. The server is **authoritative**:
clients send intents, never state. The hub validates every intent against the
engine, then broadcasts a public view to the room and sends each player a
private projection (`SelfView`) containing only that player's own cards.

## Consequences

- There is no payload a client could inspect to learn an opponent's hand or the
  widow; opponents' holdings are sent as counts only. Hidden information is a
  property of what the server sends, not of client-side obfuscation.
- The engine is deterministic and heavily unit-tested without any test doubles
  for I/O, which is why the bulk of the rule coverage lives there.
- The hub and `Room` own orchestration, locking, timers, and projection; the
  engine owns rules. That boundary keeps "how the game is played" separate from
  "how the game is served" (see
  [ADR 2](0002-in-memory-room-state-behind-iroomregistry.md)).
- Adding or changing a rule is an engine change with engine tests, independent
  of transport and hosting.

## Alternatives considered

- **Client-side rule enforcement with server validation as a formality.** Fails
  the hidden-information requirement outright and duplicates the ruleset in two
  languages. Rejected.
- **Rules embedded directly in the hub.** Would entangle game logic with
  SignalR, locking, and timers, making the rules far harder to test and reason
  about. The pure-library boundary is the cheaper long-term design.
