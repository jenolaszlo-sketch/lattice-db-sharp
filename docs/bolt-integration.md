# BoltSharp interoperability

**Status: planned, not implemented.** No Bolt adapter package has been
published, and no Neo4j Browser or official-driver interoperability claim has
been established.

## Intended architecture

```text
Neo4j-compatible clients
        |
     BoltSharp
        |
LatticeDbSharp.Bolt   (planned adapter, name provisional)
        |
   LatticeDbSharp
        |
     LatticeDB
```

The intended split keeps the protocol server independent from the embedded
database binding:

- **BoltSharp** owns the Bolt handshake, PackStream codec, message/state
  machine, transport, authentication hooks, and result framing.
- **LatticeDbSharp.Bolt** (working name) adapts a caller-provided LatticeDB
  database to BoltSharp's backend contract. It is planned as a separate package.
- **LatticeDbSharp** remains the safe, idiomatic managed binding and stays free
  of Bolt, ASP.NET Core, and network-server dependencies.

The initial integration dependency is the published NuGet package:

```shell
dotnet add package BoltSharp --version 1.0.0-preview.2
```

## Current BoltSharp scope

BoltSharp 1.0.0-preview.2 is an independent implementation of the Bolt 5.8 /
PackStream 1.0 wire protocol. Its published scope includes Bolt 5.8 handshake
and version negotiation, PackStream serialization, TLS and plaintext TCP
transport, and server-side session handling.

Known gaps that matter for this integration:

- WebSocket/WSS transport is not implemented.
- Live interoperability with Neo4j Browser and official Neo4j drivers has not
  been validated.
- Qualification is currently Windows-focused; formal Linux qualification is
  separate.
- Bolt 6.x and PackStream 1.1 are not supported.
- Routing, clustering, and multi-database server semantics are out of scope.

These are reasons to treat Browser and driver interoperability as a
qualification objective, not as an assumption.

## Why this matters for LatticeDbSharp

LatticeDbSharp currently exposes graph identities as typed `LatticeNodeId` and
`LatticeEdgeId` values, but Cypher query results are returned as ordinary .NET
values. The native v0.18.1 C API also converts node and relationship query
results into integer IDs. A Bolt result needs typed graph entities, not
ambiguous integers.

The primary feasibility objective is therefore to preserve and hydrate graph
entity types end to end:

- typed node, relationship, and path results;
- complete entity property maps;
- labels and relationship types;
- relationship endpoints and direction;
- stable graph identities that survive protocol integer constraints;
- nested graph values where the protocol and engine support them;
- database catalog and schema metadata sufficient for client startup;
- official Neo4j driver interoperability over TCP/TLS;
- WebSocket/WSS transport for Browser visualization;
- Neo4j Browser rendering of real LatticeDB nodes and relationships.

This work is not authorized by the documentation refresh. It is scoped by the
next commission.

## Go/no-go

The adapter is gated on a native and managed graph-result feasibility study. If
the engine and public binding cannot expose correctly typed entities, labels,
properties, and endpoints in one consistent read snapshot, the adapter should
stop. BoltSharp can still be useful independently for other backends.

See the [BOLT-FEASIBILITY-01 entry proposal](LATTICEDBSHARP-BOLT-FEASIBILITY-01-ENTRY-PROPOSAL.md)
for the proposed scope, gates, and owner decisions.
