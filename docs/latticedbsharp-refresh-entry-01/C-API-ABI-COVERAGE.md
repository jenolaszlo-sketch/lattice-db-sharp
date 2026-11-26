# C API and ABI coverage

The symbol-level matrix covers the union of **104 baseline and 115 target declarations**. It includes both signatures, both Windows export observations, all **84** managed `LibraryImport` declarations and their managed call sites. Every declared C symbol in each respective header resolved in the tested DLL and all 84 imports resolve in both. Signature comparison ignores whitespace and comments. No prototype was removed or changed in this interval. The matrix classifies exposure at the current public wrapper boundary. Internal free/count/accessor functions inherit the public capability they implement. [Complete CSV matrix](evidence/api-coverage.csv) · [Census](evidence/inventory.json) · [Managed interop](../../src/LatticeDbSharp/Interop/NativeMethods.cs)

| Category | Current contract and target review |
| --- | --- |
| Startup/lifetime | `Open` and `OpenMemory` bind v4, with managed defaults and explicit file locking. Earlier open entry points have no managed duplicates. Target v5 adds sync, fsync, vector and changefeed fields. Pin updates require exact source and packaged asset verification. |
| ABI layout | Separate Windows x64 C probes produce equal v4 and recursive value layouts using each header. v4 is 32 bytes with pointer/size field at 0 and lock byte at 26. Value is 24 bytes with union at 8. v5 is 48 bytes, alignment 8, with option flags at 27–29, HNSW fields at 30/32, retention kind at 34 and value at 40. Verify all offsets on every shipped RID, plus both compiler and managed layouts. |
| Calling convention and scalar widths | C exports use the platform C ABI, with managed source-generated interop. C `bool` is a byte in the measured layout. Enums/errors use 4 bytes, IDs 8 bytes, `size_t` pointer width. Match `uint32_t` dimensions/counts separately from `size_t` lengths and counts. v5 stores several enums in explicit byte fields. Supported production ABIs remain the three 64-bit RIDs. |
| UTF-8 and nullability | Managed validates embedded NUL for identifiers and encodes strings. Length-delimited value payloads can carry embedded zeros. Labels from `lattice_node_get_labels` have comma delimiter ambiguity, so wrapper restricts commas. Borrowed query diagnostics permit null. Distinguish absent values, empty slices and NULL output. Target edge type strings also terminate. |
| Ownership | SafeHandle children keep parents alive. Checked close interprets `INVALID_ARG` as retained. Commit success or reported abort consumes the transaction. Rollback consumes active handles even on an error. Target implements opaque tokens and earlier native handle retirement. Review consume/status pairs for no-WAL, failed apply, read-only and terminal errors. |
| Values and buffers | Copy/decode native allocations and free with the matching count or length. Keep query value, column, error and edge string reads within owner lifetime. Target vector getter transfers float storage and requires `lattice_free_vector`. Owned-copy deserialize belongs in scope. Borrowed deserialize requires a pinned owner for all child lifetimes. |
| Callbacks and synchronization | Neither public C header exposes callback registration. Managed transaction delegates are synchronous and use managed cleanup scopes. Stream wait requires a close/timeout/lifetime design before exposure. Database, transaction and query locks serialize access only in their defined scopes. |
| Errors and cancellation | Preserve numeric error codes, distinguish -17/-18/-19, keep staged diagnostic locations nullable and 1-based. No interrupt or cancel surface. Timeout on stream wait is specific to that call. |
| Loading and AOT | Resolver chooses a fully qualified override or app-local/RID-native candidate and caches one handle for its lifetime. Runtime checks the version string. Same-version provenance comes from external build/package hashes. Continue `LibraryImport` and compile with trimming/AOT analyzers. Exercise the actual packaged resolver under JIT, trim, self-contained and AOT. |

[Measured Windows layout](evidence/abi-win-x64.txt) · [Existing ABI probe](../../native/probes/abi.c) · [Ownership notes](../../docs/native-ownership.md)

## Native coverage groups

| Capability | Disposition |
| --- | --- |
| Database open/close, lifecycle status, transactions, node/edge/property operations, traversal, property/FTS indexes, prepared bind/execute/results, vector ingest/search, copied serialization, hash embeddings | Fully or partially exposed per symbol. The CSV identifies bounded conversion, label restrictions and semantic changes. |
| Global edge scan, query cache controls, stream publish/read/offset/sequence/trim and changefeed consumption | No public binding. Blocking stream read requires lifecycle design. |
| Remote embedding client | Intentionally excluded under the existing provider boundary. |
| V5, checkpoint controls, native detach delete and vector read/free/remove | Unbound additions. V5 and detach are compatibility priorities. Add controlled checkpoint and vector operations after lifecycle gates have passed. |
| Changefeed status/trim and borrowed snapshots | Defer until there is a committed owner/retention contract with evidence. |
| Backup/restore, node remove-property, edge delete by stable ID, unique constraints, cancellation | No corresponding C function in either header. Native null-as-delete provides a prospective managed node and edge removal path. CLI backup and replication restore can qualify independently. |

The unmodified 0.3.0 managed probe rejects the v0.18.1 DLL with its native compatibility exception. Keep the version gate intact until the candidate wrapper pins and qualifies the new ABI. The probe does not qualify candidate managed code. RFE-004. [Managed result](evidence/managed-probe.jsonl)
