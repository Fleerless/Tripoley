# 3. Elastic Beanstalk SingleInstance hosting

Status: Accepted (2026-12-31, documenting the current production setup)

## Context

This is a solo portfolio project with a real but small hosting budget (around
$15/month) and near-zero expected traffic (a niche, unmarketed game; realistic
load is single-digit concurrent players, often zero). The workload is
**connection-bound (memory), not CPU- or bandwidth-bound**: a turn-based game
with tiny message rates and tiny per-game state. The client is a static SPA;
the API is a container that must terminate WebSockets for SignalR
([ADR 1](0001-signalr-for-realtime-transport.md)) and holds all game state in
process memory ([ADR 2](0002-in-memory-room-state-behind-iroomregistry.md)).

## Decision

Host the API as a Docker container on **AWS Elastic Beanstalk, SingleInstance**
(no load balancer), on a **t3.micro** in `us-west-2`. Serve the React client as
static files from **S3 behind CloudFront**. Deploy through GitHub Actions
authenticated by **OIDC** (no long-lived AWS keys), promoting an
already-built, release-tagged image rather than rebuilding on deploy.

## Consequences

- Cost stays within budget. SingleInstance means **no ALB**, which is where the
  cost of a load-balanced environment would otherwise land (~$16-18/month for
  the ALB alone, over budget on its own).
- No ALB means **no sticky-session toggle**: enabling stickiness would first
  require converting to a load-balanced environment. This is a cost decision,
  not a free switch, so multi-instance is deferred until there is traffic or
  revenue to justify it.
- A redeploy or instance replacement **ends in-progress games**, because game
  state is in memory (ADR 2). Acceptable at this traffic level.
- Rollback is a re-point of the Elastic Beanstalk environment to an older,
  already-built application version, so it does not depend on a rebuild.
- The 1 GB of RAM on t3.micro is the real ceiling (roughly 1k-5k concurrent
  players before memory/GC pressure), which is far beyond expected traffic.

## Scaling levers, in order (pull only on real evidence)

1. **Vertical first:** bump to t3.small (2 GB), still SingleInstance, still no
   ALB. Roughly doubles headroom for a few dollars.
2. **Resilience / zero-downtime deploys** force a load-balanced environment
   (ALB cost + stickiness). A budget decision, deferred.
3. **Horizontal** only if a genuine hit: prefer room-affinity sharding behind
   `IRoomRegistry` (ADR 2) over distributed game state.

## Alternatives considered

- **Load-balanced Beanstalk from day one.** Buys zero-downtime deploys and a
  sticky-session path, but the ALB alone breaks the budget for traffic that is
  effectively zero.
- **Containers on ECS/Fargate or Kubernetes.** More operational surface and
  cost than a one-container, one-instance app needs. Speculative for this scale.
- **Serverless (Lambda) for the API.** A poor fit for long-lived WebSocket
  connections and in-memory, per-room state; it would force the state out of
  process immediately (reversing ADR 2) for no current benefit.
