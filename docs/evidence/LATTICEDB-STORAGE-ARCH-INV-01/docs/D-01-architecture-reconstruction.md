# D-01 â€” Native storage architecture reconstruction

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-01
**Scope:** LatticeDB native storage engine as shipped in LatticeDbSharp 0.3.0 (patched
v0.15.0) and as published upstream in v0.18.1.
**Method:** source reading only. No build, no modification, no execution of native code.

Revision pairs used throughout:

| Label | Revision | Location |
|---|---|---|
| **B15** | upstream `9800159e22e200f2b6888c7c6be1810adb695506` (tag v0.15.0) | `LatticeDBSharp/native/build/latticedb-v0.15.0` |
| **P15** | B15 + `native/patches/latticedb-v0.15.0-durable-recovery.patch` (sha256 `19cfd8b7â€¦`) | published LatticeDbSharp 0.3.0 |
| **U18** | `ce4d672ed3996931f2bd00c36238203502a7360c` (tag v0.18.1) | `<temp>\latticedbsharp-recovery-01\upstream` |

Line numbers are against the revision named in the same row. The checkout of B15 is
clean at `9800159`; P15 is a *disclosed overlay*, so every behaviour that differs is
labelled "patched" and the patch line range is given.

---

## 1. Persistent artefacts

| Artefact | Name | B15/P15 | U18 |
|---|---|---|---|
| Main database | `<path>` | yes | yes |
| Write-ahead log | `<path>-wal` | yes | yes |
| Double-write journal | `<path>-journal` | **absent** | yes (`"LTDJ"`, v1) |
| Lock file | â€” | **none** (OS lock on the database file itself) | same |

`U18 src/storage/page_manager.zig:167` builds the journal path; `journal.zig:1-16`
states its purpose; `journal.zig:36-38` gives the magic (`0x4C54444A`) and version.
B15/P15 has no `-journal` path anywhere in `src/storage` (grep: no match).

## 2. Main database file

**B15/P15.** `page_manager.zig` owns the file. The first 4096 bytes are the file
header (`FileHeader`, loaded at `page_manager.zig:178-184`); the rest is a paged
store of B+Tree nodes, node/edge records, symbol tables, label and property
indexes, vector segments and stream metadata. Page size is configurable (the
campaign used 4096). The file UUID in the header is the identity that binds the WAL
(`wal.zig:404-406` in B15, `wal.zig:497-500` in U18): a WAL whose UUID does not match
the database is refused (`UuidMismatch`).

**U18.** Same page store, plus the double-write journal. A flush copies the pages it
is about to write into `<path>-journal`, syncs the journal, and only then writes the
pages in place; a later open that finds a complete journal writes the same pages
again (`journal.zig:1-16`, `page_manager.zig:164-177`). The journal layout is a
4096-byte header (`magic`, `version`, `page_size`, `page_count`, `file_uuid`,
`table_checksum`, `header_checksum`), a table of `(page id, checksum)` pairs padded
to 4096, then the page images (`journal.zig:18-21,48-58`).

Architectural consequence: **U18 can guarantee that the database file is always a
whole image, before a flush or after it. P15 cannot** â€” P15 writes pages in place,
so a crash inside a multi-page flush leaves some pages of a B+Tree split new and
others old, and the logical WAL cannot repair that (`journal.zig:4-8` says exactly
this about the design it replaced).

## 3. Write-ahead log

### 3.1 Header â€” identical layout in all three revisions

`WalHeader`, 4096 bytes (`wal.zig:66-94` B15/P15, `wal.zig:76-104` U18):

| Offset | Size | Field | Meaning |
|---|---|---|---|
| 0 | 4 | `magic` | `WLOG` = `0x574C4F47` |
| 4 | 4 | `frame_size` | bytes per frame (4096 default; the database page size is used for new logs) |
| 8 | 8 | `frame_count` | number of frames written |
| 16 | 8 | `checkpoint_lsn` | LSN of the last checkpoint |
| 24 | 16 | `database_uuid` | must equal the database file UUID |
| 40 | 2 | `version` | WAL format version |
| 42 | 2 | `_reserved` | |
| 44 | 4048 | `_padding` | |
| 4092 | 4 | `checksum` | CRC32C over bytes 0â€¦4091 |

The header checksum covers the whole 4092-byte prefix, so `frame_count` and
`checkpoint_lsn` are protected together. `MIN_READABLE_WAL_VERSION` is 1 in both
revisions. U18 adds `WAL_FORMAT_VERSION = 3` (`wal.zig:32`) and
`EMPTY_LOG_VERSION = 2` (`wal.zig:38`): an empty log is written with version 2 so a
0.16.0 reader can still open a cleanly closed database; the header says 3 as soon
as a frame exists (`wal.zig:639`).

### 3.2 Frame header â€” 32 bytes

`WalFrameHeader` (`wal.zig:97-114` B15/P15, `wal.zig:107-138` U18):

| Offset | Size | Field | B15/P15 | U18 |
|---|---|---|---|---|
| 0 | 8 | `frame_number` | sequential frame number | same |
| 8 | 2 | `record_count` | records in the frame | same |
| 10 | 2 | `data_size` | bytes of record data | same |
| 16 | 8 | `prev_frame_lsn` | LSN of the last record of the previous frame | same |
| 24 | 4 | `checksum` | CRC32C of the **data only** | CRC32C of the **header (except the checksum field) and the data** (`wal.zig:153-159`) |
| 28 | 4 | `_reserved` | unused | **`synced_frames`** â€” how many frames had been synced when this frame was written |

The v3 checksum is `frameChecksum(header[0..24] ++ header[28..32] ++ data)`
(`wal.zig:153-159`). Because the header bytes are covered, a v3 frame cannot have
its `synced_frames` statement altered without invalidating it.

### 3.3 Record header and record types

`WalRecordHeader`, 32 bytes (`wal.zig:150-167` B15/P15, `wal.zig:209-226` U18):
`record_type` u8 @0, `flags` u8 @1, `payload_size` u16 @2, `txn_id` u64 @8,
`lsn` u64 @16, `prev_lsn` u64 @24.

Record types are identical in both revisions (`wal.zig:120-147`, `wal.zig:179-206`):

| Value | Type | Value | Type |
|---|---|---|---|
| 0x01 | `txn_begin` | 0x30 | `checkpoint_begin` |
| 0x02 | `txn_commit` | 0x31 | `checkpoint_end` |
| 0x03 | `txn_abort` | 0x40 | `savepoint` |
| 0x10 | `insert` | 0x41 | `savepoint_rollback` |
| 0x11 | `update` | 0x50 | `clr` |
| 0x12 | `delete` | 0x60 | `large_fragment` |
| 0x20 | `page_write` | | |

Payloads larger than one frame are split into `large_fragment` physical records
carrying a 28-byte fragment header (`wal.zig:33-34,191-200,212-240`); the iterator
reassembles them and validates fragment index, offset, count, type and logical
`prev_lsn` (`wal.zig:826-875` B15/P15, `wal.zig:1038-1093` U18).

**No revision validates the record-type discriminant.** The record header is decoded
with `std.mem.bytesAsValue` into an `enum(u8)` (`wal.zig:774-777` B15/P15;
`wal.zig:1116-1119` U18 for frames, `wal.zig:209-226` for the type). A byte that is
not a defined record type is undefined behaviour before the recovery switch is
reached. This is the mechanism behind the recorded process-terminating crash
(SC-003/U-2); the recovery switch itself is exhaustive over the enum
(B15/P15 `recovery.zig:290-352`, U18 `recovery.zig:306-368`) and ends with
`.large_fragment => unreachable`, which is reachable only if a fragment survives
reassembly, i.e. never in normal operation.

### 3.4 Frame assembly and write order

A record is appended to an in-memory frame buffer; when the next record would not
fit, the frame is flushed and a new one started (`wal.zig:507-515`). The flush order
is identical in both revisions and is decisive:

```
B15/P15 wal.zig:590-615          U18 wal.zig:766-794
  checksum = CRC32C(data)          synced_frames = durable_frames
  write frame at                    checksum = frameChecksum(header, data)
    WAL_HEADER_SIZE +               write frame at
    frame_count * frame_size          WAL_HEADER_SIZE + frame_count * frame_size
  frame_count += 1                 frame_count += 1
  writeHeader()  (4096 bytes)      writeHeader()  (4096 bytes)
```

Two structural facts follow, and both hold in P15 and U18:

1. **The header is always rewritten after the frame it counts.** A crash between the
   two writes leaves frames on disk that the header does not count.
2. **Neither write is individually synced.** The only barrier is `sync()`.

`sync()` (`wal.zig:618-628` B15/P15, `wal.zig:797-808` U18) flushes the pending
frame and calls `file.sync()`. U18 additionally maintains `durable_frames` and
exposes `flush()` (write without barrier) separately from `sync()`
(`wal.zig:810-821`).

## 4. Commit path and the acknowledgement boundary

**P15 (published baseline).** `TxnManager.commit` (`transaction/manager.zig:271-313`):
append `txn_commit` â†’ `wal.sync()` â†’ mark committed â†’ return. There is no
`sync_mode` concept in this revision and no `LATTICE_SYNC_MODE` anywhere in `src/`
(grep: no match). **Every acknowledged commit is therefore preceded by a WAL fsync.**
The acknowledgement boundary is real: after `commit` returns success, the commit
record is in a synced frame and the header counts it.

**U18.** `sync_on_commit` is bound to the effective sync mode
(`database.zig:1811`; `effectiveSyncMode()` at `database.zig:489-497` reads
`LATTICE_SYNC_MODE` when the option is unset and otherwise defaults to `.full`), and
the commit path consults it (`transaction/manager.zig:303`). With `.full` (the
default) the same barrier applies; with `.normal` the commit is acknowledged after
a flush, not a barrier, and the durability promise changes accordingly. The
campaign harness used the v4 open options (no `sync_mode` field) and set
`LATTICE_SYNC_MODE=full`, so every receipt in this investigation is a
**full-barrier** receipt (`harness/campaign.py:31,104`).

**Neither revision writes the data file as part of commit.** The database file is
updated only by checkpoint (or by recovery replay in P15/U18).

## 5. Checkpoint

`checkpoint.zig:99-176` (P15) is the same shape as U18's:

```
append checkpoint_begin  â†’ wal.sync()
flush pages (passive or full)
pm.sync()                                â† data file durable
append checkpoint_end (pages_flushed)
wal.setCheckpointLsn(end_lsn)            â† header rewritten
wal.sync()
if mode == .truncate: wal.truncateToEmpty()
```

`truncateToEmpty` (`wal.zig:652-667` B15/P15, `wal.zig:845-861` U18) resets
`frame_count` to 0 and `checkpoint_lsn` to 0, truncates the file to the header,
rewrites the header and syncs.

Properties:

- The data file is made durable **before** the log is retired: the ordering is safe
  against a crash between the two.
- The retirement is **not atomic**: the log is truncated in place, the header is
  rewritten in place, and there is no generation number, no rename, no second slot.
  A crash in the middle of `truncateToEmpty` leaves a header-only log whose
  `checkpoint_lsn` is 0 with the data file already containing the checkpointed
  state â€” safe for P15/U18, but only because the data was synced first.
- After retirement, `checkpoint_lsn = 0`, so recovery restarts from LSN 1 and
  replays the (empty) log.

## 6. Recovery

### 6.1 P15

`database.zig:1063-1082` â†’ `RecoveryManager.recover` (`recovery.zig:195-241`):

1. **Analysis pass** (`recovery.zig:244-354`): iterate the log from
   `max(checkpoint_lsn, 1)`; `txn_begin` opens a transaction, `txn_commit` marks it
   committed, `txn_abort` marks it aborted, `insert/update/delete/page_write` are
   collected into a redo list, checkpoint and savepoint records are informational,
   `clr` is ignored.
2. **Redo pass** (`recovery.zig:357-419`): only records of committed transactions are
   applied; `page_write` writes the page image, `insert/update/delete` call the
   logical redo helpers.
3. `pm.sync()` (`recovery.zig:235`).

**Error handling is weak in this revision.** The logical redo helpers are called as
`self.redoInsert(ctx, entry.payload) catch {};` (`recovery.zig:396`), and the same
for update and delete (`recovery.zig:403,410`): **a failing replay is swallowed and
still counted** (`stats.redo_operations += 1` at `recovery.zig:398`). A frame
checksum failure at the newest frame is treated as tail corruption
(`recovery.zig:257-272`): recovery stops and *succeeds*.

### 6.2 U18

Same two-pass shape, but strictly:

- Redo is assignment-semantics ("applied whether or not the image already holds the
  change", `recovery.zig:372-403`), so replay is idempotent.
- Every failure is fatal to the open: `try self.redoRecord(...)`
  (`recovery.zig:445`), `std.enums.fromInt(...) orelse return RecoveryError.InvalidRecord`
  (`recovery.zig:481`), and `.page_write => return RecoveryError.InvalidRecord`
  (`recovery.zig:451`) â€” no release has ever written a page image.
- A frame that does not classify is a `ChecksumMismatch`
  (`wal.zig:1123-1125`).

### 6.3 The decisive open-time scan

**P15 patched** (`findLogEnd`, patch lines 23-80 over `wal.zig:419-460`):

| Condition | Patched behaviour |
|---|---|
| read error | hard error `IoError` |
| short read, **not** the last declared frame | hard error `CorruptedFrame` |
| short read, **is** the last declared frame | **truncate the file at that frame, lower `frame_count`, rewrite and sync the header** â€” treated as a torn, unacknowledged tail |
| `frame_number != frame_num` | hard error `CorruptedFrame` |
| `data_size > frame data size` | hard error `CorruptedFrame` |
| frame checksum mismatch | hard error `ChecksumMismatch` |
| malformed record boundary | hard error `CorruptedFrame` |
| declared count lower than the frames present | **not detected at all** |

Unpatched B15 breaks (tolerates) instead of failing on the first four rows and on
the checksum row.

**U18** (`findLogEnd`, `wal.zig:563-606`, with `classifyFrame` at `wal.zig:162-173`):

| Condition | U18 behaviour |
|---|---|
| frame with `record_count == 0` or `data_size == 0` | invalid (a frame is only written with records) |
| `data_size` beyond the frame | invalid |
| v3 checksum fails, legacy checksum succeeds | `.legacy` â€” accepted |
| both checksums fail | invalid |
| first invalid frame, with v3 evidence and `first_bad < synced` | **corruption**: `damaged_frame` set, the open is refused later |
| first invalid frame, no v3 evidence, a valid frame follows | **corruption** (legacy rule) |
| first invalid frame otherwise | **unsynced tail**: truncate at it, lower `frame_count`, rewrite and sync the header |
| declared count lower than the frames present | **the bytes past the declared end are truncated away** (`wal.zig:528-531`) â€” the extra frames are destroyed, not reported |

`synced` is the maximum `synced_frames` statement among the frames that verify
(`wal.zig:580-583`). Because a frame stamps the number of frames synced *before it
was written* (`wal.zig:772`), frame *k* only ever proves that frames `0â€¦k-1` were
synced. The statement is a lower bound and never covers the frame carrying it, so
the newest synced frame is, by construction, indistinguishable from an unsynced
tail. This is the mechanism of SC-011 and is proved in D-03 and D-04.

**Open-time mutations in U18** (`wal.zig:502-542`): a torn header checksum makes the
engine take the frame count from the file length and rewrite the header
(`wal.zig:510-519,533`); bytes past the declared end are truncated
(`wal.zig:528-531`); the log is synced whenever it holds frames
(`wal.zig:539-541`).

## 7. Read-only opens

| | P15 | U18 |
|---|---|---|
| WAL opened | **only if `enable_wal and !read_only`** (`database.zig:997`) | always when WAL is enabled; a read-only open with pending WAL work opens a writable database over an in-memory `OverlayVfs` (`database.zig:1319-1380`, `storage/overlay_vfs.zig`) |
| WAL replayed | **never** | yes, in memory; the files underneath are not written |
| Files modified | database file only (never the WAL) | none in the read-only path (journal replay and WAL repairs stay in the overlay) |
| Journal applied | n/a | yes, inside the overlay |

The P15 consequence is SC-002: a read-only open is **not** a recovery audit path; it
shows the data file as of the last checkpoint and nothing else.

## 8. Locking and concurrency

`page_manager.zig:118-124` (P15; the same file in U18): an OS advisory lock on the
**database file itself**, taken before any byte is read â€” shared for readers,
exclusive for writers. The comment states the rationale: a reader in another process
cannot see the writer's buffered pages or its log, so it would read a stale file
that a checkpoint may be rewriting underneath it. Consequences:

- A second open while a writer holds the file is refused with `DatabaseLocked`
  (the `-16` code observed in every campaign).
- Readers do not block readers.
- With `lock = false` the engine accepts concurrent access, which is exactly the
  configuration that historical strict-mode qualification rejected (SC-012).
- The lock is released when the handle is closed or the process dies; there is no
  lock file and therefore no lock-file state to preserve.

## 9. Windows / POSIX differences

- Locking: `compat.zig:244,345-358` wraps `std.Io.File.Lock` (new I/O) or
  `std.fs.File.Lock`; on Windows this is `LockFileEx`, on POSIX `flock`. Both are
  advisory and both are released by process exit.
- Sync: `file.sync()` maps to `FlushFileBuffers` on Windows and `fsync` on POSIX.
  The engine does not fsync the *directory* after creating or renaming a file, so
  on POSIX the creation of `<path>-wal` and `<path>-journal` is not itself durable
  against a power cut.
- The journal is the only rename-free, slot-free mechanism in the design; nothing
  in either revision renames a file.

## 10. Structural summary

| Property | P15 | U18 |
|---|---|---|
| Commit barrier | WAL fsync before success (no mode) | WAL fsync before success in `.full` mode (default) |
| Data file atomicity across a multi-page flush | **none** (in-place writes) | double-write journal; the file is always a whole image |
| WAL format | v2, data-only frame checksum | v3, header+data checksum, `synced_frames` evidence |
| Newest-durable-boundary proof | **none** | **none** (the evidence is a lower bound that excludes the newest frame) |
| Header count authority | authoritative for the scan; not protected against lowering | advisory in effect; bytes past it are truncated away |
| Detection of a mid-log checksum failure | hard error at WAL open | hard error at WAL open (refusal) |
| Detection of damage to the newest frame | **silently trimmed** | **silently trimmed** |
| Read-only open | no WAL, no replay | WAL replayed in memory over an overlay |
| Redo strictness | errors swallowed (`catch {}`) | any failure refuses the open |
| WAL retirement | in-place truncation | in-place truncation |
| Atomic switch-over | none | none (journal mitigates page-level tearing only) |

The last row is the architectural gap this commission exists to characterise: the
engine has no atomic, generation-based switch between "old log" and "new log", and
no positive proof of which prefix of the log was durable at the moment of an
acknowledgement.
