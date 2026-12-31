# 5. Generated TypeScript wire contracts

Status: Accepted (2026-12-31, documenting a decision made during API build-out)

## Context

The client and server share a wire contract across three surfaces: the hub
methods the client invokes, the server-to-client events it subscribes to, and
the data shapes (records and enums) carried on both. The server is authoritative
([ADR 4](0004-server-authoritative-pure-engine.md)), so the C# types are the
truth. Hand-maintaining a parallel set of TypeScript interfaces invites silent
drift: rename a field in C#, forget the client, and a whole class of
mismatch bugs appears only at runtime.

## Decision

Treat the server's contract records as the **single source of truth** and
**generate** the client's `tripoley-web/src/api/contracts.ts` from them.
`Tripoley.ContractGen` reflects over the API's DTOs and emits the TypeScript
declarations. CI regenerates the file and **fails on drift**, so the committed
contract can never diverge from the C# types.

## Consequences

- There is one definition of each wire shape, in C#; the TypeScript is a build
  output, not a second thing to maintain.
- A contract change is caught at CI time, not at runtime in front of a player.
- Regenerating after changing an API DTO is a documented step
  (`dotnet run --project Tripoley.ContractGen -- tripoley-web/src/api/contracts.ts`).
- The DTO records are excluded from coverage measurement: they carry no
  branching worth asserting, and the contract check guards them instead.
- This addresses detection of some breaking changes but is not the whole story;
  the broader compatibility analysis lives in
  [`../breaking-changes.md`](../breaking-changes.md).

## Alternatives considered

- **Hand-written TypeScript interfaces.** Simple to start, but drift is a
  question of when, not if, and the failure mode is a runtime mismatch. Rejected.
- **A full schema/IDL (OpenAPI, Protobuf) as the source of truth.** Heavier
  tooling and a third artifact to own, when the C# types already express the
  contract precisely and the only consumer is our own SPA. Not justified at this
  scale.
