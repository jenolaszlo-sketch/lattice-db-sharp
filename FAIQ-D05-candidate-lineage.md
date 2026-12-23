# FAIQ-D05 — Candidate Lineage and Source-Diff Reconciliation

## Candidate Lineage

The exact candidate tuple for this commission:

| Component | Identity | Repository | Branch |
|---|---|---|---|
| Native source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` | jenolaszlo-sketch/latticedb | `commission/latticedb-cdc-native-contract-reconciliation-01` |
| Native source tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` | — | — |
| Native independent assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` | jenolaszlo-sketch/latticedb | `commission/latticedb-cdc-native-contract-independent-assurance-01` |
| Managed source revision | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | jenolaszlo-sketch/lattice-db-sharp | `commission/latticedbsharp-cdc-native-contract-adaptation-01` |
| Managed adaptation seal | `e69e5e73b7f2ae8513f7062e515aa0d72bd7706e` | jenolaszlo-sketch/lattice-db-sharp | `commission/latticedbsharp-cdc-native-contract-adaptation-01` |
| Managed adaptation base | `4a27c29e97965f084fef665f76f892463f221db6` | jenolaszlo-sketch/lattice-db-sharp | `commission/latticedbsharp-cdc-s03-g03-acceptance-and-documentation-reconciliation-01` |
| Evidence-bearing revision (this commission) | `e69e5e73b7f2ae8513f7062e515aa0d72bd7706e` | jenolaszlo-sketch/lattice-db-sharp | `commission/latticedbsharp-cdc-native-contract-adaptation-01` |

## Ancestry Verification

All `merge-base --is-ancestor` checks pass (exit 0):

```
Native:    684fd053 → 8829c1a → 461d4e5 → 3912699
Managed:   4a27c29 → bc60ea7 → e69e5e7
```

## Source-Diff Reconciliation: bc60ea7 → e69e5e7

All 15 changed files are evidence/documentation only:

| File | Type | Purpose | Affects Executable Production Behavior? |
|---|---|---|---|
| NCA-D01 through NCA-D14 | Documentation deliverables | Commission deliverables | No |
| README.md | Evidence entry point | Evidence index | No |

**Classification: Evidence-only (classification #1).** No production source, test, or build configuration changes between bc60ea7 and e69e5e7. The qualification evidence from bc60ea7 fully applies to e69e5e7.

## Candidate Identity Statement

e69e5e7 is **merely an evidence-bearing descendant** of bc60ea7 — it establishes no materially different qualification candidate. The exact candidate tuple for qualification is:

- **Native:** `461d4e5b1b2f4ffe40026e836589932d6994a627` (tree `1983bce8...`)
- **Managed:** `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` (tree `bc60ea7...`)
- **Evidence seal:** `e69e5e73b7f2ae8513f7062e515aa0d72bd7706e`
