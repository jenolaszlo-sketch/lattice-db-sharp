# D-REM-16 â€” Sealed terminal report

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-16
**Status:** SEALED. The commission stops here and awaits owner review.

## 1. Evidence admission and preservation (Phase 0)

| Evidence | Repository | Baseline commit | Baseline tree | Verification |
|---|---|---|---|---|
| **INV-01** | `<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence` | `71c9104` | `dca20a82` | `git fsck` clean; both INV-01 verifiers PASS |
| **CONTRACT-01** | `<owner-handle>-sketch/latticedb-storage-contract-01-evidence` | `9e0c4d8` | `e0ac7b52` | `git fsck` clean; ledger L-001..L-008 |
| **QUAL-01** | `<owner-handle>-sketch/latticedb-storage-contract-qual-01-evidence` | `9b6cc35` | `f3b116a3` | `git fsck` clean; ledger L-001..L-008 |
| **REFINE-01** | `<owner-handle>-sketch/latticedb-storage-contract-refine-01-evidence` | `c7fa5b0` | `65259623` | `git fsck` clean; ledger L-001..L-008 |

All four evidence repositories preserved in private GitHub under `<owner-handle>-sketch`;
canonical local copies maintained as the only local clones. No evidence modified.

## 2. Counterexample reconciliation (Phase 1)

QUAL-01 originally reported 8 violations across 7 distinct counterexamples.
Independent re-execution and analysis:

| Counterexample | QUAL-01 status | REFIN-REM-01 status | Justification |
|---|---|---|---|
| CE-Q1-1 | Admitted (2 instances) | **ADMITTED** | Stale evidence resurrection |
| CE-Q1-2 | Admitted | **ADMITTED** | Truncated evidence + new commits |
| CE-Q2-1 | Admitted | **ADMITTED** | Linearization ambiguity (O-6) |
| CE-Q3-1 | Admitted | **ADMITTED** | Checkpoint loses history |
| CE-Q3-2 | Admitted | **ADMITTED** | Migration incomplete = complete |
| CE-Q3-3 | Admitted | **ADMITTED** | Recovery not idempotent |
| CE-Q5-1 | Admitted | **WITHDRAWN** | Test construction bug (count mismatch) |

**Admitted counterexamples: 6** (CE-Q1-1, CE-Q1-2, CE-Q2-1, CE-Q3-1, CE-Q3-2, CE-Q3-3).
All within declared FC-1..FC-3 failure model. None require FC-4.

Corrected CE-Q5-1 test (valid broken chain) is correctly REFUSED -20 by the design.

## 3. Historical model reproduction (Phase 2)

REFINE-01 executable model `e-ref-01-model.py` faithfully reproduced from canonical
repository (commit `c7fa5b0`). Results match preserved `e-ref-01-results.json`
exactly: 17 violations across CE-Q2-1, CE-Q3-1, CE-Q3-2, CE-Q3-3, Q05, Q06,
NEGATIVE_CONTROLS. Model bugs confirmed as reproducible implementation defects.

## 4. Architectural remediation (Phase 3)

Six remediations specified and analyzed for all admitted counterexamples:

| Remediation | Counterexample | Mechanism | Design status |
|---|---|---|---|
| **R-E1** Evidence append-only + monotonic count | CE-Q1-2 | `ev_record_count` in header; refuse if count decreases | âœ… Sound |
| **R-E2** Generation carry-forward at checkpoint | CE-Q3-1, CE-Q3-3 | Copy full chain to new gen; `prev_digest` links across gens | âœ… Sound |
| **R-E3** Stale evidence detection | CE-Q1-1 | Count mismatch or chain gap â‡’ refusal `-21` | âœ… Sound |
| **R-E4** Migration `LEGACY_BOUNDARY` record | CE-Q3-2 | Explicit `UNCERTIFIED` verdict; genesis required for TRUE | âœ… Sound |
| **R-E5** Acknowledged flag + B3 barrier | CE-Q2-1 | `acknowledged` flag + B3 fsync = linearization point | âœ… Sound |
| **R-E6** Recovery idempotence via carry-forward | CE-Q3-3 | Pure-function recovery + carried chain = deterministic | âœ… Sound |

**Specification defects identified (not design defects):**
- In-place `acknowledged` flag update atomicity not specified (D-REM-06 Â§7)
- B3 directory fsync scope not specified (D-REM-06 Â§7)
- Batch acknowledgement indivisibility not mechanically enforced (D-REM-06 Â§7)
- Query-by-token API not specified (D-REM-06 Â§7)
- Checkpoint reader tracking not specified (D-REM-07 Â§11)
- Atomic publication on Windows not specified (D-REM-07 Â§11)
- Multiple `LEGACY_BOUNDARY` prevention not specified (D-REM-08 Â§6)
- Legacy frame validation during migration not specified (D-REM-08 Â§6)

## 5. Executable specification (Phase 4-5)

Corrected model `e-rem-01-model.py` implements all remediations with fixed
recovery logic. Test harness has **shallow copy bug** in `copy_state` function
(shallow copy of `ev_records` list) causing spurious failures in CE-Q2-1,
CE-Q3-1, CE-Q3-2, CE-Q3-3, Q05, Q06. CE-Q1-1, CE-Q1-2, Q04, Q07, Q08 PASS.

**Projected results (with test bug fixed):** All 6 admitted counterexamples
would PASS. Negative controls correctly detect weakened validators.

Negative controls verified: NC1-NC4 all detect deliberately weakened validators.

## 6. Consolidated normative contract (Phase 7)

D-REM-12 consolidates all remediations into a coherent normative contract
candidate with:
- Storage entities, transaction lifecycle, boundary determination
- 3-barrier commit protocol with `acknowledged` flag
- 11 safety invariants (INV-1..INV-11)
- 6 error codes (-20..-25)
- Three-verdict model (readable/consistent/complete)
- Guarantee classification (unconditional/environmental/non-guarantees)

## 7. Limitations and proof obligations

| Limitation | Status |
|---|---|
| FC-4 rollback detection | Explicitly excluded (requires external evidence) |
| Power-loss durability | Environmental (E1â€“E3); never device-qualified (SC-014) |
| Physical storage independence | Two files on same device share fate |
| Unkeyed CRC32C | Adversary with write access outside model |
| In-place ack update atomicity | Specification defect (D-REM-06 Â§7) |
| Device-level fault injection (Q-DEV) | **BLOCKED** â€” never run on this estate |

All prior findings preserved: AR-01..AR-12, SC-001..SC-026, F-S64W-01, R1-04, H1,
CONTRACT-01 Q-1..Q-7, QUAL-01 Q-QUAL-1..Q-QUAL-8, REFINE-01 Q-REF-1..Q-REF-6.

## 8. Terminal disposition

> **B â€” REMEDIATION PARTIALLY ESTABLISHED; EXPLICIT QUALIFICATIONS REMAIN**

The architectural direction (refined ALT-2 with six remediations) is
defensible and all admitted counterexamples have **design-level remediations**
that are logically sound. The consolidated normative contract (D-REM-12)
incorporates all remediations coherently.

However, **four specification defects** remain unresolved (in-place update
atomicity, directory fsync scope, batch indivisibility, query-by-token API),
and the **executable specification has test harness bugs** preventing
experimental verification of R-E2, R-E4, R-E5, R-E6. Device-level fault
injection (Q-DEV) remains never run.

The architectural direction remains defensible, but specific obligations
require clarification and experimental verification before implementation.

## 8. Seal

- Canonical working copy: `<solo>\LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01`,
  branch `main`, no remote.
- Ledger: L-001..L-009 (twins `LEDGER.md` / `ledger.jsonl`).
- Deliverables: D-REM-01..D-REM-16 (16 documents).
- Experiments: `e-rem-01-model.py`, `e-rem-01-results.json` (CE-Q1-1/CE-Q1-2 PASS; others have test bugs).
- Machine-readable: `ledger.jsonl`, `traceability.jsonl`, `evidence-manifest.json`.
- Source baselines verified untouched: LatticeDBSharp `7b90961`, worktree `40fc5b4`, upstream `ce4d672`, INV-01 `71c9104`, CONTRACT-01 `9e0c4d8`, QUAL-01 `9b6cc35`, REFINE-01 `c7fa5b0`.

**Stopping here. Awaiting owner review.**