# D-04 â€” WAL and checkpoint crash-point matrix

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-04
**Method:** each row is a distinct point in the engine's own write sequence, taken
from the source order established in D-01 Â§3.4, Â§4, Â§5, Â§6.3. The "expected" column
is what the durability contract of D-03 requires; the "observed" column is either a
receipt from E-NEW-A (this commission) or an inherited receipt, each marked.

Receipt sources: **[N]** = E-NEW-A, this commission, `experiments/e-new-a-results.json`;
**[P]** = inherited prior campaign (`logs/windows-0181.txt`, `logs/windows-030.txt`);
**[S]** = source deduction only (no receipt).

## 1. Write sequence being interrupted

```
W1  append txn_commit to the in-memory frame buffer
W2  flushCurrentFrame: checksum the frame data
W3  write the frame bytes at WAL_HEADER_SIZE + frame_count*frame_size
W4  frame_count += 1
W5  writeHeader(): recompute the header CRC32C and write 4096 bytes at offset 0
W6  file.sync()                      â† the barrier
W7  commit returns success           â† the acknowledgement
```

Checkpoint adds, after W7 of the last commit:

```
C1  append checkpoint_begin ; wal.sync()
C2  copy the pages to be flushed into <path>-journal ; journal.sync()   [U18 only]
C3  write the pages into the database file in place
C4  pm.sync()                        â† the data file is durable
C5  append checkpoint_end ; setCheckpointLsn ; wal.sync()
C6  truncateToEmpty(): frame_count=0, checkpoint_lsn=0, truncate to 4096, writeHeader, sync
```

## 2. Crash-point matrix â€” interruption before the acknowledgement

No receipt is possible for these points (the client never received an
acknowledgement); the requirement is that recovery must not invent a transaction
that was not acknowledged, and must not lose one that was.

| Crash point | Bytes on the device | P15 next open | U18 next open | Verdict |
|---|---|---|---|---|
| after W1 | nothing on disk | nothing replayed | nothing replayed | correct |
| after W2 | nothing on disk | nothing replayed | nothing replayed | correct |
| after W3 | frame bytes present, header still counts `n` | header count bounds the scan â†’ frame ignored | `frame_count` recomputed from file length only if the header checksum is torn; otherwise the extra frame is truncated away (`wal.zig:528-531`) â†’ ignored | correct (no invented transaction) |
| after W4 | frame present, header counts `n+1` | header checksum torn â†’ **P15 patched: hard error** (`WalError.ChecksumMismatch` at WAL open) | header checksum torn â†’ count taken from file length, header rewritten, frame replayed â†’ **the transaction appears although it was never acknowledged** | **U18: transaction may appear that was never acknowledged** â€” acceptable only because the client never received an acknowledgement (the contract's "may include a complete issued transaction whose reply was interrupted", S-02) |
| after W5 | frame present, header counts `n+1`, header checksum valid | frame replayed â†’ the unacknowledged transaction appears | same | as above |
| during W6 (torn frame, valid header count) | frame torn, header counts `n+1` | patched: checksum mismatch â†’ **hard error, open refused** | `classifyFrame` â†’ invalid; `first_bad = n`, `synced â‰¤ n` â†’ **unsynced tail, trimmed**, open succeeds without the transaction | **divergence:** P15 refuses, U18 trims. U18's behaviour is correct for an unacknowledged tail |
| after W6, before W7 | frame synced, transaction never acknowledged | transaction present after reopen | transaction present after reopen | acceptable (issued but not acknowledged) |

## 3. Crash-point matrix â€” interruption after the acknowledgement

This is the class that matters: the client holds a receipt. D-03 P-2 and P-3 apply.

| Fault applied after W7 | P15 result | U18 result | Verdict against the contract |
|---|---|---|---|
| **F-D1** final frame cut mid-frame (`half`) | patched open trims the frame and lowers the count â†’ acknowledged transaction **absent**, open succeeds | `first_bad = last`, `synced â‰¤ last` â†’ unsynced-tail trim â†’ acknowledged transaction **absent**, open succeeds | **FAIL** on both (E-NEW-A `single half rw` â†’ rows `[10]` of `[10,21]`) |
| **F-D2** final frame removed at a boundary (`frame`) | same as F-D1 | same as F-D1 | **FAIL** (E-NEW-A `single frame rw` â†’ `[10]`) |
| **F-D3** header count lowered, header checksum recomputed (`count`) | count bounds the scan â†’ acknowledged transaction **absent**, open succeeds | surplus bytes are **truncated away** â†’ acknowledged transaction **absent**, open succeeds, evidence destroyed | **FAIL** (E-NEW-A `single count rw` â†’ `[10]`) |
| **F-D4** WAL file removed (`absent`) | no log â†’ only the checkpointed data is visible â†’ acknowledged transaction **absent** | same | **FAIL** (E-NEW-A `single absent rw` â†’ `[10]`) |
| **F-D5** one bit flipped in the **first** frame (`checksum`) | patched: hard error at WAL open â†’ **refusal `-3`** | multi-frame log: valid frames follow the bad one â†’ **refusal `-3`**; one-frame log: no v3 evidence and no valid frame after â†’ **trim, open succeeds, transaction absent** | P15 correct; **U18 fails in the one-frame case** (E-NEW-A `single checksum rw` â†’ open 0, rows `[10]`) |
| **F-D6** middle frame damaged (multi-frame log) | refusal `-3` (checksum mismatch) | refusal `-3` (`first_bad < synced`) | correct on both (E-NEW-A `multi checksum rw` â†’ `-3`) |
| **F-D7** frame reordered / duplicated / removed in the middle | P15: frame_number mismatch is a hard error (patch lines 47-49) | U18: accepted â€” the scan is by offset, and `frame_number` is not checked in `findLogEnd` | U18 inherits the prior SC-009/U-1 result; **not re-tested in this commission** |
| **F-D8** unknown record type, valid frame checksum | process terminates | process terminates | **FAIL** on both (SC-003/U-2); source: no discriminant validation |
| **F-D9** whole family replaced by an older consistent copy | undetectable | undetectable | out of contract by construction (F-E, SC-017) |

## 4. Checkpoint crash-point matrix

| Crash point | P15 | U18 | Verdict |
|---|---|---|---|
| after C1 (checkpoint_begin synced) | recovery sees the marker, ignores it | same | harmless |
| during C2 (journal being written) | n/a â€” no journal | the journal fails its checksum and is ignored; the database file was not touched (`journal.zig:12-15`) | correct |
| during C3 (pages written in place) | the file may be a **mixture** of old and new pages; the logical WAL cannot repair a split B+Tree (`journal.zig:4-8`) | the journal is complete and synced, so the next open writes the same pages again | **P15: the data file may be torn**; U18 correct |
| after C4 (data durable), before C5 | recovery replays the log from `checkpoint_lsn`; the log still holds every frame â†’ replay is idempotent in U18, best-effort in P15 | same | acceptable, but P15's redo swallows failures (`recovery.zig:396`) |
| after C5, before C6 | the log is intact and the data is durable; recovery replays nothing new | same | correct |
| during C6 (in-place truncation) | the log is truncated to the header and the header rewritten; the data was already durable, so the state is consistent; but there is no generation and no atomic switch | same | consistent, but **not atomic** â€” a crash between the truncate and the header write leaves a header-only log whose count is stale; U18's open recomputes the count from the file length (`wal.zig:510-519`) and repairs it | consistent in practice; the missing generation is what makes F-D3 undetectable |

## 5. What the matrix shows

1. **The acknowledgement boundary is a single fsync of a region that also carries
   the payload** (`W3`â€“`W6`). Everything the engine would need to tell "torn tail"
   from "acknowledged and then damaged" must be written *after* or *beside* that
   region. Nothing in the current format is.
2. **Both engines choose the same answer when the evidence is missing**: treat the
   newest frame as if it were never acknowledged. P15 does it by patching the
   short-read case; U18 does it by the synced-prefix rule, whose statement
   deliberately excludes the newest frame. Different code, same contract failure.
3. **The two engines differ exactly where the evidence exists.** U18 refuses a
   mid-log failure (`-3`) where P15 also refuses, and U18 *stops refusing* in the
   one-frame case where P15 still refuses. Detection in U18 is therefore
   **history-dependent**: the same bit flip is fatal in a multi-frame log and silent
   in a one-frame log (E-NEW-A `multi checksum` vs `single checksum`). This is a
   property of the rule, not of the fixture.
4. **A writable open is destructive by construction** in both revisions: it trims,
   truncates, checkpoints and rewrites. Any workflow that must preserve evidence
   has to copy the family first (the campaign's `shutil.copytree` discipline).

## 6. Required matrix rows that this commission could not execute

| Row | Why not | Effect on confidence |
|---|---|---|
| Device-level power loss (F-B/F-C) | no controlled power-cut facility; no bare-metal execution (inherited SC-014) | the F-A/F-B/F-C claims rest on the barrier ordering in the source and on inherited crash-test results, not on receipts produced here |
| Physical media damage (sector loss, reallocated sectors) | not reproducible on the available storage | the F-D conclusions are byte-level; a device that loses a synced sector is the same class as F-D1 and would be equally silent |
| Multi-writer concurrency beyond the file lock | the engine's lock excludes it by design | F-F is settled by the lock, not by testing |
| Large records crossing frame boundaries (`large_fragment`) | the campaign used a 12 KB value, which does cross a 4096-byte frame | the fragment reassembly path is read but not exercised here |

## 7. Closure criterion for the matrix

The matrix is closed for this commission when every row marked **FAIL** in Â§3 has a
receipt in either the "complete acknowledged history" or the "typed refusal"
column, on both P15 and U18, with the family preserved in the refusal case. Today
**9 of 9** integrity rows fail on at least one of the two revisions.
