# Canonical evidence index â€” LatticeDbSharp

Commission **LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01** (owner directive + Amendment 01). Every historical
LatticeDbSharp evidence repository and commission is mapped here to its consolidated location, original identity
and preservation path. Sanitized derivatives live under `docs/evidence/<commission-id>/`; sealed raw evidence,
full-history bundles and the Amendment-01 CDC research exception live in protected custody under the commission
workspace (hash-bound by `SHA256SUMS-originals.txt`).

| Historical repository (private) | Original HEAD | Consolidated location | Migration |
|---|---|---|---|
| latticedb-storage-arch-inv-01-evidence | 71c91043b5bf26937217c290cee754bb081be39d | `docs/evidence/LATTICEDB-STORAGE-ARCH-INV-01/` | sanitized derivative + bundle |
| latticedb-storage-contract-01-evidence | 9e0c4d891892b98ca7d187b438a34292a8f2f929 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-01/` | sanitized derivative + bundle |
| latticedb-storage-contract-feas-01-evidence | 8148861e1bbf5268db087a94ad269fbdf016f551 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-FEAS-01/` | sanitized derivative + bundle |
| latticedb-storage-contract-qual-01-evidence | 9b6cc3507fd972595ebaddfb215febc7e0a989ea | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-QUAL-01/` | sanitized derivative + bundle |
| latticedb-storage-contract-qual-02-evidence | d54b190b7009f21ea4a93289e074d415e01b2435 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-QUAL-02/` | sanitized derivative + bundle |
| latticedb-storage-contract-refine-01-evidence | c7fa5b03ddc4ae46adbd93ecb12a3b674fe75662 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-REFINE-01/` | sanitized derivative + bundle |
| latticedb-storage-contract-refine-rem-01-evidence | d62755ba6af54ce83f270bd1bdd19704d1fcfb4a | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01/` | sanitized derivative + bundle |
| latticedb-native-cdc-research (EMPTY; Amendment 01 exception) | (no commits) | not consolidated | owner-authorized private research home; research status cross-referenced from `docs/roadmap.md` |

## Preservation

- Every original repository is bundled complete (all refs: `git bundle create --all`) into protected custody and
  verified with `git bundle verify`; retirement of the GitHub repositories requires separate owner authorization
  after this preservation is confirmed.
- Unique UNCOMMITTED evidence is preserved byte-identically: QUAL-01 `experiments/e-qual-01-results.json`
  (SHA-256 AFF9E1BC011C40489A614E408498C2B03F55B62CB979368F81F728AB49A8CC47) and REFINE-01
  `experiments/e-ref-01-results-reproduced.json` (SHA-256 E9B1EE7190F096885C578AF47F4C61F1B6A92E930280E8BAFFF1C71E6DFDEFE5).
- Sealed raw evidence (fixtures, byte-witness, registration snapshots) remains in private custody, bound by the
  original-content SHA-256 manifest; it is never modified and never published.
- Sanitization applied to published derivatives: workstation absolute paths and the owner handle only
  (see each `PROVENANCE.md`); findings, hashes, commission ids, commit ids and terminal dispositions are unchanged.

## CDC research (Amendment 01)

`latticedb-native-cdc-research` is excluded from consolidation and retirement by owner exception. CDC research
material (LATTICEDB-STORAGE-CDC-ARCH-FEAS-01 evidence, LATTICEDB-CDC-D02-* work) is preserved in protected
custody under the commission workspace and must be reconciled with the authorized research repository by the
CDC workstream. No CDC work is published to the canonical product repository; production storage remediation
stays independent of CDC research; CDC research is not a blocker for unrelated development.