# D-REF-07 â€” Commit and acknowledgement semantics

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-07
**Basis:** D-REF-05 Â§5â€“Â§6, D-REF-06 Â§5.1.

## 1. Refined commit protocol (per transaction)

```
1. Frame creation (volatile)
   - Build txn_commit frame in memory

2. Frame write to WAL (buffered)
   - Append frame to P-wal
   - wal_frame_count += 1 (advisory)
   - Update WAL header CRC

3. Barrier B1: WAL fsync
   - fsync(P-wal) returns
   - Durable: frame on media, header updated
   - Transaction state: COMMITTED (in log), NOT acknowledged

4. Evidence record creation (volatile)
   - Build evidence record:
     { type=COMMIT, acknowledged=0, generation=wal_gen,
       frame_number=wal_frame_count, lsn, txn_id,
       prev_digest=last_record_crc }
   - Compute record_crc

5. Evidence record write (buffered)
   - Append to P-wal.evidence
   - ev_record_count += 1
   - Update evidence header CRC

6. Barrier B2: Evidence fsync (provisional)
   - fsync(P-wal.evidence) returns
   - Durable: evidence record with acknowledged=0
   - Transaction state: EVIDENCED_PROVISIONAL

7. Acknowledgement mark (in-place update)
   - Update same evidence record: acknowledged := 1
   - Recompute record_crc
   - Update evidence header CRC

8. Barrier B3: Evidence fsync (acknowledged)
   - fsync(P-wal.evidence) returns
   - Durable: evidence record with acknowledged=1
   - Transaction state: ACKNOWLEDGED

9. Return DURABLE_SUCCESS to caller
```

## 2. Linearization points

| Transaction state | Durable after | Caller observes |
|---|---|---|
| Uncommitted | â€” | â€” |
| Committed (in log) | B1 | No |
| Evidenced provisional | B2 | No |
| **Acknowledged** | **B3** | **DURABLE_SUCCESS at step 9** |

The linearization point for DURABLE_SUCCESS is **barrier B3** (evidence fsync
with `acknowledged=1`). This is a durable state change â€” the evidence record's
`acknowledged` bit is 1 on media.

## 3. Tri-state outcomes (O-6, refined)

| Outcome | Durable state | Caller receipt | Recovery behavior |
|---|---|---|---|
| **DURABLE_SUCCESS** | B1, B2, B3 all succeeded | Success returned | Transaction included in boundary (acknowledged=1) |
| **KNOWN_FAILURE** | Failure before step 3 (or B1 known failed) | Error/exception | Transaction NOT in boundary (no evidence record) |
| **UNKNOWN** | B1 succeeded; B2/B3 outcome unknown (exception between) | Exception/error; writer poisoned | Recovery MAY include if B2 succeeded (provisional record exists) but MUST NOT count as acknowledged (acknowledged=0). Caller MUST query-by-token on fresh inspection (S-01). |

**Writer poisoning:** After UNKNOWN, the writer handle is poisoned. No further
commits accepted until a fresh authoritative inspection runs the pure `Recovery`
function and the caller learns the true outcome.

## 4. Crash semantics

| Crash point | Durable state | Recovery boundary | Acknowledged? |
|---|---|---|---|
| Before B1 | No frame, no evidence | Unchanged | No |
| After B1, before B2 | Frame in WAL, no evidence | Unchanged | No (committed, not acknowledged) |
| After B2, before B3 | Frame + evidence(ack=0) | Unchanged (ack=0 not counted) | No (provisional) |
| After B3, before step 9 | Frame + evidence(ack=1) | **Advanced** (ack=1 counted) | **Yes** (but caller may not have received success) |
| After step 9 | Same as B3 | Advanced | Yes |

**Critical case:** Crash after B3, before step 9. Recovery includes the
transaction (ack=1), but caller never received DURABLE_SUCCESS. This is the
"reply interrupted" case from S-02 â€” recovery may include it, and the caller
will learn the outcome via query-by-token on reopen.

## 5. Batching option (MAY)

Multiple commits MAY be batched into a single evidence record:
- One evidence record per batch, `acknowledged=1` written in single B3
- All transactions in batch share the same acknowledgement fate
- Contract MUST report batch granularity in verdict; coarseness never hidden

Trade-off: fewer fsyncs, coarser boundary, higher latency variance.

## 6. Cost model

| Resource | Per commit (unbatched) | Per commit (batched, size N) |
|---|---|---|
| WAL fsyncs | 1 | 1 |
| Evidence fsyncs | 2 (B2 + B3) | 2 / N |
| Evidence bytes | 96 | 96 / N |
| WAL bytes | â‰¤ 4096 | â‰¤ 4096 |

Total: **3 fsyncs + ~96B evidence per commit** (unbatched).