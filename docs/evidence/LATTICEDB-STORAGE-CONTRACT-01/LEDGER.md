# Execution ledger â€” LATTICEDB-STORAGE-CONTRACT-01

Append-only. No entry is edited, reordered or removed after it is written.
Machine-readable twin: `machine-readable/ledger.jsonl`.

Commission: LATTICEDB-STORAGE-CONTRACT-01 â€” formal architecture and storage
contract **design** commission (design only; no implementation). Authorized by the
owner on 2026-12-02 after accepting the PRESERVE-01 terminal disposition.

## Entry index

| Entry | Timestamp (local) | Subject |
|---|---|---|
| L-001 | 2026-12-02T11:30 | Commission authorized; scope and constraints recorded |
| L-002 | 2026-12-02T11:40 | Evidence recovered from canonical GitHub baseline and verified (both verifiers) |
| L-003 | 2026-12-02T11:55 | Evidence read: deliverables, owner decision, obligations, findings, machine-readable records |
| L-004 | 2026-12-02T12:10 | Design deliverables D-02â€¦D-12 authored |
| L-005 | 2026-12-02T12:25 | E-CTR-01 declared: bounded analytical model check (budget and stop conditions fixed before execution) |
| L-006 | 2026-12-02T12:35 | E-CTR-01 executed; results recorded |
| L-007 | 2026-12-02T12:45 | Deliverables D-13â€¦D-15 authored; machine-readable contract and traceability written |
| L-008 | 2026-12-02T13:00 | D-16 terminal report; manifest sealed; disposition recorded; commission stopped |

## Entries

### L-001 â€” Commission authorized and scoped

Owner authorization received 2026-12-02: LATTICEDB-STORAGE-CONTRACT-01 as a formal
architecture and storage contract **design** commission. Binding inputs: the
INV-01 evidence at `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`
(main @ `71c9104`, tree `dca20a82`); disposition A (upstream-owned native boundary
extension); R1 mandatory; O-1â€¦O-8 binding; FC-1â€¦FC-4 distinguished; no
whole-family-rollback detection claim without independently trusted external
evidence.

Scope constraints honored throughout: no changes to canonical source repositories
(LatticeDBSharp, upstream LatticeDB, Andirit, all others); no native storage
implementation; no production format changes; no upstream fork or submission; no
package publication; no Andirit remediation. Read-only source inspection and
isolated, bounded analytical experiments are permitted; every experiment budget is
declared before execution. This commission produces design documents only.

Working copy: `<solo>\LATTICEDB-STORAGE-CONTRACT-01`,
git branch `main`, no remote (no publication authorized for this commission).

### L-002 â€” Evidence recovered and verified

Cloned the canonical URL into a disposable scratch area
(`C:\Windows\Temp\opencode\contract-01\evidence-clone`) and verified:

- branch `main`; commit `71c91043b5bf26937217c290cee754bb081be39d` â€” **matches** the
  declared baseline; tree `dca20a8210f417e2554f875bd8c2fa8a820fd921` â€” **matches**;
- `git fsck --full` clean (exit 0); 12 commits;
- `tools/verify-sealed-integrity.py` â†’ `RESULT: PASS`, exit 0 (49 immutable sealed
  files match; ledgers L-001â€¦L-022 insertion-only vs the sealed `f589990` baseline;
  twins consistent);
- `tools/verify-sealed-blobs.py` â†’ `RESULT: PASS`, exit 0 (all 49 sealed-manifest
  digests explained by the `f589990` blob: 33 raw, 16 CRLF form of the LF blob; all
  immutable blobs byte-identical `f589990`â†’HEAD).

Baseline verification was completed **before** any design work commenced, as
required. Recorded in `docs/D-01-evidence-admission-and-baseline-verification.md`.

### L-003 â€” Evidence read

Read from the verified clone: `docs/D-01â€¦D-15` and `docs/PRESERVE-01-terminal-report.md`
of INV-01; `STORAGE-CORRECTNESS-CONTRACT.md` (draft S-01â€¦S-09); `RECOVERY.md`;
`machine-readable/RECOVERY-POINT.json`, `ledger.jsonl`, `evidence-manifest.json`,
`evidence-manifest-2.json`, `bundle-receipt.json`; `experiments/e-new-a-results.json`.
Read from the canonical LatticeDBSharp checkout (read-only) for prior findings:
`docs/latticedbsharp-refresh-strategic-checkpoint-01/FINDINGS-REGISTER.md`
(SC-001â€¦SC-026). Read-only source inspection of upstream v0.18.1 storage layout
constants (`wal.zig: FRAME_SIZE=4096, WalHeader block 4096 B, WalFrameHeader 32 B;
page_size 4096`) to ground the design in real on-disk sizes.

No requirement was reconstructed by inference: every requirement cited in D-02 is
traced to a named source (owner decision record, draft contract, findings register,
INV-01 deliverable, or the owner's commission text).

### L-004 â€” Design deliverables D-02â€¦D-12 authored

Requirements traceability matrix (D-02, every requirement traced to an admitted
source), failure model and environmental assumptions with guarantee classes
(D-03), candidate architecture comparison selecting ALT-2 two-domain boundary
evidence over ALT-1/3/4/5/6 (D-04), counterexamples CE-1â€¦CE-10 and the rejected
register (D-05), recommended architecture (D-06), normative contract with
INV-1â€¦INV-5, error taxonomy -20â€¦-25 and the three-verdict model (D-07), state
machine and transition table with concrete failure traces (D-08), persistence
ordering and tri-state acknowledgement (D-09), recovery and refusal semantics
(D-10), compatibility/migration (D-11), performance and implementation impact
(+1 fsync, +96 B per commit; no full-image writes) (D-12).

### L-005 â€” E-CTR-01 declared before execution

Bounded analytical experiment declared with budget and stop conditions **before**
running: independent Python model of the D-10 recovery verdict (ALT-2), written
from the contract text only â€” no production LatticeDB code involved; fixed corpus
of exactly 12 damage cases (the six E-NEW-A traces plus evidence-torn,
generation-mismatch, and beyond-boundary variants); single pass; stop on first
contract violation. No real stores touched; no engine invoked.

### L-006 â€” E-CTR-01 executed: PASS, 12/12, zero silent loss

`experiments/e-ctr-01-results.json`: all 12 cases pass. `count` lowered with
recomputed CRC â†’ COMPLETE (boundary names the frame; count advisory). `wal
absent` / `evidence absent` / torn evidence / generation mismatch â†’ REFUSED
-21. Damage inside `[0,B]` â†’ REFUSED -20; unknown record type â†’ -22 (typed,
never a crash). No case produced silent loss of an acknowledged transaction.
This validates the verdict model at design stage only; it is not qualification
of any implementation.

### L-007 â€” D-13â€¦D-15 authored; machine-readable records written

Independent qualification architecture (D-13): oracles O-LEDGER/O-REPLAY/
O-BOUNDARY/O-MUTATION independent of the engine; test classes Q-R1, Q-B1, Q-M1,
Q-RO1, Q-ACK1, Q-CK1, Q-WAL, Q-FAM, Q-LEG1, Q-DEV, Q-N1, Q-REP, Q-C1; R1 evidence
required independent of production recovery; negative controls must be able to
fail. Residual findings and prerequisites (D-14): AR-01â€¦AR-12, SC-001â€¦SC-026,
F-S64W-01, R1-04, H1 all preserved OPEN â€” none closed; qualifications Q-1â€¦Q-7.
Machine-readable D-15: `machine-readable/contract.json` +
`machine-readable/traceability.jsonl`.

### L-008 â€” Terminal report D-16; manifest sealed; disposition B; commission stopped

Owner decision package and sealed terminal report written (D-16). Hash manifest
`machine-readable/evidence-manifest.json` generated over every file of this
commission except itself. Source repositories re-verified untouched. Terminal
disposition **B â€” CONTRACT DESIGN COMPLETE WITH EXPLICIT QUALIFICATIONS**;
recommended for independent qualification (D-13); no implementation
authorization, no finding closure. Commission stopped; awaiting owner review.
