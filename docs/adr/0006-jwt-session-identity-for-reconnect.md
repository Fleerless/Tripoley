# 6. Signed JWT session identity for reconnect

Status: Accepted (2026-12-31, documenting a decision made during reconnect work)

## Context

Game state is held per room in server memory
([ADR 2](0002-in-memory-room-state-behind-iroomregistry.md)), and a player's
seat is tied to that state. Real networks drop connections: a refresh, a tab
sleep, a brief loss of signal. A SignalR connection id is transient (a new one
appears on every reconnect), so it cannot be the player's identity, or a dropped
connection would lose its seat. Players also arrive two ways: signed in with an
external provider (Google, Apple), or as an anonymous guest.

## Decision

Give every player a **signed JWT session token** as their identity, issued by
`SessionTokenIssuer`, and route by that token rather than by the connection id.
A signed-in player's token is backed by a persistent account (found or created
from the provider's subject); a guest's token carries an ephemeral identity and
a fixed per-session stake. Either way the token shape is the same, so everything
downstream (hub authorization, reconnect, the hidden-hand projection) is
identical regardless of how the player signed in.

## Consequences

- A dropped or refreshed client reconnects into the **same seat**, because the
  seat is keyed to the stable token, not the connection.
- Guests can play immediately with no account; the identity model does not fork
  the gameplay path for them.
- Reconnect routing (`Clients.User`, seat lookup) is **per-process** today, so
  it assumes a single instance; multi-instance would need sticky sessions or
  room-affinity routing (see
  [ADR 3](0003-elastic-beanstalk-single-instance-hosting.md)).
- The token outlives the room, but the room does not outlive a server restart
  (ADR 2): the identity survives, the in-progress game does not.
- The anonymous-guest identity does not survive a reinstall and is not a durable
  account; real accounts plus persistence are a prerequisite before any
  app-store launch, tracked separately.

## Alternatives considered

- **Connection id as identity.** Simplest, but it changes on every reconnect, so
  a dropped player could never reclaim a seat. Defeats the purpose.
- **Server-side session store keyed by a cookie.** Adds a stateful session store
  and another thing to scale, when a self-contained signed token already carries
  the identity the hub needs and pairs naturally with SignalR's auth
  ([ADR 1](0001-signalr-for-realtime-transport.md)).
- **Require an account to play.** Removes the guest on-ramp and hurts the very
  thing a multiplayer game lives on (players actually being present). Rejected.
