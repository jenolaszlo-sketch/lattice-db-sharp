# D-12 â€” Performance and implementation impact assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-12
**Basis:** real layout constants from read-only inspection of upstream v0.18.1
(`FRAME_SIZE=4096`, 32-byte `WalFrameHeader`, 4096-byte `WalHeader` block,
page size 4096); SC-016â€¦SC-019 (FULL cost); D-09 Â§5.

## 1. Per-commit cost (v4, unbatched)

| Resource | v3 today | v4 (this design) | Delta |
|---|---|---|---|
| Bytes appended per commit | â‰¤ 4096 (one frame) | â‰¤ 4096 + 96 (evidence record) | +96 B (+2.3%) |
| fsyncs per commit | 1 (WAL) | 2 (WAL + evidence) | +1 |
| Write amplification vs payload | ~1Ã— frame | ~1Ã— frame + 96 B | negligible |
| Header rewrites per commit | 1 (frame_count) | 1 (advisory) | unchanged |
| Full-image writes | 0 | 0 | unchanged (contrast FULL: ~1 GiB per 1 KiB update, SC-018) |

## 2. Recovery cost

- Scan is bounded by B.frame_number, not file length: O(B) frames, each one
  CRC32C over â‰¤ 4096 B + chain check. Same order as today.
- Evidence file is tiny (96 B/record); its header + chain check is O(records)
  with early exit on the newest valid record.
- Checkpoint/compaction: one generation switch (data image + new header +
  genesis evidence + 2â€“3 fsyncs), amortized; old log retired after reader
  release (S-08). No in-place truncation of a live log (AR-10).

## 3. Storage footprint

- +1 member (`P-wal.evidence`), ~4 KiB block-aligned header + 96 B per
  acknowledged commit; e.g. 1M commits â‰ˆ 96 MB of evidence records
  (compactable by generation switch at checkpoint, like the WAL itself).
- No change to data file, B+Tree, or page layout (D-06 Â§8).

## 4. Implementation impact (native, upstream-owned)

| Area | Change | Complexity |
|---|---|---|
| `wal.zig` header | format v4; `frame_count` marked advisory; generation field semantics | low |
| new evidence module | append/validate 96-byte records, chain CRC, header | low (mirrors existing header code) |
| commit path | +1 append +1 fsync after WAL fsync (D-09 Â§1) | low |
| open/recovery path | two-domain boundary resolution + verdicts; overlay read-only validation | medium (the bulk of the work) |
| checkpoint | generation switch instead of in-place retirement | medium |
| error mapping | `-20â€¦-25` typed errors incl. unknown-record-type (fixes AR-09/SC-003 crash) | low |
| lock/admission | unchanged (S-09) | none |

No changes to query, graph, transaction semantics, page store, or B+Tree.

## 5. Operational burden

- Backup/copy/restore runbooks MUST include `P-wal.evidence` (D-11 Â§5);
  missing-member restores now *refuse* by design (fail-closed) instead of
  silently losing history.
- One extra fsync per commit: the dominant throughput cost; the batched
  variant (D-09 Â§4) trades boundary granularity for throughput and MUST be
  reported, not hidden.
- Monitoring should alert on `-21 UNKNOWN_BOUNDARY` (domain disagreement),
  which operationally means a partial backup/restore.

## 6. Testability impact

Byte-level fault injection fully covers the verdict logic (D-13): every
D-08 Â§3 trace is a deterministic file mutation + open. Device-level power-loss
testing (Q-DEV) remains the only non-automatable class â€” never run on this
estate (SC-014) â€” and is an implementation prerequisite, not a design blocker.
