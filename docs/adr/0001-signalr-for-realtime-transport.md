# 1. SignalR for the real-time transport

Status: Accepted (2026-12-31, documenting a decision made at project start)

## Context

Tripoley is a shared-table card game. Every player watches one authoritative
board, and a move by one player has to appear on every other player's screen
promptly. The traffic is **bidirectional and low-volume**: clients send small
intents ("play this card", "claim this seat") and the server pushes small state
updates and per-player hand projections back. It is turn-based, so there is no
high-frequency streaming, but it is genuinely push-driven: the server has to
tell clients about state they did not ask for (an opponent's move, a sweeper
reaping an idle room, a reconnect).

The stack is already ASP.NET Core on .NET 10 with a React/TypeScript client, so
the transport should be a first-class citizen of that stack rather than a
bolt-on.

## Decision

Use **ASP.NET Core SignalR** (`Microsoft.AspNetCore.SignalR` on the server,
`@microsoft/signalr` on the client) as the real-time transport. A single
authenticated hub, `GameHub`, exposes the client-callable methods; the server
pushes to clients through strongly described `ClientEvents`.

## Consequences

- The hub is the one network surface for gameplay. Client-to-server calls are
  hub methods; server-to-client messages are hub events. REST is reserved for
  the few request/response concerns that are not gameplay (auth, billing,
  profile, `/version`, `/health/ready`).
- SignalR negotiates its own transport (WebSockets where available, with
  fallbacks), so we do not hand-manage a WebSocket lifecycle. Any eventual host
  must still support WebSockets for the primary transport.
- The client gets a typed proxy and automatic reconnect handling, which pairs
  well with the signed-token identity in [ADR 6](0006-jwt-session-identity-for-reconnect.md).
- SignalR's scale-out story (a backplane, e.g. Redis) is well trodden if it is
  ever needed. Note that a backplane only shares pub/sub, not the in-process
  room state; see [ADR 2](0002-in-memory-room-state-behind-iroomregistry.md)
  and [ADR 3](0003-elastic-beanstalk-single-instance-hosting.md) for why that
  distinction matters here.

## Alternatives considered

- **Raw WebSockets.** Full control, but we would hand-build connection
  lifecycle, reconnect, message framing, and a typed client, all of which
  SignalR already provides on this exact stack. Not worth it for the value.
- **Server-Sent Events (SSE) + REST for the upstream.** SSE is one-directional
  (server to client) and would split the gameplay surface across two mechanisms.
  The game is naturally bidirectional, so this adds moving parts without
  simplifying anything.
- **Polling.** Simple, but it trades latency for request volume and still can
  not cleanly express server-initiated events. Wrong fit for a live table.
