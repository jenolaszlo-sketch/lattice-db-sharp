# Execution ledger â€” LATTICEDB-STORAGE-CONTRACT-QUAL-01

Append-only. No entry is edited, reordered or removed after it is written.
Machine-readable twin: `machine-readable/ledger.jsonl`.

Commission: LATTICEDB-STORAGE-CONTRACT-QUAL-01 â€” independent design qualification
of the CONTRACT-01 storage contract (disposition B). Authorized by the owner on
2026-12-02 after accepting the CONTRACT-01 terminal disposition.

## Entry index

| Entry | Timestamp (local) | Subject |
|---|---|---|
| L-001 | 2026-12-02T13:15 | Commission authorized; scope and constraints recorded |
| L-002 | 2026-12-02T13:25 | CONTRACT-01 evidence admitted and preserved to private GitHub; line-ending discrepancy documented |
| L-003 | 2026-12-02T13:35 | INV-01 evidence re-recovered and verified from its canonical private remote |
| L-004 | 2026-12-02T13:45 | Independent requirements/obligations matrix derived from admitted evidence (not from CONTRACT-01 conclusions) |
| L-005 | 2026-12-02T14:00 | Independent state-machine model constructed (D-QUAL-01) |
| L-006 | 2026-12-02T14:15 | Q01â€“Q08 adversarial investigation executed with negative controls |
| L-007 | 2026-12-02T14:30 | Deliverables authored; traceability sealed; terminal disposition issued; stop |

## Entries

### L-001 â€” Commission authorized and scoped

Owner authorization received 2026-12-02: LATTICEDB-STORAGE-CONTRACT-QUAL-01 as an
**independent design qualification** commission. Binding inputs: the CONTRACT-01
design (disposition B, private repo `<owner-handle>-sketch/latticedb-storage-contract-01-evidence`),
the INV-01 investigation (private repo `<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`),
and the owner's qualification commission text Â§1â€“Â§8.

Scope constraints honored throughout:
- Treat ALT-2 as an unproven candidate; do not inherit design author's conclusions
- Derive obligations independently from admitted investigation evidence
- Distinguish requirements, environmental assumptions, design assertions, demonstrated properties, unresolved properties, explicitly excluded failure classes
- No implementation, no source changes, no finding closure, no upstream submission, no package publication
- No modification of Andirit, its storage integration, native libraries, or managed wrappers
- Single canonical working copy on `main`; no remote for this commission (evidence preservation only)

Working copy: `<solo>\LATTICEDB-STORAGE-CONTRACT-QUAL-01`,
git branch `main`, no remote.

### L-002 â€” CONTRACT-01 evidence admitted and preserved

Cloned the CONTRACT-01 canonical repository
(`https://github.com/<owner-handle>-sketch/latticedb-storage-contract-01-evidence`)
into a disposable scratch area and verified:

- Branch `main`; commit `9e0c4d891892b98ca7d187b438a34292a8f2f929` â€” **matches** the
  declared baseline; tree `e0ac7b520bea5cb91dd646ec3e88cb847649085d` â€” **matches**;
- `git fsck --full` clean (exit 0); 1 commit;
- **Manifest self-check over the clone's working tree (LF line endings): 21 files, all 21
  FAIL the manifest digest check** â€” the manifest was generated over the CRLF
  working-tree bytes of the canonical local copy (Windows `core.autocrlf=true`),
  while the Git blobs and the fresh clone contain LF-normalized bytes. This is
  the same line-ending pattern documented in INV-01 PRESERVE-01: the manifest
  records **working-tree digests**, not canonical blob digests.
- Ledger twins agree: `machine-readable/ledger.jsonl` L-001..L-008 (8 entries);
  `LEDGER.md` index lists L-001..L-008 (8 entries); twins consistent.
- 15 deliverables D-01â€¦D-16 present (D-15 is `machine-readable/contract.json` +
  `machine-readable/traceability.jsonl`).

**Line-ending discrepancy documented for the seal record:**
The CONTRACT-01 manifest (`machine-readable/evidence-manifest.json`) contains
SHA-256 digests of the CRLF working-tree files. The canonical Git blobs are
LF-normalized. A proper seal verification must compare against the **canonical
LF blobs**, not the working-tree bytes. This is recorded in
`docs/D-01-evidence-admission-and-baseline-verification.md` of this commission.

Private GitHub repository created and verified:
`https://github.com/<owner-handle>-sketch/latticedb-storage-contract-01-evidence`
(private, default branch `main`, sole branch). The canonical local copy remains
the only local clone.

### L-003 â€” INV-01 evidence re-recovered and verified

Cloned the INV-01 canonical repository
(`https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`)
into a disposable scratch area and verified:

- Branch `main`; commit `71c91043b5bf26937217c290cee754bb081be39d` â€” matches the
  declared INV-01 baseline; tree `dca20a8210f417e2554f875bd8c2fa8a820fd921`;
- `git fsck --full` clean (exit 0); 12 commits;
- `tools/verify-sealed-integrity.py` â†’ PASS (exit 0): 49 immutable sealed files
  match; ledgers L-001â€¦L-022 insertion-only; twins consistent;
- `tools/verify-sealed-blobs.py` â†’ PASS (exit 0): all 49 sealed-manifest digests
  explained by the `f589990` blob (33 raw, 16 CRLF-form of LF blob); all 49
  immutable blobs byte-identical `f589990`â†’HEAD.

INV-01 evidence is admitted as authoritative for this qualification. No
requirement is reconstructed by inference; every requirement cited in D-02 is
traced to INV-01 deliverables, the owner decision record, or the commission text.

### L-004 â€” Independent requirements/obligations matrix derived from admitted evidence (D-QUAL-02)

Every requirement traced to INV-01 admitted sources (D-01 of this commission).
Nothing taken from CONTRACT-01 conclusions. Distinguishes: requirements (R),
environmental assumptions (E), design assertions (A), demonstrated properties (D),
unresolved properties (U), explicitly excluded failure classes (X). R1, O-1..O-8,
FC-1..FC-4, E1..E7, A1..A12, D1..D9, U1..U4, X1..X6 all mapped with source
and kind. This matrix is the backbone for all subsequent qualification.

### L-005 â€” Independent state-machine model constructed (D-QUAL-04)

Durable state separate from volatile; committed boundary B as pure function of
durable state; 8-step commit linearization; recovery as pure function;
read-only inspection identical to recovery; writable recovery requires
authorization consuming live inspection token. Negative states defined for
negative controls. Model written from INV-01 obligations, not from CONTRACT-01
conclusions.

### L-006 â€” E-QUAL-01 declared before execution

Bounded adversarial experiment declared with budget and stop conditions **before**
running: independent Python model of the D-QUAL-04 recovery function (not
reusing E-CTR-01); exhaustive state-space up to 4 frames/2 generations; 8
commit crash points; Q01â€“Q08 adversarial cases; negative controls NC1â€“NC6;
30s timeout; disposable fixtures; process-tree termination on timeout. Stop
condition: first unresolvable contradiction to R1/O-1..O-8.

### L-007 â€” E-QUAL-01 executed: OVERALL FAIL, 8 material counterexamples

`experiments/e-qual-01-results.json`: 8 experiments Q01â€“Q08, 47 cases total.
**OVERALL FAIL** with 8 violations:
- CE-Q1-1: generation reuse / stale evidence resurrection (silent loss)
- CE-Q1-2: truncated evidence + new commits (silent loss)
- CE-Q2-1: crash at step 8 (linearization ambiguity)
- CE-Q3-1: checkpoint generation switch loses history (silent loss)
- CE-Q3-2: migration v3â†’v4 incomplete treated as complete (silent loss)
- CE-Q3-3: repeated recovery not idempotent after switch
- CE-Q5-1: broken evidence chain accepted (test under investigation)
All counterexamples within declared FC-1..FC-3 failure model â€” not FC-4.
Negative controls NC1â€“NC4 all detected introduced defects (framework sound).

### L-008 â€” Deliverables authored; traceability sealed; disposition C; commission stopped

Counterexample catalogue (D-QUAL-06), commit linearization assessment (D-QUAL-07),
checkpoint/lifecycle assessment (D-QUAL-08), refusal-before-mutation (D-QUAL-09),
legacy migration (D-QUAL-10), error contract (D-QUAL-11), negative controls
(D-QUAL-12), requirements traceability (D-QUAL-13), residual qualifications
(D-QUAL-14), implementation readiness (D-QUAL-15), sealed terminal report
(D-QUAL-16). Machine-readable traceability `machine-readable/traceability.jsonl`.
Terminal disposition **C â€” CONTRACT REJECTED; MATERIAL COUNTEREXAMPLE ESTABLISHED**.
No finding closed; all AR-01..AR-12, SC-001..SC-026, F-S64W-01, R1-04, H1,
CONTRACT-01 Q-1..Q-7, plus new Q-QUAL-1..Q-QUAL-8 preserved. Source baselines
verified untouched. Commission stopped; awaiting owner review.