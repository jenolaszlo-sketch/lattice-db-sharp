# D-QUAL-14 â€” Residual qualifications register

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-14
**Principle:** no finding closed by this commission. All qualifications from
CONTRACT-01 (Q-1..Q-7) preserved, plus new qualifications from this qualification.

## 1. Preserved CONTRACT-01 qualifications

| Id | Qualification | Status |
|---|---|---|
| Q-1 | FC-4 not addressed: no whole-family rollback detection without external evidence | PRESERVED |
| Q-2 | Power-loss durability environmental (E1â€“E3); never device-qualified (SC-014) | PRESERVED |
| Q-3 | Legacy v3 completeness `CANNOT-CERTIFY` | PRESERVED (model refuses) |
| Q-4 | +1 fsync per commit (or batched with reported coarsening) | PRESERVED |
| Q-5 | CRC32C unkeyed; adversaries with write access outside model | PRESERVED |
| Q-6 | Lock is cooperation protocol (E5), not security boundary | PRESERVED |
| Q-7 | E-CTR-01 is design-stage only | PRESERVED |

## 2. New qualifications from this qualification

| Id | Qualification | Source |
|---|---|---|
| **Q-QUAL-1** | **Evidence must be carried forward across generation switches** (checkpoint). Current ALT-2 loses prior evidence â†’ silent loss (CE-Q3-1). | CE-Q3-1 |
| **Q-QUAL-2** | **Evidence truncation must be detected and refused**. Current ALT-2 accepts truncated evidence with valid prefix (CE-Q1-2, CE-Q5-1). | CE-Q1-2, CE-Q5-1 |
| **Q-QUAL-3** | **Migration v3â†’v4 must write a legacy boundary record** and recovery must distinguish migration-incomplete from genuine empty history (CE-Q3-2). | CE-Q3-2 |
| **Q-QUAL-4** | **Linearization point for DURABLE_SUCCESS must be durable**. Current barrier sequence has identical durable state for steps 6â€“8 (CE-Q2-1). | CE-Q2-1 |
| **Q-QUAL-5** | **Evidence chain validation must reject any broken chain** (not accept valid prefix). Current `chain_intact` is correct but test suggests spec ambiguity. | CE-Q5-1 |
| **Q-QUAL-6** | **Checkpoint lifecycle must be re-entrant for evidence domain**. Repeated recovery after generation switch cannot restore prior evidence (CE-Q3-3). | CE-Q3-3 |
| **Q-QUAL-7** | **Platform-specific read-only open flags required for O-3** (mtime non-mutation). Conditional on `O_NOATIME` / Windows read-only flags. | D-QUAL-09 |
| **Q-QUAL-8** | **Device-level fault injection (Q-DEV) still never run**. All power-loss claims remain environmental (Q-2). | SC-014, Q04 |

## 3. Findings preserved without redefinition

| Finding | Status |
|---|---|
| AR-01..AR-12 | PRESERVED â€” none closed |
| SC-001..SC-026 | PRESERVED â€” none closed |
| F-S64W-01 | OPEN â€” definition not invented; refusal-before-mutation invariant preserved |
| R1-04 | OPEN |
| H1 | OPEN |
| Q-1..Q-7 (CONTRACT-01) | PRESERVED |
| Q-QUAL-1..Q-QUAL-8 | NEW â€” must be resolved in design refinement |

## 4. Closure criteria

No finding may be closed by this commission. Closure requires:
- Independent qualification evidence (D-13 oracles Q-R1..Q-C1)
- Implementation demonstrating the property
- Independent review

This commission produces **design-stage counterexamples only** â€” not closure
evidence.