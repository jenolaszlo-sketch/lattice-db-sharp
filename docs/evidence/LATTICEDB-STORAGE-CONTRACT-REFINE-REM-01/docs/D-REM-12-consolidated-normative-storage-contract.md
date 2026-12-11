# D-REM-12 â€” Consolidated normative storage contract candidate

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-12
**Status:** Consolidated candidate incorporating all verified remediations.
**Base:** D-REF-05 (refined contract) + corrections from D-REM-05..D-REM-09.

## 1. Storage entities

A **store** is a UUID-bound family {data file `P`, WAL `P-wal`, evidence
`P-wal.evidence` (v4), journal `P-journal`}. All members carry the store UUID.

| Member | Format | Role |
|---|---|---|
| `P` | Data file, page size 4096 | B+Tree page store |
| `P-wal` | WAL v4: 4096-byte header + frames | Append-only transaction log |
| `P-wal.evidence` | Evidence v4: header + records | Boundary evidence domain |
| `P-journal` | Existing double-write journal | Data-file tear protection |

**Evidence record** (96 bytes):
```
record_type: u8 (0=COMMIT, 1=LEGACY_BOUNDARY)
acknowledged: u8 (0/1, only for COMMIT)
generation: u32
frame_number: u32
lsn: u64
txn_id: u64
prev_digest: u32  -- CRC32C of previous record
record_crc: u32  -- CRC32C over all preceding fields
legacy_frames: u32 (for LEGACY_BOUNDARY)
legacy_status: u8 (0=UNCERTIFIED)
```

## 2. Transaction lifecycle

`RECEIVED â†’ STAGED â†’ COMMITTED(log) â†’ EVIDENCED_PROVISIONAL (B2) â†’
ACKNOWLEDGED (B3) â†’ CHECKPOINTED`.

A transaction is **acknowledged** exactly when the engine returns DURABLE_SUCCESS
(step 9 of commit protocol).

## 3. Committed-boundary determination (O-1, refined)

The engine MUST determine the committed boundary **solely** from the evidence
domain:

```
B := max { r.frame_number | r in ev_records
           where r.acknowledged == 1
           and r.generation == header.generation
           and chain_intact(ev_records up to r) }
```

If no such record exists, boundary = -1 (no acknowledged transactions).

The engine MUST NOT use declared `frame_count`, file length, mtime, or tail shape.
If evidence domain disagrees with WAL domain â†’ typed refusal `-21 UNKNOWN_BOUNDARY`.

## 4. Persistence ordering (refined commit protocol)

For each transaction, in order, no reordering across fsync:

```
1. append txn_commit frame to P-wal
2. write WAL header (frame_count advisory); fsync(P-wal)           â† B1
3. append evidence record {acknowledged=0, ...} to P-wal.evidence
4. update header: expected_record_count += 1; recompute header CRC
5. fsync(P-wal.evidence)                                          â† B2 (provisional)
6. update same evidence record: acknowledged := 1; recompute CRC
7. update header CRC (count unchanged)
8. fsync(P-wal.evidence)                                          â† B3 (acknowledged)
9. return DURABLE_SUCCESS to application
```

**Batching option (MAY):** Steps 3â€“8 MAY be batched for a group of commits
(one evidence record per batch, `acknowledged=1` written in step 8). If batched,
the contract MUST state boundary granularity is the batch and coarseness MUST
be reported in the verdict, never hidden.

## 5. Acknowledgement semantics (O-6, refined)

| Outcome | Durable state | Caller receipt | Recovery |
|---|---|---|---|
| `DURABLE_SUCCESS` | B1, B2, B3 succeeded | Success returned | Transaction included (ack=1) |
| `KNOWN_FAILURE` | Failure before B2 | Error | Transaction NOT in boundary |
| `UNKNOWN` | B2 succeeded, B3 outcome unknown | Exception; writer poisoned | MAY include (ack=0) but NOT counted as acknowledged; caller MUST query-by-token (S-01) |

The engine MUST NOT infer rollback from a crash.

## 6. Safety invariants

- **INV-1 (R1):** After DURABLE_SUCCESS, recovery under FC-1..FC-3 returns every
  acknowledged transaction (in order, each exactly once) or refuses typed.
  Silent omission is a violation even if store remains readable.
- **INV-2:** Scan bound is B's `frame_number`; frames beyond B never acknowledged.
- **INV-3:** Frame in `[0, B]` failing validation â‡’ typed refusal `-20`.
- **INV-4:** Evidence chain monotonic via `prev_digest`; gap/regression â‡’ refusal.
- **INV-5 (O-3):** No persistent mutation before verdict.
- **INV-6 (R-E1):** `ev_record_count` monotonically increasing; mismatch â‡’ refusal.
- **INV-7 (R-E2):** Generation switch carries forward complete evidence chain.
- **INV-8 (R-E3):** Stale evidence detected: count mismatch or chain gap â‡’ refusal `-21`.
- **INV-9 (R-E4):** Migration writes `LEGACY_BOUNDARY`; `UNCERTIFIED` verdict.
- **INV-10 (R-E5):** Only `acknowledged=1` records count towards committed boundary.
- **INV-11 (R-E6):** Recovery idempotent across lifecycle transitions.

## 7. Error taxonomy (typed, never crash)

| Code | Meaning | Trigger |
|---|---|---|
| `-20 DAMAGED` | Frame in `[0,B]` failed integrity | CRC, missing frame, size, chain broken |
| `-21 UNKNOWN_BOUNDARY` | Domains disagree / evidence unreadable / gen mismatch / count violation / stale evidence / migration incomplete / legacy v3 | Cross-domain disagreement |
| `-22 INVALID_RECORD` | Unknown record type / malformed frame | Frame discriminant validation |
| `-23 FOREIGN_MEMBER` | UUID mismatch | UUID check |
| `-24 UNSUPPORTED_VERSION` | Format version outside {v2, v3, v4} | Version check |
| `-25 UNKNOWN_COMMIT` | Query about txn with UNKNOWN outcome | Query-by-token |

## 8. Verdict model (O-8)

An open/inspection reports three independent verdicts:

1. **readable**: family structurally parsable
2. **consistent**: all frames `[0,B]` pass integrity
3. **complete**: one of:
   - `TRUE` â€” B established from two-domain evidence, covers all acked txns
   - `LEGACY-UNCERTIFIED` â€” migration in progress
   - `CANNOT-CERTIFY` â€” v3 admission, no evidence domain
   - `FALSE` â€” known incomplete (refusal)

A successful open MUST NOT let (1)+(2) imply (3).

## 9. Admission and concurrency

- Read-only: shared lock, non-mutating overlay; verdict with completeness.
- Writable: exclusive lock, only after complete verdict + authorization
  consuming live single-use ownership (S-07).
- One writer; tracked readers; promotion exclusive. Lock bypass = outside model.

## 9. Guarantee classification

| Class | Guarantees |
|---|---|
| **Unconditional** | INV-1..INV-11; error taxonomy; verdict separation; refusal-before-mutation |
| **Environmental** (E1â€“E3) | DURABLE_SUCCESS durability under FC-1; atomic generation switch with evidence carry-forward; journal-protected data images |
| **Explicit non-guarantees** | FC-4 rollback detection; arbitrary byte restoration; total device loss; unkeyed CRC adversaries; lock bypassers |

## 10. Wording rules (SC-005)

"Durable" only for both barriers + acknowledged flag; "recovered" accompanied by
completeness verdict; "rolled back" never asserted without proof of non-commit.