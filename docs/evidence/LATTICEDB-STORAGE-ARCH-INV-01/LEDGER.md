# Execution ledger â€” LATTICEDB-STORAGE-ARCH-INV-01

Append-only. Entries are never edited or deleted; a correction is a new entry that
references the superseded entry. Machine-readable twin: `machine-readable/ledger.jsonl`
(one JSON object per line, same order).

Commission: source-level investigation of LatticeDB native storage architecture,
durability and recovery, producing a defensible architectural direction for LatticeDB
persistence. Investigation only â€” no implementation, no format change, no submission,
no downstream remediation, no change to any canonical repository.

## Ledger rules

1. One entry per state change, decision, experiment or deliverable.
2. Entries are append-only. Superseded entries stay in place and are marked by a
   later entry.
3. Every experiment entry records: budget, stop condition, artifact identity,
   command, result, and where the raw receipt lives.
4. No experiment may open a protected original for recovery. All fixtures are
   disposable copies under a scratch root that is removed at the end of the run.
5. Source claims are cited as `file:line` against a named revision.

## Entry index

| Entry | Timestamp (local) | WP | Subject |
|---|---|---|---|
| L-000 | 2026-11-29 (prior session) | â€” | Prior INV-01 campaign and harness sealed into this directory |
| L-001 | 2026-12-01T15:40 | WP-00 | Resumption: workspace, identities and sealed evidence re-verified |
| L-002 | 2026-12-01T15:55 | WP-00 | Authoritative identities re-verified by SHA-256 (no re-download) |
| L-003 | 2026-12-01T16:10 | WP-00 | Prior evidence recovered: harness, fixtures, logs, oracle, draft contract |
| L-004 | 2026-12-01T16:25 | WP-00 | Andirit identifiers pinned: R1-04 and H1 authoritative; F-S64W-01 unresolved |
| L-005 | 2026-12-01T16:50 | WP-01 | v0.15.0 (published baseline) storage architecture reconstructed from source |
| L-006 | 2026-12-01T17:05 | WP-01 | v0.18.1 (upstream) storage architecture reconstructed from source |
| L-007 | 2026-12-01T17:20 | WP-01 | Source-derived model cross-checked against prior receipts â€” full agreement |
| L-008 | 2026-12-01T17:35 | WP-05 | E-NEW-A declared: bounded confirmation of the decisive matrix |
| L-009 | 2026-12-01T18:05 | WP-05 | E-NEW-A executed on published 0.3.0 and v0.18.1 release artifacts |
| L-010 | 2026-12-01T18:20 | WP-01â€¦WP-10 | Deliverables D-01â€¦D-14 authored |
| L-011 | 2026-12-01T18:40 | WP-10 | Terminal disposition recorded; commission closed pending owner review |
| L-012 | 2026-12-01T19:05 | WP-10 | **Owner decision accepted** â€” disposition A; R1 binding; decision transition `7b190ba` |
| L-013 | 2026-12-01T19:08 | WP-10 | Binding obligations O-1â€¦O-8 and failure classes FC-1â€¦FC-4 recorded; rollback-detection limit restated |
| L-014 | 2026-12-01T19:10 | WP-10 | F-S64W-01, R1-04 and H1 retained as open; refusal-before-mutation invariant preserved |
| L-015 | 2026-12-01T19:15 | WP-10 | Investigation prepared for durable remote recovery; no remote configured, nothing published |
| L-016 | 2026-12-01T19:20 | WP-10 | Final owner-decision acknowledgement issued; commission closed |
| L-017 | 2026-12-01T19:45 | WP-10 | Recovery point verified; sealed-evidence verifier added; two recovery-documentation defects corrected |
| L-018 | 2026-12-02T06:05 | PRESERVE-01 | Commission authorized: bounded evidence preservation and repository consolidation only |
| L-019 | 2026-12-02T06:15 | PRESERVE-01 | Private repo created; branch consolidated `evidence`â†’`main` (ref move, no rewrite); pushed as sole branch |
| L-020 | 2026-12-02T06:25 | PRESERVE-01 | Blob-level and working-tree verification PASS; manifest-vs-blob line-ending relationship documented |
| L-021 | 2026-12-02T06:35 | PRESERVE-01 | Fresh clone from GitHub verified: fsck clean, both verifiers PASS, five negative tamper tests detected |
| L-022 | 2026-12-02T06:50 | PRESERVE-01 | Cleanup after demonstrated recoverability; terminal disposition A recorded; commission stopped |
## Entries

### L-001 â€” Resumption and workspace verification (WP-00)

State: resumed after interruption. No new evidence existed beyond the prior INV-01
campaign artifacts already present in this directory.

Verified in this session:

- Canonical repository `<repos>\LatticeDBSharp`, branch
  `main`, HEAD `7b90961`. Not modified by this commission.
- Research worktree `<repos>\LatticeDBSharp-recovery-01`,
  branch `qual-design`, HEAD `40fc5b4`. Read-only for this commission.
- Investigation directory `<solo>\LATTICEDB-STORAGE-ARCH-INV-01`,
  branch `evidence`. Baseline commit `da0657d` seals the prior harness, fixtures,
  logs and draft contract.
- Sealed strategic checkpoint evidence read from
  `LatticeDBSharp/docs/latticedbsharp-refresh-strategic-checkpoint-01/`
  (`FINDINGS-REGISTER.md`, `EVIDENCE-MANIFEST.md`, U-1/U-2 reports).

Decision: continue in this directory; create no second investigation directory.

### L-002 â€” Authoritative identities re-verified (WP-00)

All artifact hashes below were re-computed locally from the bytes on disk in this
session and compared with the sealed records. No download was performed and none is
required.

| Subject | Identity |
|---|---|
| LatticeDBSharp canonical `main` | `7b90961` |
| LatticeDbSharp 0.3.0 published commit | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` (tree `bbbbÐµ128â€¦`) |
| Published `LatticeDbSharp.0.3.0.nupkg` | sha256 `714a712fcce6694e471cf3970bc1a7fb31f62735627f19f2afb86c8bc880bef0`, 5,974,974 B |
| Published win-x64 `lattice.dll` (0.3.0) | sha256 `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914`, 2,580,992 B |
| Native upstream v0.15.0 | `9800159e22e200f2b6888c7c6be1810adb695506` |
| Baseline patch manifest / patch file | `4aeb76b8â€¦` / `19cfd8b7â€¦` (effective source `55d9ad7fâ€¦`) |
| Upstream v0.18.1 (tag) | `ce4d672ed3996931f2bd00c36238203502a7360c` (tree `c4e001f2â€¦`, tag object `120ebd89â€¦`) |
| v0.18.1 official release win `lattice.dll` | sha256 `6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0`, 3,546,624 B |
| Andirit `main` | `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa` (pins LatticeDbSharp 0.2.0) |
| Andirit S6.4 entry seal | `dda4358bc2588368efc6ab6a7bd774857d998026` |
| Andirit S6.4 re-entry seal | `1776ea8ca12ba54dc85e817484711663480569a2` (branch `decisions/s64-entry-01-r1`) |

Applicability rule adopted for the whole commission: a finding is transferable
between native revisions only when the cited source line that produces it exists,
with the same semantics, in both revisions. Every cross-version statement in the
deliverables is marked with the pair of revisions it was proved on.

### L-003 â€” Prior evidence recovered and verified (WP-00)

Recovered in this directory, unmodified:

- `harness/campaign.py`, `harness/abi.py`, `harness/reconcile.py` â€” the campaign
  that produced every prior receipt.
- `fixtures/oracle.json` â€” independent ledger of acknowledged values per shape:
  `checkpoint [10]`, `staged [10]`, `single [10,21]`, `multi [10,21,32]`,
  `mixed [10,21,32]`, plus the uncommitted `999` exclusion rule.
- `fixtures/{windows-020,windows-030,windows-0181,windows-strict,windows-graph,
  linux-020,linux-030,linux-graph}` â€” `results.json` + `inputs.zip` (damaged
  families actually opened).
- `logs/*.txt` â€” the per-trial transcripts of the same campaigns.
- `STORAGE-CORRECTNESS-CONTRACT.md` â€” draft requirements S-01â€¦S-09 (owner
  acceptance still open).
- `machine-readable/baseline.json`.

Damage semantics of the prior campaign were read from source, not assumed
(`harness/campaign.py:84-101`):

- `absent` â€” WAL file deleted;
- `half` â€” final frame cut to half a frame (`raw[:-size//2]`);
- `frame` â€” final frame removed entirely at a frame boundary (`raw[:-size]`);
- `count` â€” header `frame_count` lowered by one, header CRC32C recomputed;
- `checksum` â€” one bit flipped in the first byte of frame 0's data area
  (offset `4096+32`), i.e. the first record's type byte of the first frame.

This distinction matters: the `checksum` case damages an **early** frame, while
`half`/`frame`/`count`/`absent` damage or hide the **newest** frame. The two
classes produce opposite observable outcomes and are treated separately throughout.

### L-004 â€” Andirit identifier pinning (WP-00)

Authoritative definitions recovered this session:

- **R1-04** â€” `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1.md` Â§6
  (branch `decisions/s64-entry-01-r1`, `1776ea8c`): "H1 stores not exercised in
  re-entry". It is an open re-entry gate item, not a storage defect.
- **H1** â€” `docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-traceability-matrix.md`
  line 29: "SQ-04 authenticated prior-writer sets â€” historical graph-only schema-2
  readability and pre-REM refusal controls", executed only on disposable copies
  with the manifest-bound graph-only DB and the pre-REM DB/WAL.
- **F-S64W-01** â€” **not found.** Searched: all local Andirit checkouts and work
  directories (`.delta-s64-work\source`, `ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01`,
  `andirit-consolidation-readme-01`, `andirit-s63-run`), the upstream repository
  trees for `main`, `decisions/s64-entry-01-r1` and `codex/andirit-s64-entry-01`,
  and the web. The identifier appears in no accessible document. The local delta
  investigation defines test cases `W-01â€¦W-10`
  (`ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01/harness/EXPECTATIONS.md`,
  `harness/wal.py:75`) but no finding with this ID.

Disposition rule adopted: F-S64W-01 is carried as an **open identifier**; the
terminal record states the mechanism class it would have to denote and explicitly
declines to assert an authoritative definition. This is a recorded evidence gap,
not a silent omission.

### L-005 â€” v0.15.0 (published baseline) architecture reconstruction (WP-01)

Source of truth: `native/build/latticedb-v0.15.0` at `9800159` plus the disclosed
downstream patch `native/patches/latticedb-v0.15.0-durable-recovery.patch`
(sha256 `19cfd8b7â€¦`), which changes only `src/storage/database.zig` and
`src/storage/wal.zig`. The checked-out tree is at upstream `9800159` with a clean
working tree; the patch is applied as a *disclosed overlay*, and every behaviour
below is labelled unpatched or patched.

Decisive facts (file:line against `9800159`; patched lines are from the patch):

- WAL header: 4096 B, `WalHeader` at `wal.zig:66-94` â€” magic u32 @0, frame_size
  u32 @4, frame_count u64 @8, checkpoint_lsn u64 @16, database_uuid [16] @24,
  version u16 @40, padding @44, header CRC32C @4092.
- Frame header: 32 B, `WalFrameHeader` at `wal.zig:97-114` â€” frame_number u64 @0,
  record_count u16 @8, data_size u16 @10, prev_frame_lsn u64 @16, checksum u32 @24.
- Record header: 32 B, `WalRecordHeader` at `wal.zig:150-167`; record types at
  `wal.zig:120-147` (txn_begin 0x01, txn_commit 0x02, txn_abort 0x03, insert 0x10,
  update 0x11, delete 0x12, page_write 0x20, checkpoint_begin 0x30,
  checkpoint_end 0x31, savepoint 0x40, savepoint_rollback 0x41, clr 0x50,
  large_fragment 0x60).
- Frame write order: `flushCurrentFrame` (`wal.zig:590-615`) writes the frame at
  `WAL_HEADER_SIZE + frame_count*frame_size`, then increments `frame_count`, then
  rewrites the 4096-byte header. The header is therefore always rewritten *after*
  the frame it counts, and neither write is individually synced.
- Sync: `WalManager.sync` (`wal.zig:618-628`) flushes the pending frame and calls
  `file.sync()`.
- Commit boundary: `TxnManager.commit` (`transaction/manager.zig:271-313`) appends
  `txn_commit` and then calls `wal.sync()` before returning success. There is no
  `sync_mode` in this revision: every acknowledged commit is preceded by a WAL
  fsync. `LATTICE_SYNC_MODE` does not exist in v0.15.0 (grep: no match in `src/`).
- Open path: `database.zig:997` â€” the WAL is opened **only** when
  `enable_wal and !read_only`. A read-only open therefore never replays the WAL.
- Recovery: `database.zig:1063-1082` â†’ `RecoveryManager.recover`
  (`recovery.zig:195-241`) â†’ analysis pass (`recovery.zig:244-354`) â†’ redo pass
  (`recovery.zig:357-419`). A frame checksum failure at the newest frame is
  treated as tail corruption (`recovery.zig:257-272`).
- Checkpoint: `checkpoint.zig:99-176` â€” `checkpoint_begin` + WAL sync, page flush,
  `pm.sync()` (data durable), `checkpoint_end`, `setCheckpointLsn`, WAL sync, and
  for `.truncate` mode `wal.truncateToEmpty()` (`wal.zig:652-667`) which truncates
  the WAL **in place** to the header, resets `frame_count` and `checkpoint_lsn` to 0
  and rewrites the header. There is no generation number, no rename, no dual slot:
  the switch-over is not atomic.
- Locking: `page_manager.zig:118-124` â€” an OS advisory lock on the **database
  file itself** (shared for readers, exclusive for writers), taken before any
  read. A reader is refused while a writer holds the file (`DatabaseLocked`).
- Patched behaviour (patch lines 27-80): a physically short **final declared**
  frame is truncated away, `frame_count` is lowered and the header is rewritten
  and synced (patch lines 30-43); a `frame_number` mismatch, an oversized
  `data_size`, a malformed record boundary or a frame checksum mismatch become
  **hard errors** (patch lines 47-60, 66-77). A lowered but valid header count is
  not detected at all.

### L-006 â€” v0.18.1 (upstream) architecture reconstruction (WP-01)

Source of truth: `<temp>\latticedbsharp-recovery-01\upstream` at `ce4d672`
(tag v0.18.1).

Decisive facts (file:line against `ce4d672`):

- WAL format version 3 (`wal.zig:32`); an empty log keeps version 2
  (`wal.zig:38`, `wal.zig:639`) so 0.16.0 can still read a cleanly closed database.
- `WalHeader` is unchanged in layout (`wal.zig:76-104`): same 4096-byte header,
  same `frame_count` at offset 8, same CRC32C at 4092.
- `WalFrameHeader` keeps 32 B and gains `synced_frames: u32` @28
  (`wal.zig:107-138`). The v3 checksum covers the header bytes and the data
  (`frameChecksum`, `wal.zig:153-159`); v1/v2 frames carry a data-only checksum.
- `classifyFrame` (`wal.zig:162-173`): a frame with `record_count == 0` or
  `data_size == 0` is **invalid** (a frame is only ever written with records);
  `data_size` beyond the frame is invalid; otherwise the frame is `.current` if the
  v3 checksum matches, `.legacy` if the data-only checksum matches, else invalid.
- `findLogEnd` (`wal.zig:563-606`): the declared `frame_count` bounds the scan.
  The first invalid frame is `first_bad`. `synced` is the maximum `synced_frames`
  statement among the frames that verify. Damage is **corruption** (refusal) when
  `any_current` and `first_bad < synced`, or when no v3 evidence exists and a valid
  frame follows the bad one. Otherwise the bad frame is an "unsynced tail": the
  file is truncated at it, `frame_count` is lowered, the header is rewritten and
  synced (`wal.zig:591-601`).
- `flushCurrentFrame` (`wal.zig:766-794`) stamps `synced_frames = durable_frames`,
  i.e. the number of frames that were already synced when this frame was written.
  `sync` (`wal.zig:797-808`) sets `durable_frames = frame_count` after `file.sync()`.
  Consequence: frame *k* only ever proves that frames `0â€¦k-1` were synced. The
  statement is a lower bound and never covers the frame that carries it.
- `loadNextFrame` (`wal.zig:1106-1132`) bounds iteration by the declared
  `frame_count` and classifies each frame.
- Record types unchanged (`wal.zig:179-206`); the record header is decoded with
  `std.mem.bytesAsValue` into an `enum(u8)` with **no discriminant validation**
  (`wal.zig:1116-1119` for frames, `wal.zig:209-226` for the record header), which
  is the mechanism behind the recorded process-terminating crash on an unknown
  record type.
- Recovery switch (`recovery.zig:306-368`) is exhaustive over the record-type
  enum; an out-of-range discriminant is undefined behaviour before the switch is
  reached.
- Read-only open: `database.zig:1319-1380` â€” a read-only open with pending WAL
  work opens a writable database over an in-memory `OverlayVfs`
  (`storage/overlay_vfs.zig`), so recovery runs and the files underneath are not
  written. A read-only open therefore *does* see committed WAL state in v0.18.1.
- Sync mode: `database.zig:489-497` â€” `effectiveSyncMode()` reads
  `LATTICE_SYNC_MODE` when `sync_mode` is unset, defaulting to `.full`;
  `database.zig:1811` binds `sync_on_commit` to that mode; the commit path is
  `transaction/manager.zig:303`.
- Checkpoint and WAL retirement keep the same in-place truncation shape as
  v0.15.0 (`wal.zig:845-861`).

### L-007 â€” Source model cross-checked against the prior receipts (WP-01/WP-05)

The source-derived model predicts every prior observation, which is the strongest
single consistency check available without re-running the campaign:

| Case | Source prediction | Prior receipt (`logs/windows-0181.txt`, `logs/windows-030.txt`) |
|---|---|---|
| 0.3.0 read-only, intact | WAL never opened (`database.zig:997`) â†’ data-file rows only | 0.3.0 `single intact ro` â†’ `[10]` (expected `[10,21]`) |
| v0.18.1 read-only, intact | overlay replay, no file write | v0.18.1 `single intact ro` â†’ `[10,21]`, family unchanged |
| 0.3.0 rw, final frame cut/removed/undercounted | patched `findLogEnd` trims or the count bounds the scan â†’ acknowledged commit invisible, open succeeds | `single half/frame/count/absent rw` â†’ `[10]`, open 0 |
| v0.18.1, final frame cut/removed | `first_bad` â‰¥ `synced` â†’ unsynced-tail trim â†’ acknowledged commit invisible | `single half/frame rw` â†’ `[10]`, open 0 |
| v0.18.1, header undercount | declared count bounds the scan, no bad frame found | `single count rw` â†’ `[10]`, open 0 |
| v0.18.1, damage to frame 0 of a multi-frame log | valid frames follow â†’ corruption â†’ refusal | `multi checksum ro/rw` â†’ open `-3` |
| v0.18.1, damage to the only frame of a one-frame log | no v3 evidence and no valid frame after â†’ tail trim, not refusal | `single checksum ro` â†’ open 0, rows `[10]` |
| 0.3.0, damage to frame 0 | patched checksum mismatch is a hard error at WAL open | `single checksum rw` â†’ open `-3` |
| 0.3.0 read-only with a corrupt WAL | WAL never opened â†’ the corruption is invisible | `single checksum ro` â†’ open 0 |
| writer active | exclusive file lock | `-16` for `ro` and `rw` in every shape |

Every row agrees. No prior receipt contradicts the source model.

### L-008 â€” E-NEW-A declared (WP-05)

Purpose: independently re-verify, on the exact published artifacts, the decisive
rows of the matrix that carry the architectural conclusion, so that the terminal
disposition rests on receipts produced by this commission and not only on inherited
receipts.

Scope: shapes `single` and `multi`; cases `intact`, `half`, `frame`, `count`,
`absent`, `checksum`; modes `ro` and `rw`. `ro-off` and the graph shapes are
excluded because they are not decisive for the storage conclusion.

Budget (declared before execution):

| Bound | Value |
|---|---|
| Wall clock, whole experiment | 600 s |
| Wall clock, one trial | 60 s, then process-tree kill (`taskkill /T /F`) |
| Memory | no allocation above the fixture size; fixture â‰¤ 1 MiB per family |
| Output | bounded: one JSON receipt file and one text transcript |
| Concurrency | strictly sequential; one trial at a time |
| Fixtures | disposable copies only, created under the scratch root, deleted at the end |
| Protected inputs | the published DLLs are opened read-only; no fixture ever points at a canonical repository path |

Artifacts under test:

- A = published LatticeDbSharp 0.3.0 win-x64 `lattice.dll`
  (`edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914`).
- B = upstream v0.18.1 official release win-x64 `lattice.dll`
  (`6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0`).

Stop conditions: any trial exceeding its timeout (process tree killed, recorded as
`timeout`), any artifact hash mismatch, any trial that opens a path outside the
scratch root, or exhaustion of the wall-clock budget.

### L-009 â€” E-NEW-A executed (WP-05)

Command:

```
python -B experiments\confirm-decisive-matrix.py `
  --artifact "baseline-030=<temp>\latticedbsharp-recovery-01\baseline\package\runtimes\win-x64\native\lattice.dll" `
  --artifact "upstream-0181=<temp>\latticedbsharp-recovery-01\release\win\latticedb-0.18.1\lib\lattice.dll" `
  --output experiments\e-new-a-results.json
```

Result: **48 trials, 9.0 s wall clock, 0 timeouts, 0 stop conditions hit.** The
scratch tree `C:\Windows\Temp\opencode\storage-arch-01\e-new-a-<epoch>` was removed
at the end of the run. Receipts: `experiments/e-new-a-results.json` and
`experiments/e-new-a-results.txt`.

Every row agreed with the inherited receipts `logs/windows-030.txt` and
`logs/windows-0181.txt`, including the two non-obvious ones: damage to the only
frame of a one-frame log is silently trimmed on v0.18.1 while the patched baseline
refuses it (`-3`), and damage to the first frame of a multi-frame log is refused on
v0.18.1 (`-3`).

**One new observation.** On the v0.18.1 *refused* multi-frame checksum trial the
family still changed: the `store-journal` member's modification time advanced by
6.458 s while its content and length stayed at zero bytes, and the other two
members were bit-identical. The prior receipt carried the same effect
(`fixtures/windows-0181/results.json`) but never isolated it. Source mechanism: the
journal is recovered before the WAL is opened (`page_manager.zig:164-177` runs
before `database.zig:1571`), and recovering a journal truncates and syncs it
(`journal.zig:202-203`). **A refusal on the v0.18.1 writable path is not
side-effect free.** Recorded as AR-05 and D-06 Â§3.

### L-010 â€” Deliverables authored (WP-01â€¦WP-10)

| Deliverable | File | WP |
|---|---|---|
| D-01 architecture reconstruction | `docs/D-01-architecture-reconstruction.md` | WP-01 |
| D-02 version and applicability matrix | `docs/D-02-version-matrix.md` | WP-02 |
| D-03 failure model and durability contract | `docs/D-03-failure-model-durability-contract.md` | WP-03 |
| D-04 WAL/checkpoint crash-point matrix | `docs/D-04-wal-checkpoint-crash-point-matrix.md` | WP-04 |
| D-05 experiment inventory | `docs/D-05-experiment-inventory.md` | WP-05 |
| D-06 read-only and atomicity assessment | `docs/D-06-readonly-atomicity-assessment.md` | WP-06 |
| D-07 comparative engine assessment | `docs/D-07-comparative-engine-assessment.md` | WP-07 |
| D-08 alternatives decision matrix | `docs/D-08-alternatives-decision-matrix.md` | WP-08 |
| D-09 recommended direction | `docs/D-09-recommended-direction.md` | WP-09 |
| D-10 API/ABI impact | `docs/D-10-api-abi-impact.md` | WP-10 |
| D-11 roadmap | `docs/D-11-roadmap.md` | WP-11 |
| D-12 independent challenge register | `docs/D-12-independent-challenge-register.md` | WP-12 |
| D-13 disposition of F-S64W-01 / R1-04 / H1 | `docs/D-13-disposition-andirit-identifiers.md` | WP-13 |
| D-14 sealed terminal record | `docs/D-14-terminal-record.md` | WP-14 |

Commission findings AR-01â€¦AR-12 are registered in D-14 Â§3.

### L-011 â€” Terminal disposition and closure (WP-10)

**Terminal disposition: A â€” upstream-owned native boundary extension** (the labels
A/B/C/D are defined in D-14 Â§4; the prior checkpoint's "Option C" corresponds to A
here). Direction selected on the evidence in D-08; conditions that would change the
selection are recorded there (Â§7) and the open owner questions in D-12.

The commission is closed pending owner review. No implementation, upgrade, format
change, publication, upstream submission, downstream (Andirit) remediation or change
to any canonical repository was made. Evidence manifest:
`machine-readable/evidence-manifest.json`.

---

## Owner decision transition (appended after sealing)

The entries below are an **append-only transition** recording an owner decision
taken after D-14 was sealed. No entry above this line is edited, reordered or
removed; the sealed evidence and the sealed manifest remain as they were.

### L-012 â€” Owner decision accepted (WP-10)

The owner accepted the sealed terminal disposition of LATTICEDB-STORAGE-ARCH-INV-01
and recorded the following decision:

- **Disposition A â€” upstream-owned native boundary extension** is selected (labels
  as defined in D-14 Â§4; the prior checkpoint's "Option C" corresponds to A).
- **The R1 no-silent-loss obligation is binding.** Ground as stated by the owner:
  "Silent omission of acknowledged transactions under the declared storage failure
  model is unacceptable."
- The sealed evidence is preserved without rewriting; this decision is recorded as a
  transition, not as an amendment.

Decision-transition commit: **`7b190ba`** ("Owner decision transition: accept
disposition A, bind R1, record obligations and recovery preparation"), whose parent
is the sealed evidence commit `f589990` and whose grandparent is the baseline
commit `da0657d`. The owner decision record is `docs/D-15-owner-decision-record.md`;
D-01â€¦D-14 and `machine-readable/evidence-manifest.json` are untouched.

Consequence for the roadmap (D-11): Phase 0.5 is answered â€” R1 is binding, so the
deferral option (D-08, disposition D) no longer applies. Phases 1 and 2 remain
unauthorised.

### L-013 â€” Binding obligations and failure classes recorded (WP-10)

Eight obligations are recorded as **mandatory** in D-15 Â§1 and are carried forward
without this commission having implemented any of them:

| Id | Obligation |
|---|---|
| O-1 | Authoritative committed-boundary determination |
| O-2 | Explicit refusal when recovery cannot establish integrity |
| O-3 | Refusal before persistent mutation |
| O-4 | Non-mutating read-only inspection |
| O-5 | Atomic or otherwise protected transition from validation to writable recovery |
| O-6 | Tri-state commit outcome |
| O-7 | Explicit legacy-format capability limitations |
| O-8 | Separation of readability from historical completeness |

Four failure classes are to be distinguished in every future statement and receipt
(D-15 Â§2): **FC-1** crash consistency, **FC-2** accidental corruption, **FC-3**
partial external modification, **FC-4** adversarial rollback.

**Limit restated as binding:** no claim of detecting an arbitrary whole-family
rollback may be made without **independently trusted evidence** held outside the
family; such evidence does not exist in this estate, so a consistent older family
remains indistinguishable from a current one. This restates SC-017 and D-03 Â§7 and
is a constraint on future claims, not a gap in this investigation.

### L-014 â€” Identifiers retained as open (WP-10)

**F-S64W-01, R1-04 and H1 are retained as open.** The missing original definition of
F-S64W-01 is **not inferred**; the evidence gap recorded at L-004 and D-13 Â§1 stands
unchanged.

The known **refusal-before-mutation invariant** of F-S64W-01 is preserved as a
requirement and is bound to obligation O-3. It is preserved as a requirement, **not**
as a claim about current behaviour: the published 0.3.0 baseline refuses a damaged
log with `-3` and leaves the family content-, length- and mtime-identical, while
upstream v0.18.1 refuses with `-3` **after** the `-journal` member's modification
time has advanced (AR-05, ledger L-009; D-06 Â§3). The invariant is therefore not
satisfied by the v0.18.1 writable path today, which is precisely what O-3 requires
to be closed.

### L-015 â€” Prepared for durable remote recovery (WP-10)

State at this entry: the investigation repository has **no remote configured**
(`git remote -v` empty). Publishing is not authorised, so no remote was attached and
nothing was pushed. The investigation was instead prepared for remote recovery:

- the decision transition and this ledger are committed, so the branch `evidence`
  carries the sealed evidence, the owner decision record and the ledger;
- a **transfer bundle** (`git bundle â€¦ --all`) is produced from the branch tip into
  the approved scratch area, verified with `git bundle verify` and clone-tested
  into a disposable directory; its SHA-256, the verification output and the clone
  result are recorded in `machine-readable/bundle-receipt.json` (committed
  immediately after the bundle is produced, so the bundle itself carries everything
  except its own receipt);
- the procedure, the expected hashes and the checklist are in `RECOVERY.md` and
  `machine-readable/RECOVERY-POINT.json`;
- `machine-readable/evidence-manifest-2.json` is an **additive** post-decision
  manifest; the sealed manifest is not rewritten.

The three source repositories were verified untouched at this entry:
`LatticeDBSharp` @ `7b90961`, `LatticeDBSharp-recovery-01` @ `40fc5b4`, upstream
LatticeDB @ `ce4d672`, each with a clean working tree.

### L-016 â€” Final acknowledgement and closure (WP-10)

The final owner-decision acknowledgement is issued. The commission is closed.

No implementation of the proposed storage extension, no permanent fork, no upstream
submission, no publication, no package release, no consumer migration and no
resumption of Andirit has been or is implied by this transition. The next intended
commission is **LATTICEDB-STORAGE-CONTRACT-01**, which **requires separate
authorisation** and is **not begun**.

### L-017 â€” Recovery point verified; sealed-evidence verifier added (WP-10)

Recorded after L-016 because it is a verification activity performed while
executing the recovery preparation of L-015, and because it corrects a defect in
that preparation.

**What was verified.**

| # | Check | Result |
|---|---|---|
| 1 | The sealed evidence is unmodified after the decision transition | **Confirmed.** The sealed manifest (`machine-readable/evidence-manifest.json`, 51 files) matches on all 49 immutable files. The two live ledgers (`LEDGER.md`, `machine-readable/ledger.jsonl`) were checked as **insertion-only**: `git diff f589990` reports 110 and 5 insertions and **0 removed or modified lines**, so every sealed line survives unmodified and in order. |
| 2 | A naive per-file hash loop against the sealed manifest | **Fails by design.** It reports the two live ledgers as modified, because the owner-decision transition appended to them. `RECOVERY.md` Â§4.2 had instructed a recovering party to expect `True` for all 51 sealed files; that expectation was wrong and was corrected. |
| 3 | Line-ending sensitivity | **A latent false alarm was found and fixed.** The host has `core.autocrlf=true`, so a fresh checkout rewrites LF to CRLF in every text file. A byte-comparison check therefore flags ~25 sealed files as modified in a clean clone. The verifier compares on the canonical (LF) form and reports such files as *line-ending-equivalent*. This was discovered by cloning the repository, not by inspection. |
| 4 | The verifier can actually fail | **Confirmed by negative testing.** Four tamper classes were each detected with exit code 1: an altered sealed deliverable; a rewritten sealed ledger line; a deleted sealed ledger entry; and a forged index row in `LEDGER.md` with no JSONL twin. The last case required a cross-twin consistency check, since a forged index row is technically an insertion and so passed the insertion-only rule. |
| 5 | Transfer bundle | **Verified.** `git bundle verify` reports the bundle as okay and records a complete history; a clone into a disposable directory reproduces branch `evidence` at `3af5ee8`; `git fsck --full` reports no errors; the verifier reports `RESULT: PASS` in the clone. Bundle SHA-256 `5169735198ce344aâ€¦`, 222,651 bytes, receipt in `machine-readable/bundle-receipt.json`. |
| 6 | Source repositories | **Untouched.** `LatticeDBSharp` @ `7b90961`, `LatticeDBSharp-recovery-01` @ `40fc5b4`, upstream LatticeDB @ `ce4d672`, each with a clean working tree. |

**Artefacts added or corrected at this entry.**

| Artefact | Change |
|---|---|
| `tools/verify-sealed-integrity.py` | **new** â€” the authoritative sealed-evidence check: immutable digest match, insertion-only ledger check, ledger sequence and cross-twin consistency, line-ending aware, exit code 1 on any violation. |
| `RECOVERY.md` | Â§4.2 rewritten to specify the tool instead of the incorrect naive hash loop; the line-ending caveat and the tamper-detection evidence were added; the duplicate `4.4` heading was removed; checklist items 3â€“5 were corrected. |
| `machine-readable/RECOVERY-POINT.json` | the naive hash command was removed from `verification` and replaced with the tool; a `verification_note` and explicit ledger-entry ranges were added. **A missing comma that made this file invalid JSON was introduced by that edit and repaired in the same transition** (`cd2dd82`). |
| `machine-readable/evidence-manifest-2.json` | regenerated; it now excludes itself and the bundle receipt, so every path it lists is present in the transfer bundle. The sealed manifest is untouched. |

**Note on the ledger and the sealed manifest.** The sealed manifest records the
digests of the two ledgers **as they stood at sealing**. Those two files are
append-only by design and therefore no longer match their sealed digests. This is
the intended consequence of the owner instruction to record the decision as an
append-only transition, and it is why the verifier checks the two classes
separately rather than applying one rule to all 51 files.

**Nothing was published.** No remote is configured; no push was performed. The
bundle is a local transfer artefact in the approved scratch area.

---

## PRESERVE-01 â€” evidence preservation and repository consolidation (appended)

Entries L-018â€¦L-022 record LATTICEDB-STORAGE-ARCH-PRESERVE-01, authorized by the
owner on 2026-12-02 as a **bounded** commission: preserve and consolidate the
closed INV-01 evidence; modify no source repository; implement nothing; close no
finding. The entries above this line are unchanged; the sealed manifest and the
sealed commit `f589990` are untouched.

### L-018 â€” Commission authorized and scoped (PRESERVE-01)

Owner authorization received: create a dedicated **private** GitHub repository
under `<owner-handle>-sketch`; preserve the complete history, sealed evidence,
append-only ledgers, owner decision, recovery documentation and verification
tooling; consolidate onto `main` as the sole canonical local and remote branch
without rewriting historical commits; verify sealed evidence against canonical
Git blobs separately from line-ending-aware working-tree verification; verify the
append-only ledger transitions against their sealed baselines; demonstrate remote
recoverability with a fresh clone including Git integrity, evidence integrity and
negative tamper tests; record the canonical URL, commit identity, tree identity and
verification results; remove redundant clones/bundles/scratch only after
recoverability is demonstrated and contents confirmed recoverable; maintain one
canonical local working copy.

Explicit non-goals, all honored: no modification of LatticeDBSharp, upstream
LatticeDB, Andirit or any other source repository; no implementation, upstream
submission, package publication or storage contract design;
LATTICEDB-STORAGE-CONTRACT-01 remains a separate future commission. All INV-01
obligations, qualifications, exclusions and unresolved findings remain binding; no
finding was closed through consolidation.

### L-019 â€” Private repository created; consolidated onto `main`; pushed (PRESERVE-01)

| Property | Value |
|---|---|
| Canonical URL | `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git` |
| Visibility | private (verified via GitHub API: `private: true`, `visibility: private`) |
| Branch consolidation | `git branch -m evidence main` â€” **ref move only**: `evidence` @ `6444b11fecec1abcb705c461ef03081a0ace39f3` became `main` @ the same `6444b11â€¦`. No commit amended, rebased or rewritten; historical `inv <inv@local>` commits remain byte-identical and are grandfathered by the identity policy's `historical-exceptions.txt`. |
| Sole branch | `git ls-remote` shows exactly `refs/heads/main` (+ HEAD); remote default branch `main`; local repo has exactly one branch `main` tracking `origin/main` |
| Push | `git push -u origin main` â†’ `6444b11..f7e53c8 main -> main`; remote at `f7e53c8373d316521097eb756e539eb3f82fa9ae` after the verifier commit |
| Commit count | local 11 = remote 11; `da0657d`, `f589990`, `6c148e7` all confirmed ancestors of `origin/main` |
| Identity policy | discovered and respected: once a remote matching `github.com/<owner-handle>-sketch/**` exists, a managed hook requires new commits to use `jenol <<owner-handle>-sketch@users.noreply.github.com>` and rejects AI-agent identities. All PRESERVE-01 commits use that identity. |

### L-020 â€” Sealed evidence verified at blob level and working-tree level (PRESERVE-01)

Two separate verifiers, both PASS in the canonical repo:

* `tools/verify-sealed-blobs.py` (new; **canonical Git blob** level, line-ending
  independent): sealed tree identity matches (`d0e8733aâ€¦`); **49/49** sealed
  manifest digests are explained by the `f589990` blob â€” **33** match the raw blob
  digest, **16** inherited Windows text files (`logs/*`, `fixtures/*/results.json`,
  `harness/abi.py`, `machine-readable/baseline.json`, `experiments/e-new-a-results.*`)
  match the **CRLF-checkout form of the LF blob**, because the sealed manifest was
  generated over the working tree while Git stores LF-normalized blobs. All **49
  immutable blobs are byte-identical between `f589990` and HEAD** â€” consolidation
  rewrote no historical content. Live ledgers at HEAD vs their `f589990` blobs:
  insertion-only (148 and 6 lines inserted, **0 removed or modified**).
* `tools/verify-sealed-integrity.py` (working tree, line-ending aware): PASS â€” 49
  immutable files match (byte-exact or line-ending-equivalent under
  `core.autocrlf=true`); ledger order L-001â€¦L-017; twins consistent; post-decision
  manifest 0 mismatches.

### L-021 â€” Fresh clone from GitHub; remote recoverability demonstrated (PRESERVE-01)

Cloned the canonical URL into a disposable directory at remote commit
`f7e53c8373d316521097eb756e539eb3f82fa9ae` (tree `7007ea6cf65907af20344ad4e7cfa47f9c97479c`):

| Check | Result |
|---|---|
| `git fsck --full` | clean, exit 0 |
| `tools/verify-sealed-integrity.py` | RESULT: PASS, exit 0 |
| `tools/verify-sealed-blobs.py` | RESULT: PASS, exit 0 |
| T1 altered sealed deliverable in the clone | detected â€” `MODIFIED docs/D-01â€¦`, exit 1 |
| T2 rewritten sealed ledger line | detected â€” `sealed lines â€¦ are replace`, exit 1 |
| T3 forged index row with no JSONL twin | detected â€” `LEDGER TWINS INCONSISTENT`, exit 1 |
| T4 clone-local commit rewriting an immutable file | detected at blob level â€” `REWRITTEN docs/D-02â€¦`, exit 1 |
| T5 tampered sealed-manifest digest | detected â€” `MANIFEST-MISMATCH`, exit 1 |
| after restoring the clone | both verifiers PASS again, exit 0, clean tree at `f7e53c8` |

### L-022 â€” Cleanup, canonical identity recorded, terminal disposition A (PRESERVE-01)

Cleanup performed **only after** L-021 demonstrated remote recoverability and the
bundle's contents were confirmed recoverable (`6c148e7`, `f589990`, `da0657d` all
ancestors of `origin/main`; commit counts 11 = 11):

* removed `C:\Windows\Temp\opencode\storage-arch-01\latticedb-storage-arch-inv-01.bundle`
  (226,710 B, sha256 `a4028ff2â€¦`) and the verification clone `remote-clone-1`;
  the scratch root is empty;
* **retained** `<solo>\.tmp\storage-arch-01` (prior-session
  scratch, ~39 MB) â€” it is outside this evidence repository and its per-file
  redundancy against the remote could not be confirmed, so per the owner's rule it
  was not deleted; recorded here instead;
* **one canonical local working copy maintained**: the investigation directory on
  branch `main` tracking `origin/main`.

Canonical identity recorded in `RECOVERY.md`, `machine-readable/RECOVERY-POINT.json`
and `docs/PRESERVE-01-terminal-report.md`: URL
`https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git`,
sole branch `main`, private, clone-verified commit `f7e53c8â€¦` / tree `7007ea6câ€¦`,
sealed commit `f589990â€¦` / tree `d0e8733aâ€¦`, baseline `da0657dâ€¦`.

Source repositories verified untouched at closure: `LatticeDBSharp` @ `7b90961`,
`LatticeDBSharp-recovery-01` @ `40fc5b4`, upstream LatticeDB @ `ce4d672`, each with
a clean working tree.

**Terminal disposition: A â€” EVIDENCE PRESERVED; REMOTE RECOVERABILITY VERIFIED.**
All INV-01 obligations (O-1â€¦O-8), failure-class distinctions (FC-1â€¦FC-4, including
the no-arbitrary-rollback-detection limit), findings AR-01â€¦AR-12 and the open
identifiers F-S64W-01, R1-04, H1 remain exactly as recorded; none was closed by
consolidation. The commission stops here.


