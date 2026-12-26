# Breaking changes between server and client

Status: research and decision (issue #139). Scope here is "compare, evaluate,
choose." The decision is recorded in section 5; implementation of the chosen
approach is deferred to the follow-up work in section 6.

## 1. The problem

A release of the API that no longer works with an already-loaded version of the
web client (or vice versa) is a breaking change. We want three things:

1. A way to **detect** when a change crosses the "breaking" threshold.
2. A place to **log / record** it.
3. A way to be **notified** about it.

## 2. What the contract actually is here

The server is authoritative and the client talks to it over three surfaces:

- **SignalR hub methods** the client invokes: the public methods on
  `Tripoley.Api/Hubs/GameHub.cs`, surfaced to TypeScript as `HubMethods` in
  `tripoley-web/src/api/contracts.ts`.
- **Server-to-client events** the client subscribes to: `ClientEvents`
  (`Tripoley.Api/Hubs/ClientEvents.cs`), surfaced as `ServerEvents`.
- **Data shapes**: the records and enums in `Tripoley.Api/Contracts/*`, surfaced
  as the `interface` and `type` declarations in `contracts.ts`.

A smaller fourth surface is the REST endpoints (auth, billing, profile,
`/version`, `/health/ready`). These matter, but the game itself lives on the
SignalR surface, so that surface is the one a compatibility story has to cover.

### The key existing asset

`Tripoley.ContractGen` reflects over the C# contract types, hub methods, and
events and generates `contracts.ts`. The CI `contracts` job regenerates that
file and fails if the committed copy drifts:

```yaml
- name: Regenerate the TypeScript contract
  run: dotnet run --project Tripoley.ContractGen -- tripoley-web/src/api/contracts.ts
- name: Fail if the generated contract is out of date
  run: git diff --exit-code tripoley-web/src/api/contracts.ts
```

This is important and worth stating precisely: the drift gate guarantees that
the client and server **at the same commit** agree. It proves internal
consistency. It says nothing about whether a change is compatible with an
**older client that is already running** in a browser.

### Why the gap is real even with single-version deploys

Both client and server carry one repo version from release-please
(`VITE_APP_VERSION` and the `/version` endpoint's `APP_VERSION`), and
`deploy.yml` promotes the API first, verifies `/version` and `/health/ready`,
and only then builds the web client and invalidates CloudFront. That ordering
shrinks the window but does not remove it. After the API is live and before a
user picks up the new bundle, an older client can still be talking to the new
server because of:

- CloudFront caching and the propagation delay after an invalidation,
- browser tabs left open across a deploy,
- an installed PWA holding an old bundle.

So the real-world breaking window for this project is **deploy skew**: a cached
or long-lived old client against a freshly deployed server.

## 3. The threshold: when a change "counts"

Because `contracts.ts` is the serialized contract, we can define "breaking"
objectively against that surface. The taxonomy is the same one used by
SemVer, Protobuf wire-compatibility, and schema-registry compatibility modes.

Breaking (an older client can stop working):

- Removing or renaming a hub method the client invokes.
- Removing or renaming a server-to-client event the client listens for.
- Removing or renaming a field on a DTO the client reads.
- Narrowing a field's type, or making a previously non-null field nullable (an
  old client may not null-check it).
- Removing an enum member the client may still send.
- Adding a **required** parameter to a hub method the client invokes.
- Changing meaning while keeping shape (semantic change). This is the one a
  structural diff cannot catch; it has to be caught by review and by marking the
  commit breaking.

Additive (safe):

- A new hub method, a new event, a new optional DTO field.
- A new enum member the client already ignores (as long as the client does not
  treat the enum as exhaustive).

The threshold, then, is: **any non-additive change to the generated
`contracts.ts` surface.** That gives the CI a concrete thing to test rather than
a judgment call.

## 4. Options considered

The problem splits into three independent capabilities. The options below are
grouped that way, because the right answer is a combination, not a single tool.

### A. Detecting / classifying a breaking change

| Option | What it is | Fit here |
| --- | --- | --- |
| A1. Manual SemVer / Conventional Commits | Developer marks `feat!:` or `BREAKING CHANGE:`; release-please bumps the major | Zero infra and already in use, but it relies on the human judgment that is the exact thing that fails. No automated signal. Pre-1.0 (`0.x`) also blurs what "major" means. Keep it, but it cannot be the only line of defense. |
| A2. Diff the generated `contracts.ts` in CI | Compare the PR's generated contract against the base branch's and classify each change against the section 3 taxonomy | Strong fit. Grounded in the real artifact, runs in the CI we already have, no runtime cost. Catches structural breaks automatically. Cannot catch pure semantic changes. We either own a small classifier or run `@microsoft/api-extractor` over a generated `.d.ts` to get a reviewable API report. |
| A3. Schema registry with compat rules | Confluent Schema Registry, Buf (`buf breaking`) for Protobuf, `oasdiff` / `openapi-diff` for REST, Apollo / GraphQL Inspector for GraphQL | This is the literal "enterprise grade" answer and the compat rule engines are mature. But every one of them assumes a specific IDL (Protobuf, Avro, OpenAPI, GraphQL). We use SignalR plus C# records plus a bespoke generator. Adopting one means either re-expressing the whole contract in an IDL, or using the REST-only OpenAPI tools, which miss the SignalR surface that actually matters. Unjustified complexity for this project. |
| A4. Consumer-driven contract tests (Pact + broker) | The client publishes expected interactions; the server is verified against them in CI; a broker's `can-i-deploy` gates a deploy on compatibility between two specific versions | The most direct answer to "will this server work with that client," with a built-in matrix, history, and webhooks. But Pact's websocket / SignalR support is weak (it is HTTP and message focused), and a broker is a service to run and pay for. Too heavy for a solo, near-zero-traffic portfolio app. |

### B. Logging / recording

| Option | What it is | Fit here |
| --- | --- | --- |
| B1. CHANGELOG + release notes | release-please already generates these; add a dedicated breaking-changes section | Free, human-readable, already exists. Good as the release-facing record. |
| B2. Committed contract snapshot | The git history of `contracts.ts` is already a per-commit record of the contract; an `api-extractor` `.api.md` report would be a more readable snapshot diffed in each PR | Free, and the audit trail is just `git log`. This is the registry-like history without a registry. |
| B3. Registry / broker history | Confluent, Buf's registry, PactFlow | Only if we adopted A3 or A4. We are not. |
| B4. Runtime log + metric | Server logs a structured `client_contract_mismatch` event (with the two versions) when it rejects or warns a skewed client, into CloudWatch | Cheap, and it is the only option that tells you the skew is actually happening to real users. Pairs with the runtime guard in the recommendation. |

### C. Notification (the part you asked about)

Given the setup (solo developer, GitHub, GitHub Actions, Elastic Beanstalk, a
~$15/month budget), the realistic answer to "how am I notified" is a layered
one, cheapest first:

| Option | How you find out | Cost |
| --- | --- | --- |
| C1. CI job fails on the PR | GitHub emails you and blocks the merge when the breaking-change detector trips. This is the primary notification and it is already how every other failing check reaches you. | Free, already wired |
| C2. PR label / comment | The detector adds a `breaking-change` label and a comment listing exactly what broke, so the PR itself says why it is red | Free |
| C3. Release notes / GitHub Release | release-please surfaces `BREAKING CHANGE` prominently; the GitHub Release notifies watchers | Free, already in pipeline |
| C4. Runtime alarm | A CloudWatch metric on the `client_contract_mismatch` log (B4), with an SNS email alarm, tells you when a real user hit the skew window in production | Effectively free at this scale |
| C5. Chat webhook | A GitHub Actions step posts to a Slack or Discord webhook on a breaking detection | Free, optional |

So the direct answer: **you are notified first by a CI check that fails on the
pull request (email plus a blocked merge plus a `breaking-change` label and
comment), reinforced by the release CHANGELOG, and optionally by a CloudWatch to
SNS email if a real version-mismatch connection is observed in production.** No
new paid service is needed for any of that.

## 5. Decision (2026-12-25)

Reject the registry and broker stacks (A3, A4). They are the textbook
enterprise answer, but each assumes an IDL we do not use or adds a paid service,
which collides with both the "no unjustified complexity" rule and the budget.
Borrow their core idea instead: run a compatibility check on the versioned
contract artifact in CI, and keep a registry-like history in git.

The chosen design is entirely build-time and release-time. It adds no runtime
code, no new infrastructure, and no cost beyond CI minutes:

1. **Make the threshold explicit** (section 3), tied to the `contracts.ts`
   surface, so "breaking" is objective rather than a judgment call.
2. **CI breaking-change detector** (A2). Extend the existing `contracts` job:
   generate the contract, diff it against the base branch's committed
   `contracts.ts`, and classify against the section 3 taxonomy. A non-additive
   change **fails the job** (C1) and adds a **`breaking-change` label and a PR
   comment** that lists exactly what broke (C2). This one job is the detection,
   the threshold enforcement, and the primary notification.
3. **Record it** with the git history of `contracts.ts` (B2) plus a
   breaking-changes section in the release notes and GitHub Release that
   release-please already produces (B1, C3). No new store. The committed
   `contracts.ts` diff per commit is the audit trail; an `@microsoft/api-extractor`
   report file is an optional nicety, not required.

Conventional Commits and release-please remain the mechanism that feeds the
CHANGELOG and release notes (B1, C3), so a breaking change should still be
marked with `feat!:` or a `BREAKING CHANGE:` trailer. The difference from the
earlier draft is that manual marking is no longer the detector of record: the CI
job in step 2 is, and the commit marker is how that detected break is described
to users in the release notes.

### Explicitly out of scope

Deliberately not chosen, to keep this build-time only:

- The runtime contract-hash handshake and "new version available, reload" prompt
  that would close the deploy-skew window at runtime.
- Runtime observability of skew: the `client_contract_mismatch` log/metric (B4)
  and a CloudWatch to SNS email alarm (C4).
- A chat (Slack/Discord) webhook notification (C5).

These remain valid future work if deploy skew ever proves to be a real
user-facing problem, but nothing in the current traffic profile justifies the
added runtime code and infra now.

## 6. Implementation

The chosen design is a single CI job plus a documentation convention.

- **CI breaking-change detector** (issue #143): the `breaking-changes` workflow
  (`.github/workflows/breaking-changes.yml`) runs on every pull request targeting
  `develop` or `production`. It extracts the base branch's `contracts.ts`, runs
  `tooling/breaking-changes/detect.mjs` to classify the diff against the section 3
  taxonomy, and on a non-additive change fails the job, adds the `breaking-change`
  label, and posts a PR comment listing exactly what broke (A2, C1, C2). Additive
  changes pass and are listed for reference. The detector reads the committed
  `contracts.ts`, which the existing `contracts` drift gate already proves matches
  the C# source at that commit, so it needs no .NET on the runner.
- **Release-notes convention**: a detected breaking change should be marked in
  the commit (`feat!:` / `BREAKING CHANGE:`) so it lands in the CHANGELOG and
  GitHub Release (B1, C3). The `contracts.ts` git history (B2) needs no new work.

### Known limitation

The detector classifies everything the generator puts in `contracts.ts`: DTO
fields and their types and nullability, enum members, hub method names, and
event names. It does **not** see hub method **parameter signatures**, because
`ContractGen` emits only the method names (`HubMethods`), not their arguments. A
parameter change is caught only insofar as it changes a DTO shape (the usual
case here, since intents are passed as DTOs). A purely semantic change that keeps
every shape identical is, by definition, invisible to a structural diff and must
be caught in review and marked breaking by hand.

## 7. References

- Current contract generator: `Tripoley.ContractGen/Program.cs`.
- Current drift gate: the `contracts` job in `.github/workflows/ci.yml`.
- Deploy ordering that bounds the skew window: `.github/workflows/deploy.yml`.
- Tools surveyed but not adopted: Confluent Schema Registry, Buf `buf breaking`,
  `oasdiff` / `openapi-diff`, Apollo / GraphQL Inspector schema checks, Pact and
  PactFlow `can-i-deploy`, Microsoft `@microsoft/api-extractor`.
