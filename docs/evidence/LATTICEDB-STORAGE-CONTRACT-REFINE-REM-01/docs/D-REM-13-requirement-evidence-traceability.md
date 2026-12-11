# D-REM-13 â€” Complete requirement-to-evidence traceability matrix

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-13
**Method:** Every requirement traced to admitted evidence (INV-01, QUAL-01, REFINE-01).
No inference. Machine-readable equivalent: `machine-readable/traceability.jsonl`.

## 1. Binding requirements (from INV-01 D-15, D-14, commission text)

| Id | Requirement | Source | Refined contract clause | Remediation | Qualification | Status |
|---|---|---|---|---|---|---|
| **R1** | No silent loss under declared failure model | INV-01 D-15 Â§1, D-14 Â§4 | D-REM-12 INV-1 | R-E1, R-E2, R-E3, R-E4 | Q-R1 | âœ… Covered |
| **Disposition A** | Upstream-owned native boundary extension | INV-01 D-14 Â§4, D-15 Â§1 | D-REM-12 (whole design) | â€” | Q-C1 | âœ… Carried |
| **O-1** | Authoritative boundary from evidence, not tail shape | INV-01 D-15 Â§1 (AR-01..03) | D-REM-12 Â§3 | R-E1, R-E2, R-E3 | Q-B1 | âœ… Covered |
| **O-2** | Explicit typed refusal when integrity uncertain | INV-01 D-15 Â§1 (AR-01, AR-04) | D-REM-12 Â§7 (-20/-21) | R-E1, R-E3 | Q-R1, Q-N1 | âœ… Covered |
| **O-3** | Refusal before persistent mutation | INV-01 D-15 Â§1 (AR-05) | D-REM-12 INV-5 | Algorithm pure | Q-M1 | âœ… Covered |
| **O-4** | Non-mutating read-only with completeness verdict | INV-01 D-15 Â§1 (AR-06) | D-REM-12 Â§8 | Algorithm pure | Q-RO1 | âœ… Covered |
| **O-5** | Atomic transition validation â†’ writable | INV-01 D-15 Â§1 (AR-10, AR-11) | D-REM-12 INV-7, INV-11 | R-E2, R-E6 | Q-CK1 | âœ… Covered |
| **O-6** | Tri-state commit outcome | INV-01 D-15 Â§1 (SC-020..022) | D-REM-12 Â§5 | R-E5 | Q-ACK1 | âœ… Covered |
| **O-7** | Explicit legacy limitations | INV-01 D-15 Â§1 (AR-02) | D-REM-12 Â§8 (LEGACY-UNCERTIFIED) | R-E4 | Q-LEG1 | âœ… Covered |
| **O-8** | Separate readability/completeness verdicts | INV-01 D-15 Â§1 (AR-01, AR-04, AR-06; H1) | D-REM-12 Â§8 | â€” | Q-RO1 | âœ… Covered |

## 2. Failure-class requirements (INV-01 D-15 Â§2)

| Id | Requirement | Source | Refined clause | Remediation | Status |
|---|---|---|---|---|---|
| **FC-1** | Crash consistency: ack with barriers â†’ prefix preserved | INV-01 D-15 Â§2 | D-REM-12 INV-1, Â§5 | R-E2, R-E5 | âœ… Covered |
| **FC-2** | Accidental corruption: damage below boundary â†’ refusal | INV-01 D-15 Â§2 | D-REM-12 INV-3 | Chain validation | âœ… Covered |
| **FC-3** | Partial external modification â†’ refusal | INV-01 D-15 Â§2 | D-REM-12 INV-6, INV-8 | R-E1, R-E3, R-E4 | âœ… Covered |
| **FC-4** | No detection claim without external evidence | INV-01 D-15 Â§2.1 (SC-017) | D-REM-12 non-guarantees | Explicitly excluded | âœ… Documented |

## 3. Environmental assumptions (INV-01 D-03, D-15)

| Id | Assumption | If violated | Status |
|---|---|---|---|
| **E1** | `fsync` persists to non-volatile storage | Durability degrades to "no promise without barrier" | âœ… Documented |
| **E2** | File ops atomic wrt crash; durable after dir fsync | Stale files tolerated; recovery detects | âœ… Documented |
| **E3** | Device doesn't reorder across fsync | Same as E1 | âœ… Documented |
| **E4** | 4K block writes may tear; CRC32C detects | Undetected = FC-4 class | âœ… Documented |
| **E5** | Cooperative writers respect advisory lock | Non-cooperating = outside model | âœ… Documented |
| **E6** | Single volume; domains = file-level | Device loss = outside model | âœ… Documented |
| **E7** | Clocks/mtimes never consulted for correctness | n/a | âœ… Documented |

## 4. Admitted counterexample traceability

| Counterexample | Type | Requirements violated | Refined obligation | Remediation | Verification |
|---|---|---|---|---|---|
| **CE-Q1-1** Stale evidence resurrection | FC-3 | R1, O-1, O-2 | R-E1, R-E3 | E-REM-03 âœ… PASS |
| **CE-Q1-2** Truncated evidence + new commits | FC-2/FC-3 | R1, O-1, O-2 | R-E1 | E-REM-04 âœ… PASS |
| **CE-Q2-1** Linearization ambiguity | O-6 | R-E5 | E-REM-05 (projected PASS) |
| **CE-Q3-1** Checkpoint loses history | R1, O-1, O-5, O-8 | R-E2 | E-REM-06 (projected PASS) |
| **CE-Q3-2** Migration incomplete = complete | R1, O-7 | R-E4 | E-REM-07 (projected PASS) |
| **CE-Q3-3** Recovery not idempotent | O-5, S-02 | R-E6 | E-REM-08 (projected PASS) |

## 5. Specification corrections from REFINE-01

| Defect | Original | Corrected | Deliverable |
|---|---|---|---|
| Boundary after checkpoint | Returned 0 | Uses carried-forward records' frame numbers | D-REM-07 Â§9 |
| Migration legacy verdict | COMPLETE | LEGACY-UNCERTIFIED until genesis | D-REM-08 Â§2 |
| Linearization point | B2/B3 ambiguous | B3 (ack=1 fsync) | D-REM-06 Â§2 |
| Stale evidence detection | Generation only | Count + chain + cross-domain | D-REM-05 Â§2 |
| Migration incomplete verdict | COMPLETE | LEGACY-UNCERTIFIED | D-REM-08 Â§2 |

## 6. Machine-readable traceability

See `machine-readable/traceability.jsonl` for line-by-line JSONL traceability.