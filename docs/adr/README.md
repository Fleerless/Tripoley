# Architecture decision records

This folder records the architecturally significant decisions behind Tripoley:
the choices that shaped the system and that a reviewer (or a future
maintainer, including a later me) would otherwise have to reverse-engineer from
the code.

Each record is one file, numbered in the order the decision was made, in the
lightweight format popularized by Michael Nygard: **Context** (the forces at
play), **Decision** (what we chose), **Consequences** (what follows, good and
bad), and **Alternatives considered** (what we rejected and why). A record is
immutable once accepted; if a later decision overturns it, we add a new record
and mark the old one superseded rather than editing history.

For the diagrams and the component/deployment overview, see
[`../architecture.md`](../architecture.md).

## Index

| ADR | Decision | Status |
| --- | --- | --- |
| [0001](0001-signalr-for-realtime-transport.md) | SignalR for the real-time transport | Accepted |
| [0002](0002-in-memory-room-state-behind-iroomregistry.md) | In-memory room/game state behind `IRoomRegistry` | Accepted |
| [0003](0003-elastic-beanstalk-single-instance-hosting.md) | Elastic Beanstalk SingleInstance hosting | Accepted |
| [0004](0004-server-authoritative-pure-engine.md) | Server-authoritative pure game engine | Accepted |
| [0005](0005-generated-typescript-wire-contracts.md) | Generated TypeScript wire contracts | Accepted |
| [0006](0006-jwt-session-identity-for-reconnect.md) | Signed JWT session identity for reconnect | Accepted |
