# Architecture

This document gives the two views a reviewer usually wants: the **logical**
view (what the components are and how a move flows through them) and the
**deployment** view (what actually runs where on AWS, and how a release gets
there). The reasoning behind the significant choices lives in the
[decision records](adr/README.md).

## Logical view

The client is a renderer; the server owns every rule. Clients send *intents*
over SignalR, the hub validates them against a pure engine, and the hub pushes
state back: a public view to the whole room and a private per-player projection
that contains only that player's own cards.

```mermaid
flowchart LR
  subgraph Client["React + TypeScript client"]
    UI["Lobby / Table UI"]
    Hook["useGame hook"]
    Conn["SignalR connection<br/>+ signed session token"]
  end
  subgraph Server["ASP.NET Core service"]
    Hub["GameHub<br/>(authenticated SignalR hub)"]
    Reg["IRoomRegistry<br/>(state seam)"]
    Room["Room<br/>(wraps engine Game, owns locking)"]
    Engine["Tripoley.Engine<br/>(pure game rules)"]
    Repo["IAccountRepository<br/>(wallet seam)"]
  end
  DB[("PostgreSQL<br/>accounts + wallet")]
  UI --> Hook --> Conn
  Conn -- "intents" --> Hub
  Hub -- "public view + private SelfView" --> Conn
  Hub --> Reg --> Room --> Engine
  Hub --> Repo --> DB
```

- **`Tripoley.Engine`** is pure, deterministic game logic with no I/O
  ([ADR 4](adr/0004-server-authoritative-pure-engine.md)).
- **`GameHub`** is the single real-time surface
  ([ADR 1](adr/0001-signalr-for-realtime-transport.md)); REST is reserved for
  auth, billing, profile, `/version`, and `/health/ready`.
- **`IRoomRegistry`** holds in-flight room/game state in memory behind a seam
  ([ADR 2](adr/0002-in-memory-room-state-behind-iroomregistry.md)); an
  `IdleRoomSweeper` reaps rooms once every member has been gone past a timeout.
- **`IAccountRepository`** is the only path to durable data (accounts and the
  chip wallet in PostgreSQL); game logic never talks to EF Core directly.
- Player identity is a **signed JWT**, not the transient connection id, so a
  dropped client reclaims its seat
  ([ADR 6](adr/0006-jwt-session-identity-for-reconnect.md)).
- The wire types are **generated** from the server's C# contracts and checked
  in CI ([ADR 5](adr/0005-generated-typescript-wire-contracts.md)).

## Deployment view (AWS)

The client is a static SPA served from S3 through CloudFront. The API is a
Docker container on Elastic Beanstalk (SingleInstance, so no load balancer),
terminating WebSockets for SignalR and holding all game state in process memory
([ADR 3](adr/0003-elastic-beanstalk-single-instance-hosting.md)). The two are
reached under separate subdomains. Durable account/wallet data lives in
PostgreSQL, which the API reaches via a connection string supplied through
environment configuration (not committed to the repo).

```mermaid
flowchart TB
  Browser["Player browser<br/>(React SPA)"]

  subgraph AWS["AWS — us-west-2"]
    direction TB
    CF["CloudFront<br/>tripoley.jeffreyfleer.com"]
    S3[("S3<br/>static SPA assets")]
    EB["Elastic Beanstalk<br/>SingleInstance t3.micro<br/>api.tripoley.jeffreyfleer.com<br/><i>Docker: ASP.NET Core + SignalR</i>"]
    DB[("PostgreSQL<br/>accounts + wallet")]
    ECR[("ECR<br/>API container image")]
  end

  Browser -- "HTTPS (static assets)" --> CF --> S3
  Browser -- "WebSocket / HTTPS (gameplay + REST)" --> EB
  EB --> DB
  EB -. "pulls released image" .-> ECR
```

### Release and deploy pipeline

Deploys are driven by GitHub Actions and authenticated to AWS with **OIDC**, so
there are no long-lived AWS keys stored in the repository. A release is built
once and then *promoted*, so production runs the exact image that was released
and a rollback is a re-point to an older version rather than a rebuild.

```mermaid
flowchart LR
  Dev["push to develop"] --> RP["release-please<br/>opens/updates Release PR"]
  RP --> Merge["merge Release PR<br/>(tag vX.Y.Z)"]
  Merge --> Build["build + push API image to ECR<br/>register EB application version"]
  Prod["promote develop → production"] --> Deploy["deploy workflow (OIDC)"]
  Deploy --> PointEB["point Elastic Beanstalk<br/>at the released version"]
  Deploy --> BuildSPA["build SPA for the env<br/>→ S3 → CloudFront invalidation"]
```

The SPA bakes its hub URL (`VITE_HUB_URL`) at build time, so the client is
rebuilt per environment even though the API image is not. See
[`../.github/workflows/deploy.yml`](../.github/workflows/deploy.yml) for the
authoritative pipeline and the environment variables it expects.

## Boundaries worth knowing

- **A redeploy or restart ends in-progress games.** Game state is in process
  memory by design (ADR 2); the durable database holds only accounts and
  wallets, never in-flight games.
- **Reconnect assumes a single instance.** Seat lookup and `Clients.User`
  routing are per-process. Running more than one instance would need sticky
  sessions or room-affinity routing before a reconnect could find its room
  (ADR 2, ADR 3).
