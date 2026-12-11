# D-QUAL-13 â€” Requirements-to-evidence traceability

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-13
**Method:** every requirement from D-QUAL-02 traced to qualification evidence
(experiment, counterexample, or design assessment). No inference.

| Req | Kind | Source | Qualification evidence | Status |
|---|---|---|---|---|
| R1 | R | INV-01 D-15, D-14 | CE-Q1-1, CE-Q1-2, CE-Q3-1, CE-Q3-2, CE-Q5-1 **violate R1** | **VIOLATED** |
| Disposition A | R | INV-01 D-14, D-15 | Design is upstream-owned native (holds) | HOLDS |
| O-1 | R | INV-01 D-15 (AR-01..03) | CE-Q1-1, CE-Q1-2, CE-Q3-1: boundary not authoritative | **VIOLATED** |
| O-2 | R | INV-01 D-15 (AR-01, AR-04) | CE-Q1-1, CE-Q1-2: no refusal, silent loss | **VIOLATED** |
| O-3 | R | INV-01 D-15 (AR-05) | D-QUAL-09: algorithm pure; implementation conditional | CONDITIONAL |
| O-4 | R | INV-01 D-15 (AR-06) | Model provides 3-verdict inspection | HOLDS (model) |
| O-5 | R | INV-01 D-15 (AR-10, AR-11) | CE-Q3-1, CE-Q3-3: checkpoint not atomic, recovery not idempotent | **VIOLATED** |
| O-6 | R | INV-01 D-15 (SC-020..022) | CE-Q2-1: linearization ambiguity | **VIOLATED** |
| O-7 | R | INV-01 D-15 (AR-02) | D-QUAL-10: migration incomplete loses legacy | **VIOLATED** |
| O-8 | R | INV-01 D-15 (AR-01, AR-04, AR-06; H1) | Model separates 3 verdicts; but CE-Q3-1 loses completeness | PARTIAL |
| FC-1 | R | INV-01 D-15 Â§2 | Q02: barrier sequence correct but linearization ambiguous | PARTIAL |
| FC-2 | R | INV-01 D-15 Â§2 | Q04: single-file corruption â†’ refusal (holds) | HOLDS |
| FC-3 | R | INV-01 D-15 Â§2 | Q04: single-file loss â†’ refusal (holds); but CE-Q1-1 is FC-3 | PARTIAL |
| FC-4 | X | INV-01 D-15 Â§2.1 (SC-017) | Explicitly excluded; no counterexample needs FC-4 | EXCLUDED |
| E1â€“E7 | E | INV-01 D-03, D-15 | Environmental; not tested in model | UNTESTED |
| A1â€“A12 | A | CONTRACT-01 | CE-Q1-1..CE-Q5-1 **falsify A1, A3, A4, A9, A10** | **FALSIFIED** |
| D1â€“D9 | D | INV-01 E-NEW-A | Model reproduces D1 (count), D2 (absent), D3 (half/frame), D5 (mtime), D6 (dual-slot) | REPRODUCED |
| U1â€“U4 | U | INV-01 D-13, D-15 | Preserved; not resolved | OPEN |
| X1â€“X6 | X | INV-01 | Explicitly excluded; no claim | EXCLUDED |

## Traceability summary

- **7 requirements VIOLATED** by material counterexamples (R1, O-1, O-2, O-5, O-6, O-7, O-8 partial)
- **6 design assertions FALSIFIED** (A1, A3, A4, A9, A10)
- **1 requirement CONDITIONAL** (O-3: platform-dependent)
- **3 requirements HOLD at model level** (FC-2, FC-3 partial, O-4)
- **Environmental assumptions UNTESTED** (require device-level qualification)
- **All open identifiers PRESERVED** (U1â€“U4)
- **All exclusions MAINTAINED** (X1â€“X6)

**Conclusion:** The ALT-2 design as specified in CONTRACT-01 does **not** satisfy
the binding requirements R1, O-1, O-2, O-5, O-6, O-7 within the declared
failure model. Design refinement is required before implementation.