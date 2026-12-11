# D-16 â€” Owner decision package and sealed terminal report

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-16
**Status:** sealed terminal report. The commission stops here and awaits owner
review. A successful design disposition is **not** implementation
authorization, independent qualification, or finding closure.

## 1. Decision package for the owner

| Item | Content |
|---|---|
| Recommended contract | ALT-2 â€” native, upstream-owned **two-domain boundary evidence** (WAL v4 + separate `P-wal.evidence`), D-06â€¦D-11 |
| Why | the only candidate that satisfies R1 under FC-2/FC-3 (complete history or typed refusal, never silent loss) with a tail-shape-independent verdict, at +1 fsync and +96 B per commit (D-04, D-05, D-12) |
| Key semantics | tri-state acknowledgement (D-09); authoritative boundary from two-domain evidence only (D-07 Â§4); refusal-before-mutation (D-10 Â§3); readability/consistency/completeness reported separately, open never certifies completeness (D-07 Â§9) |
| Qualifications | Q-1â€¦Q-7 in D-14 Â§2 â€” notably **FC-4 not addressed** (needs external trusted evidence) and **power-loss claims environmental** until device-level qualification runs (SC-014) |
| Findings | AR-01â€¦AR-12, SC-001â€¦SC-026, F-S64W-01, R1-04, H1 â€” **all unchanged, none closed** (D-14 Â§1) |
| Qualification plan | D-13 â€” independent oracles (no production code generating its own expectations), Q-R1â€¦Q-C1 matrix, negative controls Q-N1 |
| Evidence basis | verified INV-01 baseline `71c9104`/`dca20a82` (D-01); both integrity verifiers PASS before design work |
| Experiment | E-CTR-01 â€” 12-case independent model check of the verdict: PASS, no silent loss (ledger L-005/L-006) |
| Constraints honored | no source-repo changes, no implementation, no format change, no fork/submission, no publication, no Andirit remediation (D-14 Â§4) |

## 2. Terminal disposition

> **B â€” CONTRACT DESIGN COMPLETE WITH EXPLICIT QUALIFICATIONS.**
>
> The recommended native storage contract (ALT-2) is complete, normative
> (D-07), traceable to the admitted evidence (D-02, D-15 machine-readable),
> and recommended for independent qualification (D-13). It is complete
> **with** qualifications Q-1â€¦Q-7 (D-14 Â§2): FC-4 rollback detection is
> explicitly out of scope without independently trusted external evidence;
> power-loss durability remains environmental pending device-level fault
> injection; legacy v3 completeness cannot be certified. Disposition A would
> require no such qualifications; D (no sufficient contract) does not apply
> because ALT-2 satisfies R1 within FC-1â€¦FC-3 by design and is falsifiable by
> the Q-R1 matrix.

## 3. Seal

- Ledger: L-001â€¦L-008 (append-only; twins `LEDGER.md` / `machine-readable/ledger.jsonl`).
- Hash manifest: `machine-readable/evidence-manifest.json` (sha256 over every
  file of this commission except the manifest itself).
- Canonical working copy: `<solo>\LATTICEDB-STORAGE-CONTRACT-01`,
  branch `main`, no remote (no publication authorized for this commission).
- INV-01 canonical evidence remains at
  `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`
  (main @ `71c9104`), untouched by this commission.

**Stop.** Awaiting owner review.
