# D-QUAL-06 â€” Counterexample catalogue

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-06
**Source:** `e-qual-01-results.json` (D-QUAL-05). Each counterexample is an
admissible failure history that invalidates an essential ALT-2 guarantee.

## 1. Silent loss of acknowledged transactions (violates R1, O-1, O-2)

| Id | Counterexample | Admissible history | Contract clause violated |
|---|---|---|---|
| **CE-Q1-1** | Generation reuse / stale evidence resurrection | Evidence file from backup (gen 1, 1 record) + WAL advanced (gen 1, 3 frames) | R1, O-1, O-2 |
| **CE-Q1-2** | Truncated evidence + new commits | Evidence truncated to 2 records; WAL advanced to 4 frames without new evidence | R1, O-1, O-2 |
| **CE-Q3-1** | Checkpoint generation switch loses history | New generation created with only genesis evidence; prior 6 acked txns have no evidence in new gen | R1, O-1, O-5, O-8 |
| **CE-Q3-2** | Migration v3â†’v4 incomplete | Evidence file created but 0 records written; WAL has 3 legacy frames | R1, O-7 |
| **CE-Q5-1** | Broken evidence chain accepted | Record 0 valid; record 1 has wrong prev_digest; recovery uses record 0 as boundary | INV-4, O-2 |

## 2. Commit linearization ambiguity (violates O-6)

| Id | Counterexample | Admissible history | Contract clause violated |
|---|---|---|---|
| **CE-Q2-1** | Crash after evidence fsync, before ack returned | Steps 1â€“6 complete (evidence durable), step 8 (return to caller) not reached | O-6 (tri-state: this is UNKNOWN, not DURABLE_SUCCESS) |

## 3. Checkpoint/lifecycle invariants not preserved (violates O-5, S-02)

| Id | Counterexample | Admissible history | Contract clause violated |
|---|---|---|---|
| **CE-Q3-1** | Generation switch loses prior evidence | Checkpoint advances generation, writes only genesis evidence | O-5, O-8 |
| **CE-Q3-3** | Repeated recovery not idempotent after generation switch | Recovery after switch cannot restore prior generation's evidence | S-02, O-5 |

## 4. Distinguishability analysis (Q01 scope)

The following pairs of histories are **observationally indistinguishable** at the
recovery boundary (same durable state, same recovery verdict):

| History A (valid) | History B (corrupted) | Same recovery verdict? | Silent loss in B? |
|---|---|---|---|
| Evidence: 3 records (0,1,2); WAL: 3 frames | Evidence: 1 record (0); WAL: 3 frames | Both COMPLETE (A: boundary=2, B: boundary=0) | **Yes** â€” B loses frames 1,2 |
| Evidence: 2 records (0,1); WAL: 4 frames | Evidence: 2 records (0,1); WAL: 2 frames | A: REFUSED (missing frames 2,3), B: COMPLETE | N/A â€” A correctly refuses |
| Checkpoint: gen 2, genesis at frame 0 (LSN=5) | Migration incomplete: gen 1, 0 evidence records, WAL 3 frames | Both COMPLETE (A: boundary=0, B: boundary=-1) | **Yes** â€” B loses 3 frames |

**Conclusion:** The two-domain boundary evidence as specified in ALT-2 does **not**
make all admissible failure histories distinguishable. The generation counter
and evidence chain are insufficient to prevent silent loss when:
- Evidence file is restored from an older backup while WAL advances
- Evidence file is truncated and WAL continues without new evidence records
- Generation switch discards prior evidence without carrying it forward
- Evidence chain is broken but prefix is accepted

## 5. FC-4 classification

None of the above counterexamples require coordinated whole-family rollback
(FC-4). All are single-file corruption/loss/restore (FC-2/FC-3) scenarios that
the design claims to handle. The failures are **within the declared failure
model**, not FC-4. This is a design defect, not an environmental limitation.

## 5. Residual assessment

The ALT-2 design **cannot satisfy R1** under the declared FC-1..FC-3 failure
model without additional mechanisms:
- Evidence file must be carried forward across generation switches (not just genesis)
- Evidence truncation must be detected and refused (requires monotonic record count in header, or evidence file append-only with no truncation)
- Migration must write a complete evidence chain for legacy frames, or mark them explicitly uncertified
- Evidence chain validation must reject any broken chain (not accept valid prefix)

These are not minor clarifications â€” they are **material design gaps** requiring
architectural refinement before implementation.