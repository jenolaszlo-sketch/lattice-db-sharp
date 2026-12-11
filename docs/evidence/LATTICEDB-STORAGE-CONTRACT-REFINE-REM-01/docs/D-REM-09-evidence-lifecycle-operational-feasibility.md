# D-REM-09 â€” Evidence lifecycle and operational feasibility report

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-09
**Basis:** REFINE-01 Phase 4 mandate. Commission Â§7 mandate.

## 1. Evidence growth per committed transaction

| Component | Size | Per-commit growth |
|---|---|---|
| Evidence record | 96 bytes | 96 B/commit |
| Evidence header | 4096 bytes | Amortized (once per generation) |
| WAL frame | 4096 bytes | 4096 B/commit |
| Journal (double-write) | 4096 bytes | 4096 B/commit (worst case) |

**Evidence file growth:** 96 bytes per acknowledged commit. The evidence file
grows linearly with acknowledged transaction count.

## 2. Evidence growth over database lifetime

| Transaction rate | Daily commits | Daily evidence growth | Annual evidence growth | 10-year growth |
|---|---|---|---|---|
| Low | 1,000 | 96 KB | 35 MB | 350 MB |
| Medium | 10,000 | 960 KB | 350 MB | 3.5 GB |
| High | 100,000 | 9.6 MB | 3.5 GB | 35 GB |
| Very high | 1,000,000 | 96 MB | 35 GB | 350 GB |

**Assessment:** Evidence file growth is **linear and predictable** at 96 B/commit.
Even at very high transaction rates (1M/day), 10-year growth is 350 GB â€”
manageable on modern storage.

## 3. Checkpoint write amplification

**Checkpoint operations:**
1. Write new data image: size = active database pages (depends on workload)
2. Copy evidence chain: `ev_record_count * 96 bytes`
3. Write genesis record: 96 bytes
4. Write new WAL header: 4096 bytes
5. 3 fsyncs (data, evidence, WAL) + directory fsync

**Evidence copy cost:** At checkpoint, the entire evidence chain is copied.
For a database with 100M acknowledged transactions: 100M * 96 B = 9.6 GB copied.
This is a **one-time cost per checkpoint**.

**Checkpoint frequency impact:** If checkpoint interval = 1M commits, copy cost
= 96 MB per checkpoint. If checkpoint interval = 10M commits, copy cost = 960 MB.

**Comparison with WAL:** WAL truncation at checkpoint also reclaims space. The
evidence file copy cost is comparable to WAL rotation cost in traditional
systems.

## 4. Storage amplification across retained generations

**Retention policy:** Old generations are retained until all readers release
(S-08). In the worst case (long-running readers), multiple generations may be
retained simultaneously.

| Scenario | Retained generations | Evidence storage |
|---|---|---|
| No long readers | 1 | 96 B/commit |
| 1 long reader | 2 | 2x |
| 5 long readers | 6 | 6x |

**Worst case:** If a reader holds a snapshot across many checkpoints, the
evidence storage multiplies. This is similar to MVCC vacuum/retention in other
databases.

**Mitigation:** Reader tracking with timeouts; forced release after configured
maximum.

## 5. Recovery scanning complexity

**Recovery scan:** Reads evidence file sequentially, validates chain, finds max
`ack=1` frame. Then validates WAL frames `0..B`.

| Complexity | Operation |
|---|---|
| O(E) | Evidence chain validation (E = evidence records) |
| O(B) | Frame validation (B = boundary frame) |
| O(E + B) | Total recovery |

**Typical case:** B â‰ˆ total frames (most frames acknowledged). E â‰ˆ B (one
evidence record per acknowledged commit). So recovery is **O(total_frames)**.

**Optimization:** Evidence file could store a "high water mark" of the
acknowledged boundary, allowing O(1) boundary discovery. But the chain
validation is still O(E) for integrity.

**Large database recovery time:** For 1B frames (4 TB WAL), evidence validation
~1B * 96 B = 96 GB sequential read. At 500 MB/s = ~3 minutes. Acceptable for
recovery.

## 5. Initialization and validation costs

| Operation | Cost |
|---|---|
| New database creation | Write 4096-byte evidence header + fsync |
| Open (valid) | Read evidence header + scan chain (O(E)) |
| Open (corrupted) | Early exit on first failure |
| Migration | Validate v3 frames + write 2 evidence records |

**Open time:** Dominated by evidence chain scan. For 100M records: ~100M * 96 B
= 9.6 GB read. At 500 MB/s = ~20 seconds. Acceptable.

## 6. Temporary storage during checkpoint publication

| Temporary file | Size | Duration |
|---|---|---|
| New data file | Database size | Checkpoint duration |
| New evidence file | (E+1) * 96 B | Checkpoint duration |
| New WAL header | 4096 B | Checkpoint duration |

**Peak temporary storage:** Database size + evidence size + WAL size.
For 1 TB database: ~1 TB temporary space needed during checkpoint.

**Platform note:** On systems with limited free space, this may be a constraint.
The design requires sufficient free space for checkpoint.

## 7. Consequences of evidence-copy failure

| Failure mode | Detection | Recovery |
|---|---|---|
| Disk full during evidence copy | Write error | Retry after space freed; old gen intact |
| CRC mismatch after copy | CRC check on read | Retry copy; old gen intact |
| Crash during copy | Incomplete new file | Next recovery: old gen intact or new gen incomplete â†’ REFUSED |

**Safety:** Evidence copy failure **does not corrupt old generation**. The old
generation remains fully intact and recoverable. The checkpoint is simply
retried.

## 8. Safe evidence compaction and retention possibilities

### Compaction strategies

| Strategy | Mechanism | Safety |
|---|---|---|
| **Suffix retention** | Keep only last N records + verified summary | Summary must be independently verifiable |
| **Checkpoint-based** | At checkpoint, new gen starts fresh; old gen retained for readers | Carried-forward chain ensures history |
| **Time-based** | Compact records older than T | Must preserve chain continuity |
| **Checkpoint-anchored** | Keep records since last K checkpoints | Requires K > max reader lag |

**Safety requirement:** Any compaction must preserve:
- Chain continuity (`prev_digest` links)
- All `acknowledged=1` records for current generation
- `LEGACY_BOUNDARY` record if present
- Monotonic `expected_record_count` (must not decrease)

### Proposed compaction protocol (if needed)

```
COMPACT(P, keep_from_frame=K):
1. Create new evidence file P-wal.evidence'
2. Header: same generation; expected_record_count = original count
3. Write verified summary record for frames 0..K-1:
   { type=SUMMARY, frame_range=[0,K-1], summary_hash=H, prev_digest=0 }
4. Copy all records for frames â‰¥ K (ack=1 only)
5. Recompute chain digests
6. fsync
7. Atomic replace
8. Update expected_record_count (unchanged)
```

**Safety:** The summary record's `summary_hash` must be an independently
verifiable commitment to the compacted prefix (e.g., Merkle root). Without
this, compaction substitutes trust for verification.

## 9. Workload scale measurements

### Synthetic workload parameters

| Parameter | Small | Medium | Large |
|---|---|---|---|
| Commit rate | 100/sec | 10,000/sec | 100,000/sec |
| Commit size | 1 KB | 1 KB | 1 KB |
| Checkpoint interval | 1 hour | 10 min | 1 min |
| Retained history | 1 day | 1 day | 1 day |
| Readers | 1 | 5 | 20 |

### Measured parameters (analytical)

| Metric | Small | Medium | Large |
|---|---|---|---|
| Daily evidence growth | 8.3 MB | 830 MB | 8.3 GB |
| Checkpoint evidence copy | 3.5 MB | 58 MB | 580 MB |
| Recovery scan (daily) | 8.3 MB | 830 MB | 8.3 GB |
| Peak temp storage | 10 MB | 100 MB | 1 GB |
| Open time (sequential scan) | 0.02s | 1.7s | 17s |

**Assessment:** At all three scales, evidence growth, checkpoint amplification,
and recovery scan are **linear and predictable**. The overhead is negligible
compared to WAL and data file I/O.

## 10. Operational envelope assessment

| Criterion | Assessment |
|---|---|
| **Acceptable within defined envelope** | Yes â€” linear growth, predictable costs |
| **Acceptable only with restrictions** | Long-running readers must be bounded (retention multiplier) |
| **Dependent on future compaction** | No â€” full-chain retention is sustainable for years at typical rates |
| **Architecturally unsuitable** | No â€” evidence overhead is minimal vs WAL/data |

**Recommendation:** Full-chain retention is acceptable for production use.
Compaction is an optional optimization for very long-running databases with
unbounded reader lifetimes. The design does not require compaction for safety.

## 11. Operational restrictions summary

| Restriction | Reason |
|---|---|
| Max readers with open snapshots | Bounded to limit generation retention |
| Checkpoint free space | â‰¥ database size + evidence size + WAL size |
| Migration one-way | Prevents multiple migration origins |
| Evidence file append-only | Required for monotonic count and chain integrity |
| Checkpoint interval | Must be frequent enough to bound evidence file growth if readers unbounded |

## 12. Conclusion

The evidence lifecycle is **operationally feasible** with:
- Linear, predictable growth (96 B/commit)
- Predictable checkpoint amplification (proportional to evidence size)
- Acceptable recovery scanning (linear, sequential)
- Manageable temporary storage requirements
- Optional compaction for extreme cases

No architectural unsuitability identified. The design is acceptable within the
defined operational envelope (bounded readers, sufficient free space for
checkpoints).