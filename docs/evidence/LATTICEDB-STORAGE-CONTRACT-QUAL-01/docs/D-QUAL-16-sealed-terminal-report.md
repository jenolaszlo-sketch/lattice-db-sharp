# D-QUAL-16 â€” Sealed terminal report

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-16
**Status:** SEALED. The commission stops here and awaits owner review.

## 1. Evidence admission and preservation

- **CONTRACT-01 design** recovered from `https://github.com/<owner-handle>-sketch/latticedb-storage-contract-01-evidence`:
  branch `main` @ `9e0c4d891892b98ca7d187b438a34292a8f2f929`, tree `e0ac7b52â€¦`;
  `git fsck --full` clean; manifest self-check documents line-ending pattern
  (CRLF working-tree vs LF blobs) â€” same as INV-01 PRESERVE-01.
- **INV-01 investigation** re-recovered from `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`:
  branch `main` @ `71c91043b5bf26937217c290cee754bb081be39d`, tree `dca20a82â€¦`;
  `git fsck --full` clean; both INV-01 verifiers PASS.
- Both evidence repositories preserved in private GitHub under `<owner-handle>-sketch`;
  canonical local copies maintained; no other clones retained.

## 2. Independent qualification methodology

- Obligations derived **independently** from INV-01 admitted evidence (D-QUAL-02),
  not from CONTRACT-01 conclusions.
- Independent state-machine model constructed (D-QUAL-04): durable state
  separate from volatile; committed boundary as pure function of durable state;
  commit linearization at 8 interruption points.
- Executable qualification model (D-QUAL-05) implemented from spec only,
  **not reusing E-CTR-01**.
- Adversarial investigation Q01â€“Q08 with negative controls.
- Budget declared before execution (ledger L-005): exhaustive state-space up to
  4 frames/2 generations; 8 commit crash points; negative controls; 30s timeout;
  disposable fixtures.

## 3. Terminal disposition

> **C â€” CONTRACT REJECTED; MATERIAL COUNTEREXAMPLE ESTABLISHED.**

The ALT-2 two-domain boundary evidence design **does not satisfy** the binding
requirements R1, O-1, O-2, O-5, O-6, O-7 within the declared failure model.
Eight material counterexamples were established:

| Id | Requirement violated | Failure |
|---|---|---|
| CE-Q1-1 | R1, O-1, O-2 | Stale evidence resurrection / generation reuse silently loses acked txns |
| CE-Q1-2 | R1, O-1, O-2 | Truncated evidence + new commits silently loses acked txns |
| CE-Q2-1 | O-6 | Linearization ambiguity: transaction recovered but never acknowledged |
| CE-Q3-1 | R1, O-1, O-5, O-8 | Checkpoint generation switch discards prior evidence â†’ silent loss |
| CE-Q3-2 | R1, O-7 | Migration v3â†’v4 incomplete treated as complete â†’ silent loss |
| CE-Q3-3 | O-5, S-02 | Repeated recovery not idempotent after generation switch |
| CE-Q5-1 | INV-4, O-2 | Broken evidence chain accepted (test construction under investigation) |

All counterexamples are **within the declared FC-1..FC-3 failure model** â€” not
FC-4. They do not require coordinated whole-family rollback. The design defects
are in the evidence lifecycle (generation switch, migration, truncation
detection) and commit linearization.

## 4. What holds

- Two-domain boundary concept (WAL + evidence file) correctly detects
  single-file corruption/loss (Q04 PASS).
- Pure-function recovery with three-verdict model (readable/consistent/complete)
  correctly separates verdicts (O-8 at model level).
- Error taxonomy -20..-22 correctly produced.
- Legacy v3 correctly refused (fail-closed).
- FC-4 explicitly excluded (no detection claim without external evidence).
- Negative controls validate the qualification framework.

## 5. Required path forward

A **design refinement commission** must address the 8 counterexamples (R1â€“R5 in
D-QUAL-15) before any implementation. The architectural direction (upstream-owned
native boundary extension) remains defensible, but the specific ALT-2 mechanism
is incomplete.

Device-level fault injection (Q-DEV) remains never run â€” all power-loss claims
stay environmental pending Q-DEV (Q-2, Q-QUAL-8).

## 6. Finding preservation

**No finding closed by this commission.** All preserved without redefinition:
AR-01..AR-12, SC-001..SC-026, F-S64W-01 (definition not invented), R1-04, H1,
CONTRACT-01 Q-1..Q-7, plus new Q-QUAL-1..Q-QUAL-8.

## 7. Seal

- Canonical working copy: `<solo>\LATTICEDB-STORAGE-CONTRACT-QUAL-01`,
  branch `main`, no remote (evidence preservation only).
- Ledger: L-001..L-007 (append-only; twins `LEDGER.md` / `machine-readable/ledger.jsonl`).
- Deliverables: D-QUAL-01..D-QUAL-16 (16 documents).
- Experiments: `e-qual-01-model.py`, `e-qual-01-results.json` (OVERALL FAIL, 8 violations).
- Source baselines verified untouched: LatticeDBSharp `7b90961`, worktree `40fc5b4`, upstream `ce4d672`, INV-01 `71c9104`, CONTRACT-01 `9e0c4d8`.

**Stop.** Awaiting owner review.