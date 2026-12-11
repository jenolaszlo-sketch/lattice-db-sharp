# D-02 â€” Version and applicability matrix

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-02
**Purpose:** establish which conclusions are bound to which revision, so that no
finding is transferred across versions without an applicability proof.

## 1. Revisions under study

| Id | Component | Revision | Identity | Native basis |
|---|---|---|---|---|
| **P30** | LatticeDbSharp | 0.3.0 (published) | commit `6a07c06a3f4177d6b6b4f132ab400bb0dffae042`; nupkg sha256 `714a712fâ€¦` (5,974,974 B); win-x64 `lattice.dll` sha256 `edb4493câ€¦` (2,580,992 B) | P15 |
| **P20** | LatticeDbSharp | 0.2.0 (published) | commit `40bc81ceâ€¦`; nupkg sha256 `04bda0b6â€¦`; win-x64 dll sha256 `3dec7386â€¦` | pre-P15 native line; **not** re-read in this commission |
| **P15** | native LatticeDB | v0.15.0 + disclosed patch | upstream `9800159eâ€¦`; patch manifest `4aeb76b8â€¦`, patch `19cfd8b7â€¦`, effective source `55d9ad7fâ€¦` | â€” |
| **U18** | native LatticeDB | v0.18.1 (upstream tag) | `ce4d672ed3996931f2bd00c36238203502a7360c`, tree `c4e001f2â€¦`, tag object `120ebd89â€¦`; release dll sha256 `6e752adfâ€¦` (3,546,624 B) | â€” |
| **U18s** | native LatticeDB | v0.18.1 source build | local dlls sha256 `d1c6a636â€¦`, `4ba471a7â€¦` (3,740,672 B) | same sources, different toolchain output |
| **CAND** | strict candidate | qualification candidate `d467bd6` | historical | P15-family, strict mode added |
| **DUAL** | dual-slot WAL v4 | design `42f3eb7` | disqualified by independent qualification `40fc5b4` | not upstream |
| **FULL** | full-image reference | alternative package | model-passed, smoke-passed (SC-016) | not upstream |
| **AND** | Andirit | `main` `99b04c0eâ€¦` (pins LatticeDbSharp 0.2.0) | S6.4 entry `dda4358bâ€¦`; S6.4 re-entry `1776ea8câ€¦` | consumer |

All hashes above were re-computed locally from the bytes on disk in this
commission (ledger L-002).

## 2. Format matrix

| Property | P15 | U18 |
|---|---|---|
| Database format version | 3 | 4 |
| WAL format version | 2 | 3 (empty log keeps 2, `wal.zig:38,639`) |
| WAL header size / layout | 4096 B, `frame_count` @8, CRC32C @4092 | identical |
| Frame header size | 32 B | 32 B |
| Frame checksum | data only | header (except checksum) + data |
| Sync statement in the log | none | `synced_frames` u32 @28 |
| Double-write journal | absent | present (`LTDJ` v1) |
| Record types | 13 values, identical set | identical set |
| Reader floor | WAL v1 | WAL v1; refuses a v4 log (`VersionTooNew`, `wal.zig:494`) |

## 3. Finding applicability matrix

Each row states the revision pair on which the statement was **proved**, and whether
the mechanism exists in the other revision. "Mechanism absent" means the failure
cannot occur there; "mechanism present, unproved" means the code path exists and
the same reasoning applies, but no receipt was produced on that artifact in this
commission.

| # | Statement | Proved on | Mechanism in the other revision | Transfer |
|---|---|---|---|---|
| F-01 | A read-only open does not replay pending WAL | P15 (SC-002; E-NEW-A `single intact ro` â†’ `[10]` of `[10,21]`) | U18 replays in memory over an overlay (`database.zig:1319-1380`) | **Not transferable.** P15-only. |
| F-02 | Damage to the newest frame silently drops an acknowledged transaction | P15 (SC-001) and U18 (SC-011) | â€” | Transferable between the pair: both repairs the tail by truncating and lowering the count (`wal.zig:591-601` U18; patch lines 30-43 P15). |
| F-03 | A valid header undercount silently hides complete frames | P15 and U18 | â€” | Transferable: both bound the scan by the declared count (`wal.zig:571` U18; `wal.zig:423` B15); U18 additionally truncates the surplus bytes (`wal.zig:528-531`). |
| F-04 | An unknown record type terminates the process | P15 and U18 (SC-003/U-2) | â€” | Transferable: both decode the type without discriminant validation (`wal.zig:774-777`, `wal.zig:1116-1119`). |
| F-05 | Mid-log damage is refused | P15 (patched, hard error at WAL open) and U18 (`first_bad < synced` â†’ refusal) | â€” | Transferable in behaviour; the *rule* differs (P15: any checksum mismatch; U18: only below the synced boundary). |
| F-06 | Damage to the only frame of a one-frame log is silently trimmed on U18 | U18 (E-NEW-A `single checksum ro/rw` â†’ open 0) | P15 refuses the same damage (`-3`) because the patch makes a checksum mismatch a hard error | **Not transferable** â€” the behaviours diverge; this is a regression of detection from P15 to U18 in the one-frame case. |
| F-07 | A refused read-write open still touches the family (`-journal` mtime advance) | U18 (E-NEW-A `multi checksum rw`: content unchanged, `store-journal` mtime +6.46 s) | P15 has no journal; the same refusal leaves the family byte- and mtime-identical (E-NEW-A `single checksum rw` â†’ `unchanged True`) | **Not transferable** â€” U18-only side effect. |
| F-08 | A writable open destroys the evidence of the damage | P15 (SC-008) and U18 (trim + truncate + checkpoint) | â€” | Transferable. |
| F-09 | Logical redo failures are swallowed | P15 (`recovery.zig:396,403,410`) | U18 refuses the open (`recovery.zig:445,481`) | **Not transferable** â€” U18-only improvement. |
| F-10 | A multi-page flush can tear the data file | P15 (no journal) | U18's journal prevents it (`journal.zig:1-16`) | **Not transferable** â€” U18-only improvement. |
| F-11 | A writer excludes all other opens | P15 and U18 (`page_manager.zig:118-124`) | â€” | Transferable: same locking code in both revisions. |
| F-12 | Checkpoint retires the log in place, with no atomic switch-over | P15 and U18 (`wal.zig:652-667`, `wal.zig:845-861`) | â€” | Transferable. |
| F-13 | Commit is acknowledged only after a WAL fsync | P15 (always) and U18 in `.full` mode (default) | U18 in `.normal` mode does not barrier (`database.zig:489-497`) | Transferable **only** for `.full`; the receipts in this commission are `.full`. |
| F-14 | Every durable commit sits in a frame whose *own* durability is never proven | P15 (no evidence at all) and U18 (the statement excludes the carrying frame, `wal.zig:772`) | â€” | Transferable. |

## 4. Consumer applicability

| Consumer | Native version in use | Exposure to F-02/F-03/F-14 |
|---|---|---|
| LatticeDbSharp 0.3.0 (this repository) | P15 | **Yes**, directly. |
| LatticeDbSharp 0.2.0 | older native line | Mechanism not re-read in this commission; the WAL format family and the in-place checkpoint retirement are the same design lineage, so F-12/F-14 are expected to hold, but this commission records that as **expected, not proved**. |
| Andirit `main` (pins 0.2.0) | older native line | Same qualification as 0.2.0. Andirit's S6.4 scope is graph identity and publication, not storage integrity; this commission does not extend its findings to Andirit's storage behaviour. |
| Upstream v0.18.1 consumers | U18 | **Yes**, with the same F-02/F-03/F-14 and without F-01. |

## 5. What would transfer to a future native release

A future native release inherits the *shape* of these findings only if it keeps the
same three properties:

1. the declared frame count bounds the replay scan;
2. the durability evidence for a commit is written into the same unit that can be
   damaged, and does not cover the unit that carries it;
3. the log is retired by in-place truncation rather than by an atomic switch.

Removing any one of them removes one class of silent loss; all three must go for the
durability contract of D-03 to hold. This is the test the recommended direction in
D-09 has to pass, and it is stated here so that a later release can be checked
against it without re-running this investigation.
