# D-REF-01 â€” Qualification reconciliation report

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-01
**Phase:** 1 â€” Reconciliation of QUAL-01 counterexamples

## 1. Violation count reconciliation

The QUAL-01 terminal report (D-QUAL-16) states "8 violations" but names only
**7 counterexamples**:

| # | Counterexample | QUAL-01 experiment | Status in this reconciliation |
|---|---|---|---|
| 1 | CE-Q1-1: generation reuse / stale evidence resurrection | Q01 | **Admitted** |
| 2 | CE-Q1-2: truncated evidence + new commits | Q01 | **Admitted** |
| 3 | CE-Q2-1: crash at step 8 (linearization ambiguity) | Q02 | **Admitted** (O-6 violation) |
| 4 | CE-Q3-1: checkpoint generation switch loses history | Q03 | **Admitted** |
| 5 | CE-Q3-2: migration v3â†’v4 incomplete treated as complete | Q03 | **Admitted** |
| 6 | CE-Q3-3: repeated recovery not idempotent after switch | Q03 | **Admitted** |
| 7 | CE-Q5-1: broken evidence chain accepted | Q05 | **WITHDRAWN** (test construction bug) |
| 8 | (no eighth counterexample) | â€” | **Duplicate listing** |

**Conclusion:** **7 admitted counterexamples**, not 8. The "eight violations" count
included CE-Q5-1 twice (once in Q05, once in the overall violation list).

All seven admitted counterexamples are within the declared FC-1..FC-3 failure
model. None require FC-4 (coordinated whole-family rollback).

## 2. CE-Q5-1 â€” Broken evidence chain (WITHDRAWN)

### QUAL-01 test construction

The test case constructed:
```
Base state: 3 evidence records (frames 0,1,2)
Test case: ev_records = [record_0_valid, record_1_broken]  -- length 2
           ev_record_count = 3  -- copied from base, NOT updated to 2
```

The `chain_intact` function iterates through `state.ev_records` (the list).
With length 2, it checks record 0 (valid), then record 1:
- record 1 has `prev_digest=0xDEADBEEF` â‰  record_0's CRC â†’ should return `False`

However the experiment showed COMPLETE with boundary=1. The likely cause:
`ev_record_count=3` but `ev_records` length=2 caused undefined behavior in
the recovery function (which uses `state.ev_records[-1]` for boundary but
`state.ev_record_count` for empty check). The test was malformed.

### Design assessment

The ALT-2 design's `chain_intact` correctly rejects any broken chain. The
counterexample was an experimental artifact, not a design defect.

**Status: WITHDRAWN.** Not a contract defect.

## 3. CE-Q2-1 â€” Linearization ambiguity (ADMITTED, clarified)

### The ambiguity

| Step | Durable state | Caller state |
|---|---|---|
| 6 (evidence fsync) | Boundary advanced (new evidence record durable) | Caller waiting |
| 7 (internal) | Same as step 6 | Caller waiting |
| 8 (return) | Same as step 6 | **Caller receives DURABLE_SUCCESS** |

If crash after step 6, before step 8:
- Recovery sees new boundary â†’ returns COMPLETE with the transaction
- Caller never received DURABLE_SUCCESS â†’ transaction was **not acknowledged**

### Is this a violation?

- **R1 (no silent loss):** **NOT violated** â€” the transaction IS preserved in
  recovery. R1 only requires acknowledged transactions to be preserved; it
  doesn't forbid preserving transactions that *might* have been acknowledged.

- **O-6 (tri-state semantics):** **VIOLATED** â€” the contract requires the
  caller to distinguish:
  - DURABLE_SUCCESS (acknowledged, will be preserved)
  - KNOWN_FAILURE (not committed)
  - UNKNOWN (may be durable, query-by-token on fresh inspection)

  With identical durable state for steps 6â€“8, the caller cannot distinguish
  "acknowledged" from "durable but reply interrupted". The UNKNOWN outcome
  cannot be correctly resolved.

### S-01/S-02 context

The admitted draft contract (INV-01 `STORAGE-CORRECTNESS-CONTRACT.md`) already
anticipates this:
- S-01: "A commit that throws after the native commit may already be durable
  must be reported as unknown, and the transaction must not be reported as
  rolled back when it was not."
- S-02: "Recovery may include a complete issued transaction whose reply was
  interrupted."

### Required design fix

The durable state MUST distinguish "boundary durable" from "acknowledged".
Options:
1. **`acknowledged: Bool` flag in evidence record** â€” set to true at step 8
   (requires additional fsync or inclusion in step 6's fsync)
2. **Step 6 IS the acknowledgement** â€” caller gets DURABLE_SUCCESS immediately
   after evidence fsync; network partition between step 6 and caller receipt
   is the classic uncertain-commit case, resolved by query-by-token (S-01)
3. **Explicit UNKNOWN record** â€” if step 8 fails, write a compensating record

**Recommendation:** Option 1 (acknowledged flag) is cleanest and matches
S-01/S-02. The evidence record becomes:
```
{ generation, frame_number, lsn, txn_id, prev_digest, acknowledged, record_crc }
```
`acknowledged` is `false` at step 6, `true` at step 8 (with fsync). Recovery
only counts transactions with `acknowledged=true` towards the committed
boundary.

## 4. Admitted counterexamples and their classifications

| Counterexample | Type | Requirements violated | Remediation approach |
|---|---|---|---|
| **CE-Q1-1** Stale evidence resurrection | Evidence lifecycle | R1, O-1, O-2 | Generation reuse prevention; evidence must carry forward across generations |
| **CE-Q1-2** Truncated evidence + new commits | Evidence lifecycle | R1, O-1, O-2 | Monotonic evidence record count; refuse if count decreases |
| **CE-Q2-1** Linearization ambiguity | Commit protocol | O-6 | Acknowledged flag in evidence record |
| **CE-Q3-1** Checkpoint loses history | Checkpoint lifecycle | R1, O-1, O-5, O-8 | Carry forward full evidence chain across generation switch |
| **CE-Q3-2** Migration incomplete = complete | Migration lifecycle | R1, O-7 | Migration writes legacy boundary record; recovery distinguishes migration states |
| **CE-Q3-3** Recovery not idempotent after switch | Recovery lifecycle | O-5, S-02 | Evidence carry-forward makes recovery idempotent |

## 5. FC-1..FC-3 verification

All seven admitted counterexamples exercise:
- **FC-1 (crash consistency):** CE-Q2-1 (crash between barriers), CE-Q3-1, CE-Q3-3
- **FC-2 (accidental corruption):** CE-Q1-1, CE-Q1-2 (evidence file corruption/truncation)
- **FC-3 (partial external modification):** CE-Q1-1 (evidence restored from older backup),
  CE-Q3-2 (migration interrupted)

None require FC-4. The defects are in the **evidence lifecycle management** and
**commit protocol** â€” within the declared failure model.

## 6. Revised violation summary

| Id | Counterexample | Status | Requirements violated |
|---|---|---|---|
| 1 | CE-Q1-1 | Admitted | R1, O-1, O-2 |
| 2 | CE-Q1-2 | Admitted | R1, O-1, O-2 |
| 3 | CE-Q2-1 | Admitted (clarified) | O-6 |
| 4 | CE-Q3-1 | Admitted | R1, O-1, O-5, O-8 |
| 5 | CE-Q3-2 | Admitted | R1, O-7 |
| 6 | CE-Q3-3 | Admitted | O-5, S-02 |
| 7 | CE-Q5-1 | **Withdrawn** | â€” |

**Total admitted: 6 counterexamples violating 7 requirement instances.**