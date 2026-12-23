# NCA-D02 — Mandatory Native Dependency Verification Report (NCA-G01-DEP)

## Gate Disposition: PASS

All mandatory dependency evidence has been independently recovered and verified.

## 6.1 — Native Reconciliation Chain

| Verification Item | Identity | Method | Result |
|---|---|---|---|
| Original native baseline | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | `git rev-parse` | Verified |
| Corrected native fix commit | `8829c1a9f144a59eaf6432c0d76a40f31fe8b943` | `git rev-parse` | Verified |
| Qualified native candidate | `461d4e5b1b2f4ffe40026e836589932d6994a627` | `git rev-parse` | Verified |
| Native reconciliation seal | `3912699d6bb4d3be13326a5324c6fb9a2eddce6e` | `git rev-parse` | Verified |
| Ancestry: 684fd053 → 8829c1a | exit 0 | `merge-base --is-ancestor` | Verified |
| Ancestry: 8829c1a → 461d4e5 | exit 0 | `merge-base --is-ancestor` | Verified |
| Ancestry: 461d4e5 → 3912699 | exit 0 | `merge-base --is-ancestor` | Verified |
| Baseline tree | `f5391c63927a89e053d38cba3e4dee8dff7cb26b` | `rev-parse ^{tree}` | Verified |
| Candidate tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` | `rev-parse ^{tree}` | Verified |
| Baseline header SHA-256 | `c26921a3c0a7c73172b12ef60989b9fe5f8971802ca6d84a89f4db424298e1db` | Recomputed from blob | Verified |
| Candidate header SHA-256 | `DFCD9B1FBF3B43B368A681B6FD9C10B246C2C61BD857812BFD4DEED7207A9F67` | Recomputed from blob | Verified |
| Remote tip (native fork) | `3912699` matches local | `git ls-remote` | Verified |

The production diff between baseline and candidate is exactly two files:
`include/lattice.h` (documentation) and `src/api/c_api.zig` (one error-mapping switch arm).
No other production source changed.

## 6.2 — Native Independent Assurance Chain

| Verification Item | Identity | Method | Result |
|---|---|---|---|
| Assurance seal (remote tip) | `99274d1ca5cf9babb09730c28211d7b8206198d0` | `git rev-parse` + `git ls-remote` | Verified |
| Assurance branch base | `3912699` (predecessor seal) | `git merge-base --is-ancestor` exit 0 | Verified |
| Assurance branch tip (local) | `99274d1` | `git rev-parse HEAD` | Verified |
| Remote tip == local tip | Match | `git ls-remote` vs `git rev-parse` | Verified |
| Disposition | A — Independent Native Qualification Established | Evidence review | Verified |
| F-03 closure | CLOSED — Evidence-derived | Independent reproduction executable | Verified |
| Error taxonomy correctness | Independently supported | InvalidArgument exclusivity proven | Verified |
| ABI compatibility | Preserved | Comment-stripped headers byte-identical | Verified |
| Platform coverage | All 3 mandatory platforms | Hosted + local execution | Verified |

The independently qualified native candidate is `461d4e5` — the same revision referenced in the managed adaptation.

## 6.3 — Managed Predecessor Chain

| Verification Item | Identity | Method | Result |
|---|---|---|---|
| Managed S02/G02 baseline | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | `git rev-parse` | Verified |
| Managed S03 terminal | `a6c05af7b7220398dea3398492adad975658f904` | `git rev-parse` | Verified |
| Managed corrected implementation | `e68fcf7ba21226bb241489d447d01447b3c16aa5` | `git rev-parse` | Verified |
| Managed remediation seal | `9db0218df593ebce9cdc565b6a32dcb59c8d5e2a` | `git rev-parse` | Verified |
| Managed acceptance terminal | `4a27c29e97965f084fef665f76f892463f221db6` | `git rev-parse` | Verified |
| Ancestry: 4a27c29 → 1d8be59 | exit 0 | `merge-base --is-ancestor` | Verified |
| Ancestry: e68fcf7 → 4a27c29 | exit 0 | `merge-base --is-ancestor` | Verified |
| Remote tip (managed) | `4a27c29` matches local | `git ls-remote` | Verified |

## 6.4 — Managed Adaptation Chain

| Verification Item | Identity | Method | Result |
|---|---|---|---|
| Adaptation candidate | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | `git rev-parse` | Verified |
| Adaptation seal | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | Same as candidate | Verified |
| Adaptation base | `4a27c29` | `git merge-base --is-ancestor` exit 0 | Verified |
| Adaptation branch | `commission/latticedbsharp-cdc-native-contract-adaptation-01` | `git branch --show-current` | Verified |
| Remote tip | `bc60ea7` matches local | `git ls-remote` | Verified |
| Production diff | 5 files, 14 insertions, 15 deletions | `git diff` | Verified |
| No production source changes | Only docs, tests, pin | File listing | Verified |

## 6.5 — Dependency Gate Adjudication

**NCA-G01-DEP: PASS**

All mandatory dependencies have been independently reconciled:
- Native candidate `461d4e5` is independently qualified (Disposition A)
- Native assurance seal `99274d1` is verified and terminal
- Managed adaptation `bc60ea7` is verified and based on `4a27c29`
- All ancestry relationships confirmed
- All remote tips verified against local state
- No contradictions found between recovered evidence and declared identities

The exact candidate tuple for qualification is:

| Component | Identity |
|---|---|
| Native source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Native independent assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` |
| Managed source revision | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` |
| Managed adaptation seal | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` |
| Managed adaptation base | `4a27c29e97965f084fef665f76f892463f221db6` |