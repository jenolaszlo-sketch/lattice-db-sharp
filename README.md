# LatticeDbSharp

[![NuGet](https://img.shields.io/nuget/v/LatticeDbSharp)](https://www.nuget.org/packages/LatticeDbSharp)
[![CI](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/workflows/ci.yml/badge.svg)](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/workflows/ci.yml)
[![License](https://img.shields.io/github/license/jenolaszlo-sketch/lattice-db-sharp)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)

LatticeDbSharp is an independent, safe, idiomatic .NET binding for
[LatticeDB](https://github.com/jeffhajewski/latticedb), an embedded single-file
property-graph database. It brings Cypher, semantic vector search, BM25 and
fuzzy full-text search, explicit transactions, and local-first storage to .NET
without exposing native handles, pointers, or manual memory ownership.

LatticeDbSharp is an **unofficial community wrapper**. It is not affiliated
with, sponsored by, endorsed by, or maintained by the LatticeDB project or its
authors. LatticeDB is created by
[Jeff Hajewski](https://github.com/jeffhajewski) and the
[LatticeDB contributors](https://github.com/jeffhajewski/latticedb/graphs/contributors).
They retain ownership of the engine, C API, file format, documentation, and
upstream bindings.

## What you get

- **Embedded property-graph storage** in a single local database file, with an
  in-memory mode for tests and ephemeral workloads.
- **Cypher query execution** through prepared statements, parameter binding,
  detached rows, and structured query diagnostics.
- **Semantic vector retrieval** with per-node vectors, batch ingestion, and
  top-k similarity search.
- **BM25 and fuzzy full-text search** for indexed node properties, with
  per-property node and edge FTS index management.
- **Explicit transactions** with read-only and read-write modes, deterministic
  commit and rollback, and single-writer behavior.
- **Database serialization and restoration** without exposing native pointers.
- **Idiomatic .NET ownership** through `IDisposable`, `SafeHandle`, detached
  values, and predictable close semantics.
- **NativeAOT and trimming** within the verified smoke-test scope.
- **Local-first knowledge storage** for connected data, retrieval, and
  code-intelligence workloads.

LatticeDbSharp stays a binding. It is not an ORM, a generic database
abstraction, or a consumer-specific schema. It is evaluated in local-first
knowledge and code-intelligence work, including Andirit, but does not encode
Andirit-specific concepts.

## Status

The current published package is **LatticeDbSharp 0.3.0**. It targets `net8.0`
and ships verified native assets for:

- `linux-x64`
- `win-x64`
- `osx-arm64`

The native engine is pinned to LatticeDB v0.15.0 at commit
`9800159e22e200f2b6888c7c6be1810adb695506` plus a disclosed, hash-verified
durable-recovery patch. Native packaging, ABI checks, and the integration suite
run independently for each shipped RID. NativeAOT is smoke-tested on Linux x64;
validate AOT and trimming on your own target RID before relying on them.

Process-interruption recovery has passed the established qualification on the
supported platforms. A separate, narrower storage-corruption limitation is
documented below and must be considered for workloads that require
post-acknowledgement storage integrity.

## Install

```shell
dotnet add package LatticeDbSharp --version 0.3.0
```

## Quick start

```csharp
using System.Collections.Generic;
using LatticeDbSharp;

using var database = LatticeDatabase.OpenMemory();

LatticeNodeId alice;
using (var write = database.BeginWriteTransaction())
{
    alice = write.CreateNode("Person");
    var bob = write.CreateNode("Person");

    write.SetProperty(alice, "name", LatticeValue.From("Ada"));
    write.SetProperty(bob, "name", LatticeValue.From("Grace"));
    write.CreateEdge(alice, bob, "KNOWS");

    write.Commit();
}

using var query = database.Prepare(
    "MATCH (p:Person) WHERE p.name = $name RETURN p.name AS name");

using var read = database.BeginReadTransaction();
var name = query.ExecuteScalar(read, new Dictionary<string, LatticeValue>
{
    ["name"] = LatticeValue.From("Ada"),
}).AsString();
read.Commit();

Console.WriteLine(name); // Ada

// Snapshot and restore without native pointers.
byte[] snapshot = database.Serialize();
using var restored = LatticeDatabase.Deserialize(snapshot);
```

Vector and full-text retrieval use the same explicit transaction model:

```csharp
using LatticeDbSharp;

using var database = LatticeDatabase.OpenMemory(new LatticeDatabaseOptions
{
    EnableVector = true,
    VectorDimensions = 3,
});

database.ExecuteWrite(write =>
{
    write.BatchInsertNodes(
    [
        new LatticeNodeVector("Article", new float[] { 1, 0, 0 }),
        new LatticeNodeVector("Article", new float[] { 0, 1, 0 }),
    ]);
});

var nearest = database.VectorSearch(new float[] { 1, 0, 0 }, count: 2);

database.ExecuteWrite(write =>
{
    var article = write.CreateNode("Article");
    write.SetProperty(article, "text", LatticeValue.From("quick brown fox"));
});

database.CreateNodeFtsIndex("Article", "text");
var matches = database.FtsSearch("Article", "text", "quick", limit: 10);
```

Batch insertion reports native progress on partial failure. Roll back before
retrying:

```csharp
IReadOnlyList<LatticeNodeVector> nodes =
[
    new LatticeNodeVector("Article", new float[] { 1, 0, 0 }),
];

using var write = database.BeginWriteTransaction();
try
{
    write.BatchInsertNodes(nodes);
    write.Commit();
}
catch (LatticeBatchInsertException error)
{
    Console.WriteLine($"{error.CompletedCount}/{error.RequestedCount} nodes created");
    write.Rollback();
}
```

Transactions, prepared queries, and results are native owners. Dispose them in
reverse nesting order. A database refuses to close while a child is active, and
an uncommitted transaction rolls back when disposed.

LatticeDbSharp does not enlist in `System.Transactions.Transaction.Current`. The
pinned engine exposes no prepare or two-phase-commit contract, so ambient
enlistment would imply guarantees the binding cannot make.

## Change data capture (CDC)

LatticeDbSharp exposes the pinned LatticeDB change-data-capture (CDC) bridge:
enroll a database with a durable history identity, then read complete committed
transactions behind independently verifiable anchors.

### Configuration boundary

CDC enrollment requires a **file-backed** database under the pinned native
revision. The native bridge persists the enrollment identity and anchors in the
database write-ahead log, so an in-memory database cannot hold them.

- In-memory databases remain **fully supported** for queries, transactions,
  vectors, and full-text search. Only CDC *enrollment* is unsupported against an
  in-memory database.
- Calling `EnrollCdc` on an in-memory database is rejected by the native bridge.
  Under the current pinned native revision this surfaces as a
  `LatticeCdcException` with `Error == LatticeCdcError.Protocol` and
  `NativeCode == -16`. A more precise native diagnostic is under upstream
  reconciliation, so treat the raw number as subject to change and branch on
  `LatticeCdcError` rather than the code.

### Creating and reopening

Create a new file-backed database with `Create = true`, then enroll:

```csharp
using LatticeDbSharp;

using var db = LatticeDatabase.Open(
    "changes.ltdb",
    new LatticeDatabaseOptions
    {
        Create = true,
        ChangefeedRetention = (byte)LatticeCdcRetention.All,
    });

Guid history = db.EnrollCdc();
LatticeCdcStatus status = db.GetCdcStatus();
// status.TrackingEnrolled == true; status.History == history
```

Reopen an existing database **without** `Create`, so an existing file is never
silently recreated and the enrolled history and anchors persist:

```csharp
using var db = LatticeDatabase.Open(
    "changes.ltdb",
    new LatticeDatabaseOptions
    {
        ChangefeedRetention = (byte)LatticeCdcRetention.All,
    });

LatticeCdcStatus status = db.GetCdcStatus();
// status.TrackingEnrolled == true; status.History matches the enrolled identity
```

### Exception contract

Failed managed CDC operations surface through the public `LatticeCdcException`,
which carries the managed classification (`Error`), the originating operation
(`Operation`), and the raw native code (`NativeCode`):

```csharp
using var db = LatticeDatabase.OpenMemory(
    new LatticeDatabaseOptions { ChangefeedRetention = (byte)LatticeCdcRetention.All });

try
{
    db.EnrollCdc(); // unsupported against an in-memory database
}
catch (LatticeCdcException ex)
{
    // ex.Error       -> LatticeCdcError (e.g. Protocol under the current native revision)
    // ex.Operation   -> originating operation, e.g. "cdc/enroll"
    // ex.NativeCode  -> raw native code (-16 under the current native revision)
}
```

### Persistence scope

CDC enrollment and committed change activity survive database close and reopen
across process boundaries. LatticeDbSharp does not claim power-loss durability,
checkpoint recovery, or arbitrary crash recovery for CDC state beyond the
qualified process-interruption scope.

## Durability and recovery

Ordinary process-interruption recovery is qualified. Subsequent investigation
found that certain **post-acknowledgement** WAL alterations can cause the
published engine to open successfully with fewer acknowledged transactions than
the client committed. The affected states include a truncated or removed final
frame and a valid header frame-count undercount.

This is not a failure of the ordinary crash-recovery qualification. LatticeDbSharp
does not claim comprehensive storage-corruption detection or physical power-loss
qualification. Preserve the complete file family before a writable open after a
storage incident, and keep an independent backup or ledger when
post-acknowledgement integrity matters.

Read the full notice and the additive qualification erratum:

- [Durability and recovery](docs/durability.md)
- [Baseline qualification erratum](docs/latticedbsharp-refresh-strategic-checkpoint-01/BASELINE-QUALIFICATION-ERRATUM.md)

## Roadmap

- **Experimental native refresh.** LatticeDB v0.18.1 is the intended
  experimental upgrade target, retained behind the stable 0.3.0 pin while
  structural recovery issues and an upstream-owned durable-boundary solution are
  assessed. No custom WAL format is planned.
- **Richer graph-result APIs.** Typed node, relationship, and path results with
  complete property maps, labels, relationship types, and endpoints.
- **BoltSharp interoperability.** A separate, provisional `LatticeDbSharp.Bolt`
  adapter is planned against the published `BoltSharp 1.0.0-preview.2` package.
  It is not implemented. The adapter must preserve graph entity types and is
  gated on native and managed feasibility.

See the [roadmap](docs/roadmap.md) and
[Bolt integration direction](docs/bolt-integration.md) for detail.

## Documentation

- [Durability and recovery](docs/durability.md)
- [Architecture](docs/architecture.md)
- [Product specification](docs/product-spec.md)
- [Roadmap](docs/roadmap.md)
- [Compatibility policy](docs/compatibility.md)
- [Native runtime and packaging](docs/native-runtime.md)
- [Native ownership contract](docs/native-ownership.md)
- [Bolt integration direction](docs/bolt-integration.md)
- [BOLT-FEASIBILITY-01 entry proposal](docs/LATTICEDBSHARP-BOLT-FEASIBILITY-01-ENTRY-PROPOSAL.md)
- [Strategic checkpoint and evidence](docs/latticedbsharp-refresh-strategic-checkpoint-01/LATTICEDBSHARP-REFRESH-STRATEGIC-CHECKPOINT-01.md)

## Build

The repository requires the .NET 10 SDK and targets .NET 8:

```shell
dotnet build src/LatticeDbSharp/LatticeDbSharp.csproj
dotnet test tests/LatticeDbSharp.Tests/LatticeDbSharp.Tests.csproj
```

Native integration tests are skipped by default for managed-only development.
The Linux x64, Windows x64, and macOS ARM64 CI gates build the pinned native
base plus the verified patch set, check ABI evidence, and enable native tests
against the generated libraries.

## License and attribution

Only the independently written LatticeDbSharp wrapper source is licensed under
the Apache License 2.0. LatticeDB is copyright © 2025 Jeff Hajewski and is
licensed separately under the MIT License. LatticeDB and all upstream artifacts
retain their original ownership, license, copyright, and attribution terms.
See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
