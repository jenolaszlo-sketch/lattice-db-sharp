# D-REF-05 â€” Refined normative storage contract

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-05
**Conventions:** MUST / MUST NOT = absolute within model; SHOULD = strong default;
MAY = optional. Incorporates all remediations from D-REF-03.

## 1. Storage entities

A **store** is a UUID-bound family {data file `P`, WAL `P-wal`, evidence
`P-wal.evidence` (v4), journal `P-journal`}. All members carry the store UUID.

| Member | Format | Role |
|---|---|---|
| `P` | data file, page size 4096, header block 0 | B+Tree page store |
| `P-wal` | WAL v4: 4096-byte header (generation, frame_count advisory, CRC) + frames | Append-only transaction log |
| `P-wal.evidence` | Evidence v4: header (generation, expected_record_count, CRC) + records | Boundary evidence domain |
| `P-journal` | existing double-write journal | Data-file tear protection |

**Evidence record** (96 bytes, extended from CONTRACT-01):

```
evidence_record := {
  record_type   : u8   = 0xEV_COMMIT (0) or 0xEV_LEGACY_BOUNDARY (1)
  acknowledged  : u8   = 0 or 1  -- NEW: only records with 1 count as acknowledged
  reserved      : u8[2]
  generation    : u32
  frame_number  : u32
  lsn           : u64
  txn_id        : u64
  prev_digest   : u32  -- CRC32C of previous record (chain)
  record_crc    : u32  -- CRC32C over all preceding fields
}
```

**Legacy boundary record** (new type for migration):
```
legacy_record := {
  record_type   : u8   = 0xEV_LEGACY_BOUNDARY
  legacy_status : u8   = 0 (UNCERTIFIED) | 1 (CERTIFIED)  -- always 0 for migration
  reserved      : u8[2]
  generation    : u32  -- target generation
  legacy_frames : u32  -- number of legacy frames in WAL
  prev_digest   : u32  -- 0 (no chain from legacy)
  record_crc    : u32
}
```

## 2. Transaction lifecycle

`RECEIVED â†’ STAGED â†’ COMMITTED(log) â†’ EVIDENCED_PROVISIONAL â†’ ACKNOWLEDGED â†’
CHECKPOINTED`.

A transaction is **acknowledged** exactly when the engine returns DURABLE_SUCCESS
(step 8 of refined commit protocol).

## 3. Storage state machine (summary)

`CLOSED â†’ OPENING(validate) â†’ {INSPECTING | RECOVERING | REFUSED} â†’
OPEN_READONLY | OPEN_WRITABLE â†’ CLOSING â†’ CLOSED`.

Legal transitions only (full table in D-REF-06). `REFUSED` leaves family
byte-identical (INV-5).

## 4. Committed-boundary determination (O-1, refined)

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
If evidence domain disagrees with WAL domain (generation mismatch, missing
evidence, monotonic count violation, broken chain) â†’ typed refusal `-21
UNKNOWN_BOUNDARY`.

## 5. Persistence ordering (refined commit protocol)

For each transaction, in order, no reordering across fsync:

```
1. append txn_commit frame to P-wal
2. write WAL header (frame_count advisory); fsync(P-wal)           â† barrier B1
3. append evidence record {acknowledged=0, ...} to P-wal.evidence
4. fsync(P-wal.evidence)                                          â† barrier B2 (provisional)
5. update same evidence record to {acknowledged=1, ...} in-place
6. fsync(P-wal.evidence)                                          â† barrier B3 (acknowledged)
7. return DURABLE_SUCCESS to application
```

**Batching option (MAY):** Steps 3â€“6 MAY be batched for a group of commits
(one evidence record per batch, `acknowledged=1` written in step 6). If batched,
the contract MUST state boundary granularity is the batch and coarseness MUST
be reported in the verdict, never hidden.

## 6. Acknowledgement semantics (O-6, refined)

| Outcome | Condition | Contract |
|---|---|---|
| `DURABLE_SUCCESS` | B1, B2, B3 all succeeded | recovery MUST preserve the transaction (acknowledged=1) |
| `KNOWN_FAILURE` | failure before step 3 | transaction MUST NOT appear |
| `UNKNOWN` | failure between step 3 and B3 where B3 outcome unknown | writer poisoned; caller MUST query-by-token on fresh inspection (S-01); recovery MAY include the transaction if B2 succeeded (provisional) but MUST NOT count it as acknowledged |

The engine MUST NOT infer rollback from a crash.

## 7. Safety invariants

- **INV-1 (R1):** After DURABLE_SUCCESS, recovery under FC-1..FC-3 returns every
  acknowledged transaction (in order, each exactly once) or refuses typed.
  Silent omission is a violation even if store remains readable.
- **INV-2:** Scan bound is B's frame_number; frames beyond B are never
  acknowledged; MUST NOT be deleted silently.
- **INV-3:** Any frame in `[0, B]` failing validation â‡’ typed refusal `-20`.
- **INV-4:** Evidence chain monotonic via `prev_digest`; gap/regression â‡’ refusal.
- **INV-5 (O-3):** No persistent mutation before verdict (bytes, membership,
  mtimes, metadata). Byte comparison alone insufficient (S-05).
- **INV-6 (R-E1):** `ev_record_count` monotonically increasing in durable header;
  recovery refuses if count decreases or chain broken.
- **INV-7 (R-E2):** Generation switch carries forward complete evidence chain.
- **INV-8 (R-E3):** Stale evidence detected: if `ev_record_count < expected` or
  chain doesn't connect to prior generation's final record â‡’ refusal `-21`.
- **INV-9 (R-E4):** Migration writes `LEGACY_BOUNDARY` record; recovery treats
  `UNCERTIFIED` as special verdict, not COMPLETE.
- **INV-10 (R-E5):** Only `acknowledged=1` records count towards committed boundary.
- **INV-11 (R-E6):** Recovery idempotent across lifecycle transitions.

## 8. Error taxonomy (typed, never crash)

| Code | Meaning | Recovery action |
|---|---|---|
| `-20 DAMAGED` | Frame in `[0,B]` failed integrity | Refuse; no in-place repair |
| `-21 UNKNOWN_BOUNDARY` | Domains disagree / evidence unreadable / gen mismatch / count violation / stale evidence / migration incomplete | Refuse; completeness cannot be established |
| `-22 INVALID_RECORD` | Unknown record type / malformed frame | Refuse |
| `-23 FOREIGN_MEMBER` | UUID mismatch | Refuse |
| `-24 UNSUPPORTED_VERSION` | Format version outside admitted set | Refuse with legacy guidance |
| `-25 UNKNOWN_COMMIT` | Query about commit with UNKNOWN outcome | Report unknown; poison writer |

## 9. Verdict model (O-8)

An open/inspection reports three independent verdicts:

1. **readable**: family structurally parsable
2. **consistent**: all members in `[0,B]` pass integrity
3. **complete**: one of:
   - `TRUE` â€” B established from two-domain evidence, covers all acked txns
   - `LEGACY-UNCERTIFIED` â€” migration in progress or legacy prefix
   - `CANNOT-CERTIFY` â€” v3 admission, no evidence domain
   - `FALSE` â€” known incomplete (refusal)

A successful open MUST NOT let (1)+(2) imply (3).

## 10. Admission and concurrency

- Read-only: shared lock, non-mutating overlay; verdict with completeness.
- Writable: exclusive lock, only after complete verdict + authorization
  consuming live single-use ownership (S-07).
- One writer; tracked readers; promotion exclusive. Lock bypass = outside model.

## 11. Guarantee classification

| Class | Guarantees |
|---|---|
| **Unconditional** | INV-1..INV-11; error taxonomy; verdict separation; refusal-before-mutation |
| **Environmental** (E1â€“E3) | DURABLE_SUCCESS durability under FC-1; atomic generation switch with evidence carry-forward; journal-protected data images |
| **Explicit non-guarantees** | FC-4 rollback detection; arbitrary byte restoration; total device loss; unkeyed CRC adversaries; lock bypassers |

## 12. Wording rules (SC-005)

"Durable" only for both barriers + acknowledged flag; "recovered" accompanied by
completeness verdict; "rolled back" never asserted without proof of non-commit.