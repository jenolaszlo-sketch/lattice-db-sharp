# LATTICEDBSHARP-BOLT-FEASIBILITY-01 - Entry proposal

**Status:** proposed. This document requests authorization; it does not start
implementation.
**Prepared:** 27 November 2026
**Proposed successor to:** the documentation refresh authorized as
`LATTICEDBSHARP-DOCS-REFRESH-01`

## 1. Objective

Determine whether LatticeDbSharp can support a truthful, typed Bolt integration
through an independent adapter, without weakening the core binding or inventing
graph semantics the pinned native engine cannot provide.

The intended architecture is:

```text
Neo4j-compatible clients
        |
     BoltSharp
        |
LatticeDbSharp.Bolt   (provisional name)
        |
   LatticeDbSharp
        |
     LatticeDB
```

The initial dependency is `BoltSharp 1.0.0-preview.2`. The package was resolved
from NuGet during preparation; its archive SHA-256 is
`375b0488fa43c348585401da94ec1ad571617f0304ddd2f172000f08981535ba`.

## 2. Why this commission is needed

BoltSharp already provides a Bolt 5.8 / PackStream 1.0 server transport. It does
not provide a graph database or Cypher execution. LatticeDbSharp provides the
database binding, but its current query surface returns scalar/list/map values,
and the native v0.18.1 C API converts node and relationship query results into
integer IDs.

A Bolt client expects typed nodes, relationships, paths, labels, relationship
types, endpoints, properties, and stable identities. The feasibility question is
whether those can be produced truthfully from the pinned engine. If not, the
adapter must stop rather than guess identity from numeric values.

## 3. Scope

### 3.1 In scope

- Inspect the published `BoltSharp 1.0.0-preview.2` backend contract and hosting
  model.
- Inspect the pinned LatticeDB v0.15.0 and experimental v0.18.1 C ABI for typed
  graph results and property enumeration.
- Build a disposable native/managed probe for `MATCH (a)-[r]->(b) RETURN a,r,b`
  and equivalent read queries.
- Determine whether typed node/relationship/path results can be preserved:
  - labels and relationship types;
  - complete property maps, including nested values;
  - relationship endpoints and direction;
  - stable identities that fit Bolt/PackStream constraints;
  - multiple result columns and aliases.
- Determine whether catalog/schema metadata can be answered truthfully enough
  for client startup and visualization.
- Evaluate official Neo4j driver interoperability over TCP/TLS using BoltSharp's
  current transport.
- Evaluate the gap to WebSocket/WSS transport and Neo4j Browser visualization.
- Produce a go/no-go recommendation and, if go, a bounded adapter design.

### 3.2 Out of scope

- A production `LatticeDbSharp.Bolt` package.
- Bolt 6.x, PackStream 1.1, routing, clustering, or multi-database semantics.
- Writes, server-side transactions beyond read-only query execution, or
  distributed guarantees.
- A fork of BoltSharp or LatticeDB.
- Public upstream issues or pull requests without separate owner authorization.
- NuGet publication, consumer dependency upgrades, or native artifact
  replacement.
- Adding Bolt or ASP.NET Core dependencies to the LatticeDbSharp core package.

## 4. Required investigations

| Area | Question | If no |
|---|---|---|
| Typed results | Can `RETURN n`, `RETURN r`, and path results preserve entity type through the C ABI and managed API? | Stop adapter; BoltSharp may continue independently. |
| Properties | Can every property be enumerated for a visible node/relationship in one read snapshot? | Adapter cannot produce complete entities; stop or narrow truthfully. |
| Labels/types | Are labels and relationship types available without inference? | No Browser-compatible graph result. |
| Endpoints | Are relationship source/target identities and direction available? | No faithful relationship rendering. |
| Identity | Can native IDs be represented without lossy PackStream casts? | Define opaque IDs or stop. |
| Nested values | Are nested lists/maps supported and can they map to Bolt values? | Reject truthfully; do not flatten silently. |
| Catalog | Can client startup metadata be answered without fabricating Neo4j procedures? | Allowlist only truthful responses; unsupported calls fail explicitly. |
| Driver | Does an official Neo4j driver connect and read over TCP/TLS? | No driver compatibility claim. |
| WSS | What is required for WebSocket/WSS transport? | No Browser claim until implemented and qualified. |
| Browser | Does a pinned Browser build render real LatticeDB entities? | No visualization claim. |

## 5. Proposed work sequence

1. **B0 - contract review.** Pin BoltSharp 1.0.0-preview.2, inspect its public
   backend/hosting API, and record the transport and protocol scope.
2. **B1 - native graph-result probe.** Use a disposable checkout of the pinned
   and experimental engines to test typed node/relationship/path results,
   property enumeration, labels/types, endpoints, and nested values.
3. **B2 - managed representation design.** Propose the smallest typed managed
   result primitives needed, preserving `SafeHandle` ownership and the existing
   query API.
4. **B3 - reference adapter spike.** Build a local, non-published adapter
   against a synthetic or in-memory database and BoltSharp, with read-only
   execution only.
5. **B4 - driver and transport qualification.** Test an official Neo4j driver
   over TCP/TLS. Assess WSS requirements separately.
6. **B5 - Browser feasibility.** Attempt a pinned Browser build over the
   supported transport; record exact versions and failures.
7. **B6 - disposition.** Recommend stop, narrow scope, upstream API proposal,
   or a bounded adapter implementation commission.

## 6. Deliverables

- `BOLT-FEASIBILITY-01-SUBJECT-IDENTITY.md`
- `BOLT-FEASIBILITY-01-BACKEND-CONTRACT.md`
- `BOLT-FEASIBILITY-01-NATIVE-GRAPH-RESULTS.md`
- `BOLT-FEASIBILITY-01-MANAGED-RESULTS.md`
- `BOLT-FEASIBILITY-01-DRIVER-TRANSPORT.md`
- `BOLT-FEASIBILITY-01-BROWSER.md`
- `BOLT-FEASIBILITY-01-GATE-DISPOSITION.md`
- `BOLT-FEASIBILITY-01-EVIDENCE-MANIFEST.md`

Evidence must include exact package hashes, native commits, protocol versions,
client/driver versions, transport settings, and the observed rows/entities.

## 7. Gates

| Gate | Pass condition |
|---|---|
| G-1 Subject identity | Exact BoltSharp, LatticeDbSharp, native, and client revisions/hashes recorded. |
| G-2 Backend contract | BoltSharp's actual backend/hosting contract is understood and buildable. |
| G-3 Typed graph results | Node/relationship/path types, labels/types, properties, and endpoints are available without inference. |
| G-4 Read-only safety | Queries execute under real native read-only transactions; no write fallback. |
| G-5 Driver interoperability | An official Neo4j driver connects and reads a typed graph over a supported transport. |
| G-6 Browser/WSS | A pinned Browser build renders real entities, or the gap is explicitly recorded and no claim is made. |
| G-7 No core contamination | LatticeDbSharp core has no Bolt/ASP.NET dependency and no public pointer exposure. |
| G-8 Disposition | A clear stop/narrow/proceed recommendation with evidence. |

## 8. Owner decisions requested

1. Authorize the feasibility commission and its disposable probes.
2. Confirm that the adapter name `LatticeDbSharp.Bolt` remains provisional.
3. Confirm that no public NuGet package will be published from this commission.
4. Confirm whether upstream C API engagement is authorized if a typed-result
   extension is required. Submission still requires separate approval.
5. Confirm whether WebSocket/WSS and Browser visualization are required for the
   first adapter milestone, or whether TCP/TLS driver interoperability is
   sufficient for the feasibility decision.

## 9. Risks

- The native engine may not expose complete property enumeration in one
  snapshot. This is a hard blocker for truthful entity results.
- The public C API may continue to erase entity types. A native API extension
  may be required; upstream ownership is preferred.
- BoltSharp preview.2 is Windows-qualified, lacks WSS, and has no live
  Browser/driver interoperability evidence. Those gaps must not be papered over.
- The adapter could accidentally imply Neo4j semantics the engine does not
  provide. Unsupported catalog/procedure calls must fail explicitly.
- A downstream native patch would create a maintenance burden; it should not be
  undertaken without a separate owner decision.

## 10. Exit criteria

The commission succeeds if it produces a defensible go/no-go answer, exact
evidence, and a bounded next step. It does not succeed merely by producing a
demo that renders a graph while hiding identity or property loss.
