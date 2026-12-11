# D-06 â€” Recommended native storage architecture

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-06
**Selection:** ALT-2 of D-04 â€” upstream-owned, native, **two-domain boundary
evidence** extension of the existing WAL. Nothing here is implemented; this is a
design. On-disk size constants are grounded in the read-only inspection of
upstream v0.18.1 (`wal.zig`: `FRAME_SIZE=4096`, 4096-byte `WalHeader` block,
32-byte `WalFrameHeader`, WAL format v3; page size 4096).

## 1. Store family (entities)

A **store** is a UUID-bound *family* of files at one path `P`:

| Member | File | Role |
|---|---|---|
| Data file | `P` | B+Tree page store (page size 4096), header block 0 carries format version, UUID, page count |
| WAL | `P-wal` | append-only frame log; 4096-byte header block (`WalHeader`: magic, format version, UUID, frame size, frame count â€” **advisory only**, header CRC32C) + N frames of 4096 bytes (32-byte `WalFrameHeader` + payload) with per-frame CRC and cumulative chain |
| Boundary evidence | `P-wal.evidence` | **new (WAL v4)**: small append-only file of fixed-size evidence records; names the newest durable committed boundary |
| Journal | `P-journal` | existing double-write journal protecting data-file flush (AR-08); unchanged role |

Relationships: exactly one WAL and at most one evidence file per data file; all
members carry the store UUID; the family is the unit of backup, copy, restore
and rollback (FC-3/FC-4 are defined over the family).

## 2. WAL lifecycle (unchanged payload, new evidence)

Frame format is unchanged (v3 frames remain readable); the **format version
bump to v4 changes only the header's meaning of `frame_count` (advisory) and the
addition of the evidence file**. Append, frame CRC, cumulative chain: as today.

## 3. Two-domain commit evidence (the core mechanism)

Commitment evidence is split across **two independently checksummed units**:

- **Domain A â€” the payload domain**: the WAL frames themselves (`P-wal`),
  carrying the transaction records.
- **Domain B â€” the evidence domain**: `P-wal.evidence`, a separate file with its
  own header (magic, format version 4, store UUID, evidence-record size, count,
  CRC32C) and a sequence of fixed-size (96-byte) **evidence records**:

```
evidence_record := {
  record_type   : u8   = 0xEV_COMMIT
  reserved      : u8[3]
  generation    : u32          -- WAL incarnation this record vouches for
  frame_number  : u32          -- the frame carrying the newest durable commit
  lsn           : u64          -- log sequence number of that commit
  txn_id        : u64
  prev_digest   : u32          -- CRC32C of the previous evidence record (chain)
  record_crc    : u32          -- CRC32C over all preceding fields
}
```

The **committed boundary** B is the newest valid evidence record whose
`generation` equals the WAL header's generation. Because domain B is a separate
unit, a torn write to the WAL cannot destroy the evidence that names its
frames (CE-3/CE-4), and removal of either member is *detectable* as a
disagreement, never as a shorter history.

## 4. Frame validity (integrity, not completeness)

Per frame: size bound (`FRAME_SIZE â‰¤ frame_size â‰¤ 65535`), record discriminant
validated (unknown type â†’ `InvalidRecord`, never a crash â€” AR-09/SC-003),
per-frame CRC32C, cumulative chain CRC over all prior frames. The declared
`frame_count` is **advisory**: the scan bound is B's `frame_number`, surplus
bytes beyond it are reported, never deleted (AR-03).

## 5. Read-only inspection (non-mutating by construction)

All validation reads members through a **read-only overlay**: files are opened
O_RDONLY, mapped or buffered in memory; no member is ever opened writable, no
lock file is updated, no temp file is created, no mtime changes (O-3/AR-05,
S-05). Inspection returns a **pinned logical snapshot** (data file + frames
`[0, B]`) plus a verdict (D-10 Â§5). The overlay is the only path used before
authorization (S-07).

## 6. Generation switch (checkpoint / truncation / compaction)

Retirement of a WAL generation is a **switch, never an in-place truncation**
(AR-10):

1. checkpoint writes a new data-file image covering all commits `â‰¤ B`;
2. fsync data file + directory;
3. write new WAL header with `generation+1`, `frame_count=0`, new UUID-checked
   header CRC; fsync;
4. publish the switch by an atomic rename of a marker or by the evidence file's
   next record carrying `generation+1` (both domains updated in order:
   payload first, evidence second);
5. old frames are retired only after the new generation is durable and all
   readers of the old generation have released (S-08); stale old-generation
   files left by a crash are detected by generation mismatch and ignored or
   refused per D-10.

Compaction/truncation is the same mechanism at smaller granularity: never
rewrite a live log; only switch generations.

## 7. Admission and ownership

One cooperative owner per local store; one writer; shared readers with tracked
lifetimes; exclusive promotion (S-09). The advisory lock on `P.lock` is a
cooperation protocol (E5), not a security boundary. Read-only opens take a
shared lock; writable recovery takes it exclusively; authorization consumes
the same live single-use ownership object that produced the inspection view
(S-07) â€” no lock gap, no path-only reopen.

## 8. Non-goals (unchanged from INV-01 D-09 Â§3.5)

No FC-4 whole-family rollback detection (needs external anchor, ALT-6, D-14
R-EXT); no restoration of arbitrarily deleted bytes; no change to query,
graph, transaction or B+Tree semantics â€” only the log's *evidence*, not its
content.
