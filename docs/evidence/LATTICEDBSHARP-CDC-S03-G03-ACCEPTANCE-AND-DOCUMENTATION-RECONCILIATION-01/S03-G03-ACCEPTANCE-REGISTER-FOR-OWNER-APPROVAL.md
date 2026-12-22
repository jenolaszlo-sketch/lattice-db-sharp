# S03/G03 Acceptance Register — FOR OWNER APPROVAL

**Commission:** LATTICEDBSHARP-CDC-S03-G03-ACCEPTANCE-AND-DOCUMENTATION-RECONCILIATION-01
**Purpose:** Submit the proposed reconciled S03/G03 acceptance register for **explicit owner approval** (gate AR-G08). IA-F-01 remains **unresolved** until the owner approves, amends, rejects, or defers. Silence, commission completion, or inferred preference do **not** constitute approval.

---

## 1. Recovered historical sources (AR-D04 / AR-D05)

| # | Source | Location | Authority | Stage/scope |
|---|--------|----------|-----------|-------------|
| S1 | Recovered Qualification Ledger | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R03-RECOVERED-QUALIFICATION-LEDGER.md` | Authoritative (recovered charter) | Defines S01/G01, S02/G02, **S03/G03 = "Preservation & Publication"** (S03-01..S03-04) |
| S2 | Recovered Implementation & Qualification Register | `…/D-R08-RECOVERED-IMPLEMENTATION-QUALIFICATION-REGISTER.md` | Authoritative (recovered register) | S03-01 release evidence; S03-02 NuGet readiness; S03-03 owner publication auth; S03-04 Andirit baseline |
| S3 | Owner Handoff & Continuation Decision | `…/D-R10-OWNER-HANDOFF-AND-CONTINUATION-DECISION.md` | Authoritative (owner handoff) | Next commissions: native unblock → G02 qualification → release |
| S4 | Executed S03/G03 qualification report | `S03-G03_QUALIFICATION_REPORT.md` (repo root, commit `a6c05af`) | Descriptive (executed artifact) | Commission `LATTICEDBSHARP-CDC-S03-G03-HOSTED-QUALIFICATION-01`, branch `cdc/v3-managed-implementation-s03`, **managed CDC public API** scope |
| S5 | Investigation / remediation / assurance chain | commits `47ab79b`, `9db0218`, `0efdbcd` | Authoritative (subsequent commissions) | Root-cause, corrective, independent-assurance of the managed CDC scope |
| S6 | Product roadmap | `docs/roadmap.md` | Descriptive | Product Phases 0–4 (not commission stage gates) |

**No recovered source contains an explicit owner amendment redefining S03/G03 from "Preservation & Publication" to "managed CDC public API."** The redefinition occurred implicitly through the commission chain (S4–S5). This is the core of IA-F-01.

## 2. Original-versus-executed scope comparison (AR-D06)

| Aspect | Original charter (S1–S3) | Executed work (S4–S5) | Relationship |
|--------|--------------------------|------------------------|--------------|
| S03 name | Preservation & Publication | Managed CDC public API | **Displaced / repurposed** |
| S03-01 release evidence | Required | Not executed (deferred) | Displaced |
| S03-02 NuGet readiness | Required | Not executed (deferred) | Displaced |
| S03-03 owner publication auth | Required | Not executed (deferred) | Displaced |
| S03-04 Andirit baseline | Required | Not executed (deferred) | Displaced |
| Managed CDC API + hosted qualification | Not in charter | Executed & qualified | **Expanded scope** |
| Native S01/G01 (`684fd053`) | Qualified dependency | Pinned, unchanged | Equivalent |
| Managed S02/G02 (`9425c53`) | Qualified baseline | Preserved | Equivalent |

**Displaced obligations are retained (not deleted) as deferred items AR-13..AR-16.** Publication authorization (S03-03 / AR-15) is explicitly **not** granted by this commission.

## 3. Proposed reconciled S03/G03 acceptance register (AR-D09)

Identifiers prefixed `S03-G03-AR-`. "Inherited" = from a recovered/historical source or predecessor guarantee; "Reconciliation" = newly introduced by this proposal.

### A. Managed CDC public API qualification (executed scope)
| ID | Requirement | Source type | Evidence |
|----|-------------|-------------|----------|
| S03-G03-AR-01 | Managed CDC public API surface (EnrollCdc, GetCdcStatus, GetCdcAnchor, AuditCdc, VerifyCdcToken, ReadCdc, TrimCdc, token helpers) implemented and qualified | Inherited (executed S4) | 69/69 IntegrationTests; public API analyzer clean |
| S03-G03-AR-02 | CDC enrollment requires file-backed storage under the pinned native revision | Reconciliation | README + XML docs; IW-01/IW-02 |
| S03-G03-AR-03 | In-memory enrollment is predictably rejected via the public exception contract | Reconciliation | IW-01 (Protocol/-16) |
| S03-G03-AR-04 | Public `LatticeCdcException` contract (Error, Operation, NativeCode) | Inherited (F-02 closure) | Defect-injection discrimination |
| S03-G03-AR-05 | Database creation (`Create=true`) vs reopen (no `Create`) semantics | Reconciliation | IW-03/IW-04 |
| S03-G03-AR-06 | Durable CDC state survives close/reopen across a process boundary | Inherited (IW-05) | Process-boundary replay |
| S03-G03-AR-07 | NC07 lease lifecycle controls | Inherited (S02) | NC07 tests |
| S03-G03-AR-08 | Cross-platform hosted qualification (linux-x64, win-x64, osx-arm64) | Inherited (run 50860938197) | 4/4 jobs success |
| S03-G03-AR-09 | Native dependency pinned to `684fd053…` (S01/G01), unchanged | Inherited | upstream.json + Directory.Build.props |

### B. Preserved predecessor guarantees
| ID | Requirement | Source type | Evidence |
|----|-------------|-------------|----------|
| S03-G03-AR-10 | F-02 public-exception closure independently demonstrated | Inherited (assurance) | Defect injection |
| S03-G03-AR-11 | 18 historical failures reconciled (17 in-memory + 1 missing-Create) | Inherited (investigation) | IA-D06 |
| S03-G03-AR-12 | 39 independent witness assertions pass | Inherited (assurance) | IW-01..IW-07 replay |

### C. Displaced original obligations — RETAINED, DEFERRED (not deleted)
| ID | Requirement (charter) | Source type | Disposition |
|----|------------------------|-------------|-------------|
| S03-G03-AR-13 | Release qualification evidence package (S03-01) | Inherited (charter) | **Deferred** to a later release gate |
| S03-G03-AR-14 | NuGet package publication readiness (S03-02) | Inherited (charter) | **Deferred** |
| S03-G03-AR-15 | Owner authorization for publication (S03-03) | Inherited (charter) | **Deferred — explicit owner authorization required; NOT granted here** |
| S03-G03-AR-16 | Downstream Andirit dependency baseline (S03-04) | Inherited (charter) | **Deferred** |

### D. Native dependency residual obligations (separately owned)
| ID | Requirement | Source type | Owner |
|----|-------------|-------------|-------|
| S03-G03-AR-17 | Document native enrollment preconditions (F-03 / IA-F-04) | Reconciliation | Native reconciliation commission |
| S03-G03-AR-18 | Activate & qualify dormant `tests/cdc_abi.c` (IA-F-03) | Reconciliation | Native reconciliation commission |
| S03-G03-AR-19 | Review native `PROTOCOL(-16)` error mapping | Reconciliation | Native reconciliation commission |

### E. Remaining compatibility qualification
| ID | Requirement | Source type |
|----|-------------|-------------|
| S03-G03-AR-20 | Managed/native compatibility qualification (`LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01`) | Reconciliation |

### F. Governance separations (closing one does not close others)
| ID | Separation |
|----|------------|
| S03-G03-AR-21 | Technical qualification ≠ formal G03 owner acceptance |
| S03-G03-AR-22 | Formal G03 acceptance ≠ canonical integration authorization |
| S03-G03-AR-23 | Canonical integration ≠ package publication ≠ S04/G04 commencement |

## 4. Unresolved historical ambiguities

1. No explicit owner amendment redefining S03/G03 scope was recovered. The proposal asks the owner to ratify the executed scope and the disposition of the displaced Preservation/Publication obligations.
2. Whether the charter's S03/G03 (Preservation & Publication) should be renumbered to a later stage (e.g., S04) or retained as deferred S03 items is an owner governance decision.

## 5. Explicit consequences of approving the proposed register

- The executed managed CDC public API scope becomes the ratified S03/G03 technical baseline.
- Preservation/Publication obligations remain **open and deferred** (AR-13..AR-16); they are **not** waived.
- Publication (AR-15), canonical integration (AR-22), and S04/G04 (AR-23) each still require separate explicit owner authorization.
- Native residuals (AR-17..AR-19) remain owned by the native reconciliation commission.
- Formal G03 acceptance still requires the subsequent compatibility qualification (AR-20) and owner review (AR-21).

## 6. Owner decision (AR-D11) — APPROVED

**Decision: APPROVE AS PROPOSED.**
**Recorded:** 2026-12-22, via the commission's mandatory owner approval gate (AR-G08), as an explicit owner selection ("Approve as proposed").

**Scope of approval:** The owner explicitly approved the proposed reconciled S03/G03 acceptance register (S03-G03-AR-01..AR-23) as proposed. This ratifies the executed managed-CDC public-API scope as the S03/G03 technical baseline and retains the charter's displaced Preservation & Publication obligations (S03-G03-AR-13..AR-16) as **deferred, not waived**.

**Consequences:**
- IA-F-01 is **closed** with explicit owner approval recorded.
- Publication authorization (S03-G03-AR-15), canonical integration (AR-22), and S04/G04 commencement (AR-23) are **NOT** granted by this approval; each still requires separate explicit owner authorization.
- Native residuals (S03-G03-AR-17..AR-19) remain owned by the native reconciliation commission.
- Formal G03 acceptance still requires the subsequent compatibility qualification (S03-G03-AR-20) and owner review (AR-21).
