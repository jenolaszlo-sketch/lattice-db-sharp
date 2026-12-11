# D-REF-02 â€” Revised architectural obligations

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-02
**Basis:** D-QUAL-02 (independent obligations), D-REF-01 (reconciliation).
**Method:** every obligation traced to INV-01 admitted sources. Refinements from
admitted counterexamples marked **R** (refined).

## 1. Owner-level binding requirements (unchanged from INV-01 D-15)

| Id | Requirement | Source | Refinement |
|---|---|---|---|
| **R1** | No silent loss of acknowledged transactions under declared failure model | INV-01 D-15 Â§1, D-14 Â§4 | â€” |
| **Disposition A** | Upstream-owned native boundary extension | INV-01 D-14 Â§4, D-15 Â§1 | â€” |
| **O-1** | Authoritative committed-boundary determination from evidence inside store | INV-01 D-15 Â§1 (AR-01..AR-03) | **R**: boundary must be determinable after any lifecycle transition |
| **O-2** | Explicit typed refusal when integrity cannot be established | INV-01 D-15 Â§1 (AR-01, AR-04) | **R**: refusal for stale/truncated evidence |
| **O-3** | Refusal before persistent mutation | INV-01 D-15 Â§1 (AR-05; F-S64W-01) | â€” |
| **O-4** | Non-mutating read-only inspection with completeness verdict | INV-01 D-15 Â§1 (AR-06) | â€” |
| **O-5** | Atomic/protected transition from validation to writable recovery | INV-01 D-15 Â§1 (AR-10, AR-11) | **R**: checkpoint transition must preserve evidence |
| **O-6** | Tri-state commit outcome; never inferred rollback | INV-01 D-15 Â§1 (SC-020..022) | **R**: linearization point must be durable (acknowledged flag) |
| **O-7** | Explicit legacy limitations; readability â‰  completeness | INV-01 D-15 Â§1 (AR-02) | **R**: migration must mark legacy prefix uncertified |
| **O-8** | Separation of readability, consistency, completeness | INV-01 D-15 Â§1 (AR-01, AR-04, AR-06; H1) | â€” |

## 2. Failure-class requirements (unchanged)

| Id | Requirement | Source |
|---|---|---|
| **FC-1** | Crash consistency: ack with barriers â†’ prefix preserved; no claim for barrierless | INV-01 D-15 Â§2 |
| **FC-2** | Accidental corruption: damage below boundary â†’ refusal; above â†’ ignorable | INV-01 D-15 Â§2 |
| **FC-3** | Partial external modification: refuse or report unknown; never shorter-as-success | INV-01 D-15 Â§2 |
| **FC-4** | **No detection claim** for arbitrary whole-family rollback without external evidence | INV-01 D-15 Â§2.1 (SC-017) |

## 3. Environmental assumptions (unchanged)

E1â€“E7 from D-QUAL-02 Â§3. Device-level qualification (E1â€“E3) still never run.

## 4. Design assertions from CONTRACT-01 (refined per admitted counterexamples)

| Id | Original assertion | Refinement | Counterexample addressed |
|---|---|---|---|
| **A1** | Two-domain boundary evidence (WAL + evidence file) | **R**: Evidence file append-only; monotonic record count; chain carried forward across generations | CE-Q1-1, CE-Q1-2, CE-Q3-1 |
| **A2** | Evidence record after WAL fsync; ack after evidence fsync | **R**: Evidence record has `acknowledged: Bool`; ack = fsync of record with `acknowledged=true` | CE-Q2-1 |
| **A3** | Boundary = newest valid evidence record with matching generation | **R**: Boundary = newest evidence record with `acknowledged=true` and matching generation | CE-Q2-1 |
| **A4** | Declared frame_count advisory; scan bound = B.frame_number | â€” | â€” |
| **A5** | Read-only overlay validation: no mutation before verdict | â€” | â€” |
| **A6** | Tri-state commit: DURABLE_SUCCESS / KNOWN_FAILURE / UNKNOWN | **R**: UNKNOWN resolved via query-by-token on fresh inspection; acknowledged flag distinguishes | CE-Q2-1 |
| **A7** | Three-verdict model: readable / consistent / complete | â€” | â€” |
| **A8** | Error taxonomy -20..-25; no process termination on content faults | â€” | â€” |
| **A9** | Generation switch instead of in-place truncation | **R**: Generation switch MUST carry forward full evidence chain (or verified summary) | CE-Q3-1, CE-Q3-3 |
| **A10** | Legacy v3 admission with `complete=CANNOT-CERTIFY` | **R**: Migration writes legacy boundary record; recovery distinguishes migration states | CE-Q3-2 |
| **A11** | Migration v3â†’v4 explicit, one-way, checkpoint-bounded | **R**: Migration writes `legacy_boundary` evidence record; incomplete migration â†’ refusal | CE-Q3-2 |
| **A12** | +1 fsync per commit (or batched with reported coarsening) | â€” | â€” |

## 5. New obligations from admitted counterexamples

| Id | Obligation | Source counterexample |
|---|---|---|
| **R-E1** | Evidence file is append-only; `ev_record_count` is monotonically increasing and durable in header; recovery refuses if count decreases or chain broken | CE-Q1-2, CE-Q5-1 (design) |
| **R-E2** | Generation switch must carry forward the complete evidence chain (or a verified monotonic summary) to the new generation's evidence file | CE-Q3-1, CE-Q3-3 |
| **R-E3** | Stale evidence resurrection detected: if evidence file generation matches but record count < expected, or if chain doesn't connect to prior generation's final record â†’ refusal | CE-Q1-1 |
| **R-E4** | Migration v3â†’v4 must write a `legacy_boundary` evidence record marking the pre-migration prefix as `LEGACY-UNCERTIFIED`; recovery treats this as special verdict, not COMPLETE | CE-Q3-2 |
| **R-E5** | Commit linearization: evidence record written with `acknowledged=false`; separate fsync with `acknowledged=true` constitutes DURABLE_SUCCESS; recovery only counts `acknowledged=true` records | CE-Q2-1 |
| **R-E6** | Interrupted migration/recovery/checkpoint must be re-entrant; repeated recovery after any lifecycle transition yields same verdict | CE-Q3-3, S-02 |

## 6. Guarantee classification (refined)

| Class | Guarantees | Basis |
|---|---|---|
| **Unconditional** | INV-1..INV-5 (with R-E1..R-E6); error taxonomy; verdict separation; refusal-before-mutation | Boundary evidence + verdict rules |
| **Environmental** (E1â€“E3) | DURABLE_SUCCESS durability under FC-1; atomic generation switch with evidence carry-forward; journal-protected data images | Barrier ordering + refined evidence lifecycle |
| **Explicit non-guarantees** | FC-4 rollback detection; arbitrary byte restoration; total device loss; unkeyed CRC adversaries; lock bypassers | Stated as non-guarantees |

## 5. Traceability to INV-01

Every obligation above is traced to INV-01 D-15, D-14, D-03, D-09, or the
commission text. No requirement was reconstructed by inference. Refinements
(R) are driven solely by admitted counterexamples (D-REF-01).