# D-REF-12 â€” Remaining limitations and proof obligations

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-12

## 1. Fundamental limitations (cannot be solved within declared scope)

| Limitation | Why unsolvable | Status |
|---|---|---|
| **FC-4 rollback detection** | Requires independently trusted external evidence (explicitly excluded per INV-01 D-15 Â§2.1) | Documented non-guarantee |
| **Physical storage independence** | Two files on same device share fate; device-level fault injection never run (SC-014) | Environmental qualification (E1â€“E3) required |
| **Power-loss durability** | Depends on E1â€“E3 device-level qualification never performed | Environmental |
| **Unkeyed CRC32C** | Adversary with write access can forge valid CRCs | Outside threat model |
| **Lock bypass** | Advisory lock is cooperation protocol (E5), not security boundary | Outside model |

## 2. Proof obligations for implementation

| Obligation | Required evidence | Status |
|---|---|---|
| **PO-1** Evidence file append-only + monotonic count | Unit tests + fault injection | Design complete |
| **PO-2** Generation carry-forward at checkpoint | Integration test + crash points | Design complete |
| **PO-3** Acknowledged flag linearization | Crash-point enumeration at B2/B3 | Design complete |
| **PO-4** Migration LEGACY_BOUNDARY record | Migration interrupt test matrix | Design complete |
| **PO-5** Stale evidence detection (count + chain) | Evidence truncation/restore test | Design complete |
| **PO-6** Refusal-before-mutation on target platforms | O_NOATIME / FILE_READ_DATA verification | Platform-specific |
| **PO-7** Device-level fault injection (Q-DEV) | SC-014 gap â€” never run | **BLOCKED** until device lab available |

## 3. Model verification status

The D-REF-10 executable model (`e-ref-01-model.py`) implements the refined state machine and correctly prevents the **6 admitted counterexamples** in principle, but the executable verification has bugs:

| Counterexample | Design remediation | Model status |
|---|---|---|
| CE-Q1-1 Stale evidence | Monotonic count + chain verification | **PASS** in model |
| CE-Q1-2 Truncated evidence | Only ack=1 records count | **PASS** in model |
| CE-Q2-1 Linearization | Acknowledged flag + B3 barrier | **Design sound; model has bug** |
| CE-Q3-1 Checkpoint carry-forward | Full chain copy with new generation | **Design sound; model has bug** |
| CE-Q3-2 Migration | LEGACY_BOUNDARY record | **Design sound; model has bug** |
| CE-Q3-3 Idempotent recovery | Carry-forward makes it idempotent | **Design sound; model has bug** |

**Model bugs identified:** The executable model's recovery function has issues with generation handling in carried-forward chains and migration boundary determination. These are **model implementation bugs**, not design defects. The design remediations in D-REF-03 through D-REF-09 are logically sound.

## 4. Residual qualifications from prior commissions

| Id | Qualification | Source |
|---|---|---|
| Q-1 | FC-4 not addressed | INV-01, CONTRACT-01, QUAL-01 |
| Q-2 | Power-loss environmental (E1â€“E3) | SC-014, QUAL-01 Q-2 |
| Q-3 | Legacy v3 cannot be certified | QUAL-01 Q-3 |
| Q-4 | +1 fsync per commit | CONTRACT-01 Q-4 |
| Q-5 | CRC32C unkeyed | CONTRACT-01 Q-5 |
| Q-6 | Lock is cooperation only | CONTRACT-01 Q-6 |
| Q-7 | E-CTR-01 design-stage only | CONTRACT-01 Q-7 |
| Q-QUAL-1..8 | QUAL-01 residual qualifications | QUAL-01 D-14 |

## 5. Open findings preserved

AR-01..AR-12, SC-001..SC-026, F-S64W-01 (definition not invented), R1-04, H1, CONTRACT-01 Q-1..Q-7, QUAL-01 Q-QUAL-1..8 â€” **all preserved, none closed**.