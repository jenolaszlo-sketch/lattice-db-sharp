# D-QUAL-02 â€” Independent requirements and obligations matrix

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-02
**Method:** every requirement is traced to an admitted INV-01 source (D-01 of this
commission). Nothing is taken from CONTRACT-01's conclusions. The matrix
distinguishes: requirements (R), environmental assumptions (E), design
assertions (A), demonstrated properties (D), unresolved properties (U),
explicitly excluded failure classes (X).

## 1. Owner-level binding requirements (from INV-01 D-15, D-14, commission text)

| Id | Requirement | Source | Kind |
|---|---|---|---|
| **R1** | No silent loss of acknowledged transactions under the declared failure model; silent omission unacceptable even if store stays structurally readable | INV-01 D-15 Â§1, D-14 Â§4 | R |
| **Disposition A** | Upstream-owned native boundary extension; no downstream fork, no substrate replacement | INV-01 D-14 Â§4, D-15 Â§1 | R |
| **O-1** | Authoritative committed-boundary determination from evidence inside the store, not inferred from tail shape | INV-01 D-15 Â§1 (AR-01..AR-03, D-09 Â§3) | R |
| **O-2** | Explicit typed refusal when recovery cannot establish integrity; never a shorter history as success | INV-01 D-15 Â§1 (AR-01, AR-04) | R |
| **O-3** | Refusal before persistent mutation (no byte, membership, mtime change before verdict) | INV-01 D-15 Â§1 (AR-05; F-S64W-01 invariant) | R |
| **O-4** | Non-mutating read-only inspection reporting recovered logical state + completeness verdict | INV-01 D-15 Â§1 (AR-06) | R |
| **O-5** | Atomic/protected transition from validation to writable recovery | INV-01 D-15 Â§1 (AR-10, AR-11) | R |
| **O-6** | Tri-state commit outcome: durable success / known failure / unknown; never inferred rollback | INV-01 D-15 Â§1 (SC-020..022, D-09 Â§4) | R |
| **O-7** | Explicit legacy-format capability limitations; readability never presented as completeness | INV-01 D-15 Â§1 (AR-02) | R |
| **O-8** | Separation of readability from historical completeness (two distinct verdicts) | INV-01 D-15 Â§1 (AR-01, AR-04, AR-06; H1) | R |

## 2. Failure-class requirements (must stay distinct; INV-01 D-15 Â§2)

| Id | Requirement | Source | Kind |
|---|---|---|---|
| **FC-1** | Crash consistency: after ack with completed barriers, recovery yields at least acknowledged prefix; no claim for barrierless acks | INV-01 D-15 Â§2 | R |
| **FC-2** | Accidental corruption: damage below established boundary detected and refused; above it may be ignorable tail | INV-01 D-15 Â§2 | R |
| **FC-3** | Partial external modification (backup omitting sidecar, single-member restore): refuse or report unknown boundary; never shorter history as success | INV-01 D-15 Â§2 | R |
| **FC-4** | Adversarial rollback: **no detection claim** for arbitrary whole-family rollback without independently trusted external evidence | INV-01 D-15 Â§2.1 (SC-017) | X (excluded) |

## 3. Environmental assumptions (from INV-01 D-03, D-15, commission text)

| Id | Assumption | If violated | Kind |
|---|---|---|---|
| **E1** | `fsync` persists flushed bytes to non-volatile storage and returns only after that is true | FC-1 durability degrades to "no promise without barrier" â€” never silent loss | E |
| **E2** | File-creation, rename, unlink atomic wrt crash; durable after directory fsync | Generation-switch cleanup may leave stale files; recovery must tolerate | E |
| **E3** | Device does not reorder writes across fsync barrier | Same degradation as E1 | E |
| **E4** | 4 KiB block writes may tear but not silently corrupt; CRC32C detects FC-2 damage | Undetected corruption is outside model (FC-4-class) | E |
| **E5** | All cooperating writers respect advisory file lock | Non-cooperating writer is outside model (adversarial) | E |
| **E6** | Family resides on one volume; "domains" are file-level, not separate devices | Device-level loss outside model | E |
| **E7** | Clocks/mtimes never consulted for correctness | n/a (by construction) | E |

## 4. Design assertions from CONTRACT-01 (to be challenged, not inherited)

| Id | Assertion | CONTRACT-01 source | Kind |
|---|---|---|---|
| **A1** | Two-domain boundary evidence (WAL + separate evidence file) satisfies R1 under FC-1..FC-3 | D-04, D-06 Â§3, D-07 INV-1 | A |
| **A2** | Evidence record written after WAL fsync; commit ack after evidence fsync | D-09 Â§1 | A |
| **A3** | Boundary determined only by newest valid evidence record with matching generation | D-07 Â§4, D-10 Â§1 | A |
| **A4** | Declared frame_count advisory; scan bound is B.frame_number | D-07 INV-2 | A |
| **A5** | Read-only overlay validation: no mutation before verdict (INV-5) | D-06 Â§5, D-10 Â§3 | A |
| **A6** | Tri-state commit: DURABLE_SUCCESS / KNOWN_FAILURE / UNKNOWN (writer poisoned) | D-09 Â§2 | A |
| **A7** | Three-verdict model: readable / consistent / complete (separate) | D-07 Â§9 | A |
| **A8** | Error taxonomy -20..-25; process never terminates on content faults | D-07 Â§8 | A |
| **A9** | Generation switch instead of in-place truncation (AR-10) | D-06 Â§6 | A |
| **A10** | Legacy v3 admission with `complete=CANNOT-CERTIFY` | D-11 | A |
| **A11** | Migration v3â†’v4 explicit, one-way, checkpoint-bounded | D-11 | A |
| **A12** | +1 fsync per commit (or batched with reported coarsening) | D-09 Â§4, D-12 | A |

## 5. Demonstrated properties (from INV-01 E-NEW-A, not from CONTRACT-01)

| Id | Property | Evidence | Kind |
|---|---|---|---|
| **D1** | Current v3 `count` trace (lowered header count, valid CRC) silently loses acked txns | INV-01 E-NEW-A `count` | D |
| **D2** | Current v3 `absent` trace (WAL removed) silently loses acked txns | INV-01 E-NEW-A `absent` | D |
| **D3** | Current v3 `half`/`frame` inside acknowledged range â†’ refusal on multi-frame; silent on single-frame (AR-04) | INV-01 E-NEW-A, AR-04 | D |
| **D4** | Current v3 unknown record type crashes process (AR-09, SC-003) | INV-01 AR-09 | D |
| **D5** | Current v3 refused rw open still mutates `-journal` mtime (AR-05) | INV-01 AR-05 | D |
| **D6** | Dual-slot in one 4 KiB unit: 21/59 combos silently lose (SC-015) | INV-01 SC-015 | D |
| **D7** | Full-image protocol sufficient but ~1 GiB/1 KiB update, 3 barriers/txn (SC-016..019) | INV-01 SC-016..019 | D |
| **D8** | No device-level fault injection ever run (SC-014) | INV-01 SC-014 | D |
| **D9** | Managed wrapper cannot fix native defect; can only report tri-state honestly (SC-020..022) | INV-01 D-09 Â§4 | D |

## 6. Unresolved properties (from INV-01, preserved)

| Id | Property | Source | Kind |
|---|---|---|---|
| **U1** | F-S64W-01 definition not found; refusal-before-mutation invariant preserved under O-3 | INV-01 D-13, D-15 Â§3 | U |
| **U2** | R1-04 open | INV-01 D-13, D-15 Â§3 | U |
| **U3** | H1 open | INV-01 D-13, D-15 Â§3 | U |
| **U4** | FC-4 whole-family rollback detection requires external anchor (SC-017) | INV-01 D-15 Â§2.1 | U |

## 7. Explicitly excluded (no claim made)

| Id | Property | Source | Kind |
|---|---|---|---|
| **X1** | Detection of arbitrary whole-family rollback without external evidence | INV-01 D-15 Â§2.1, SC-017 | X |
| **X2** | Restoration of arbitrarily deleted bytes | INV-01 D-09 Â§3.5 | X |
| **X3** | Total device/volume loss survival | INV-01 D-09 Â§3.5 | X |
| **X4** | Adversaries with write access to all members (CRC32C unkeyed) | INV-01 D-03 Â§4 | X |
| **X5** | Non-cooperating lock bypassers | INV-01 D-03 Â§3 E5 | X |
| **X6** | Power-loss durability without E1â€“E3 device qualification | INV-01 SC-014 | X |

## 8. Mapping to CONTRACT-01 claims (for challenge tracking)

Each CONTRACT-01 assertion A1â€“A12 will be challenged against the independent
requirements R1, O-1..O-8, FC-1..FC-4, environmental E1..E7, and demonstrated
properties D1..D9. The qualification must show whether each assertion is
supported, contradicted, or unresolved by the independent evidence.