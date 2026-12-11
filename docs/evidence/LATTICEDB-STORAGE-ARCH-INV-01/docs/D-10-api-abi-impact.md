# D-10 â€” API and ABI impact of the recommended direction

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-10
**Basis:** the native C ABI in `include/lattice.h` of the native revisions, and the
managed surface in `src/LatticeDbSharp/` of the canonical repository at `main`
(`7b90961`). Nothing was modified; this is an impact assessment.

## 1. The ABI conventions the proposal must follow

| Convention | Evidence |
|---|---|
| Versioned open-option structs, first field `struct_size` | `lattice.h:170` (v2), `:185` (v3), `:204` (v4), `:316` (v5) |
| A new entry point per options version | `lattice_open` `:347`, `lattice_open_v2` `:354`, `lattice_open_v3` `:361`, `lattice_open_v4` `:371` |
| Older entry points are retained | the v2â€¦v4 symbols remain exported |
| Negative error codes; new failures get new codes | `lattice_error` `:47-79` |
| The managed wrapper binds a specific options version | the campaign harness binds `lattice_open_v4` (`harness/campaign.py:33`) |

The error space relevant to the proposal:

| Code | Name | Meaning today |
|---|---|---|
| -2 | `LATTICE_ERROR_IO` | I/O failure |
| -3 | `LATTICE_ERROR_CORRUPTION` | the database is damaged; this is what the campaign observed as the refusal |
| -9 | `LATTICE_ERROR_READ_ONLY` | the operation needs write access |
| -12 | `LATTICE_ERROR_CHECKSUM` | a checksum failure |
| -16 | `LATTICE_ERROR_DATABASE_LOCKED` | another process holds the database |
| -19 | `LATTICE_ERROR_NEEDS_NEWER_WRITER` | the file was written by a newer writer |

## 2. Impact of the native proposal (D-09)

### 2.1 What must be added to the native ABI

| # | Addition | Kind | Rationale |
|---|---|---|---|
| A-1 | `lattice_inspect_v1(path, options, result*)` | new entry point | an inspection that reports a verdict and never writes the family |
| A-2 | `lattice_inspection_result` | new struct | `status`, `durable_boundary_lsn`, `replayed_through_lsn`, `generation`, `tail_state`, `detail` |
| A-3 | `lattice_inspection_status` | new enum | `complete`, `proved_unacknowledged_tail`, `damaged`, `unknown_boundary`, `unsupported_format` |
| A-4 | `LATTICE_ERROR_INCOMPLETE_HISTORY` (-20) | new error code | the store is readable, but the acknowledged history cannot be reconstructed; **distinct from -3**, which means "the bytes are damaged" |
| A-5 | `LATTICE_ERROR_BOUNDARY_UNKNOWN` (-21) | new error code | the durable boundary cannot be established (e.g. no evidence region and a non-empty log) |
| A-6 | `lattice_open_options_v6` | new options struct | `inspection_mode` (never write), `require_durable_boundary` (refuse when the boundary is unknown) |
| A-7 | `lattice_open_v6` | new entry point | follows the established pattern |

**A-4 and A-5 are the load-bearing additions.** Without a code that means "your
acknowledged history is incomplete" *as distinct from* "the file is corrupt", the
wrapper cannot fulfil D-03 P-3 or P-4, and it would be pushed towards parsing the
log itself â€” which the commission forbids and which would be wrong anyway.

### 2.2 What must change inside the native engine

| # | Change | Where | Risk |
|---|---|---|---|
| B-1 | New WAL format version 4 with a generation field | `wal.zig` header and frame headers | the WAL header layout changes â†’ the header checksum and the version check change; readers below v4 must refuse the log (`VersionTooNew` already exists, `wal.zig:494`) |
| B-2 | Commit-evidence region: its own file or a reserved region with its own checksum | `wal.zig` or a new `evidence.zig` | new persistent artefact â†’ the family grows by one member; the file-family contract (S-05) must list it |
| B-3 | One extra fsync per acknowledged commit | `transaction/manager.zig` commit path | **throughput cost** â€” the only real cost of the whole proposal |
| B-4 | Recovery reads the boundary and refuses when the log below it is incomplete | `recovery.zig` analysis pass | recovery becomes stricter â†’ existing databases whose logs are older must still open (the reader floor logic already handles old versions) |
| B-5 | Declared frame count demoted to advisory; surplus bytes reported, not deleted | `wal.zig` `findLogEnd` | U18 currently truncates surplus bytes (`wal.zig:528-531`); that must become a report |
| B-6 | Record-type discriminant validated at parse time | `wal.zig` iterator | kills the process-termination class (SC-003/U-2); a behaviour change from "abort" to "refuse" |
| B-7 | Checkpoint retirement becomes an atomic generation switch | `checkpoint.zig`, `wal.zig` | the log is no longer truncated in place â†’ a new on-disk shape |

### 2.3 Backwards compatibility

| Artefact | Old readers | New readers |
|---|---|---|
| WAL v2/v3 log | unaffected | must open: the reader floor stays at WAL v1; v2/v3 logs have no evidence region, so the boundary is **unknown** and the engine applies the legacy rule (tail trim) **but reports the boundary as unknown** rather than claiming completeness |
| WAL v4 log | refused (`VersionTooNew`) â€” acceptable, since v4 only ships in a new release | full behaviour |
| Database format | unchanged by this proposal | unchanged |

The important compatibility property: **a new engine opening an old log must not
claim that the acknowledged history is complete.** It must report
`unknown_boundary`. That is a behaviour change for old logs, and it is the honest
one.

## 3. Impact on the managed surface

| # | Change | Surface | Note |
|---|---|---|---|
| C-1 | `LatticeDatabase.Open` gains an inspection mode and an option to require a durable boundary | `LatticeDatabase.cs:38` | a new optional parameter on an existing method; source-compatible |
| C-2 | A new `LatticeInspectionResult` type carrying the status, the boundary LSN and the replayed-through LSN | new public type | must be added to `PublicAPI.Unshipped.txt` (SC-023 already flags that file as out of date) |
| C-3 | `LatticeTransaction.Commit()` (`:764`) reports a tri-state outcome | `LatticeTransaction.cs` | `void` â†’ a result type is a **breaking** managed change; the alternative is a new method `CommitWithOutcome()` plus keeping `Commit()` for compatibility |
| C-4 | `Rollback()` (`:780`) must not be able to report a rollback that did not happen | `LatticeTransaction.cs` | behaviour change, not a signature change; SC-020 |
| C-5 | Documentation: "durable" wording corrected; the read-only open is documented as an inspection, not an audit, on revisions without WAL replay | `README`, `docs/native-runtime.md` | SC-005, SC-002 |
| C-6 | A consumer guidance note: copy the family before any writable open after suspected damage | new doc | SC-008 |

**Managed API compatibility rule.** C-3 is the only breaking item. The house rule
in this repository is to preserve the current API where possible (the prior
roadmap's R2 says "Preserve current API where possible"). The recommended shape is:

* keep `Commit()` and make it throw an explicit exception type that carries
  `Outcome = Unknown` (source-compatible for callers that only catch
  `Exception`);
* add `CommitWithOutcome()` returning `LatticeCommitOutcome { DurableSuccess,
  KnownFailure, Unknown }`;
* make `Rollback()` never report success for a transaction whose commit outcome was
  unknown (SC-020/SC-021).

## 4. ABI stability assessment

| Change | ABI-breaking? | Reason |
|---|---|---|
| New entry points (`lattice_inspect_v1`, `lattice_open_v6`) | no | additions only |
| New structs and enums | no | additions only |
| New negative error codes | no | the existing codes keep their values; the ABI uses `struct_size` to version structs |
| New fields in `lattice_open_options_v6` | no | a new struct; `v5` and earlier remain |
| WAL format version 4 | **not an ABI break**, but a **format break** | old native builds refuse the log (`VersionTooNew`); old *packages* keep working with old logs |
| Behaviour change: unknown record type now refuses instead of aborting | no (ABI), yes (behaviour) | a crash becomes a typed error â€” an improvement, but it changes observable behaviour |
| Behaviour change: surplus bytes reported instead of deleted | no (ABI), yes (behaviour) | the writable path stops destroying evidence |

## 5. What the wrapper must **not** do

1. Parse the WAL, or the evidence region, to decide whether the history is
   complete. The verdict must come from the engine (A-1â€¦A-3).
2. Repair, rewrite or "fix up" a log from the wrapper.
3. Present a successful open as proof that the acknowledged history is intact.
   On a v2/v3 log the engine reports `unknown_boundary`; the wrapper must surface
   that, not translate it into success.
4. Open a family read-write to "check" it.

## 6. Effort outline (not a schedule)

| Item | Size | Note |
|---|---|---|
| Native A-1â€¦A-3, A-6, A-7 (surface only) | small | mostly declarations plus a thin implementation over the existing open path |
| Native B-1, B-4, B-5, B-6 | moderate | format version, recovery rule, count handling, discriminant validation |
| Native B-2, B-3, B-7 | moderateâ€“high | the evidence region, the extra barrier, the atomic retirement â€” the parts that need careful qualification |
| Managed C-1â€¦C-6 | smallâ€“moderate | one new public type, one new method, one behaviour change, documentation |
| Qualification | large | a fault-injection campaign comparable to this one, plus device-level work that has never been done in this estate (SC-014) |

The qualification item is the largest and is the reason the upstream route is
preferred over a fork: the qualification cost is paid once, by the project that
owns the format, instead of once per fork.
