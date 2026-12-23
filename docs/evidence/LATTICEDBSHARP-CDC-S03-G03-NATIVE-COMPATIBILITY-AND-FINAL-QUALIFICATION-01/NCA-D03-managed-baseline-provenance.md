# NCA-D03 — Authoritative Managed Baseline and Provenance Report

## Managed Baseline Recovery

The authoritative managed baseline for this qualification is the acceptance and
documentation reconciliation terminal revision:

| Attribute | Value |
|---|---|
| Repository | `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git` |
| Branch | `commission/latticedbsharp-cdc-s03-g03-acceptance-and-documentation-reconciliation-01` |
| Revision | `4a27c29e97965f084fef665f76f892463f221db6` |
| Tree | Verified via `git rev-parse ^{tree}` |
| Working tree | Clean at admission |
| Remote tip | `4a27c29` matches local (`git ls-remote`) |

## Ancestry Verification

The baseline revision is part of the verified managed lineage:

```
9425c53 (S02/G02 baseline)
  → a6c05af (S03 final)
  → e68fcf7 (corrected implementation)
  → 9db0218 (evidence seal)
  → 0faddc9 (file-backed fixtures, F-02 closure)
  → e68fcf7 (skip order-dependent test)
  → 4a27c29 (acceptance + documentation reconciliation)
```

All `merge-base --is-ancestor` checks pass (exit 0).

## Native Dependency Identity at Baseline

The managed baseline pins the native dependency in two locations:

1. **`Directory.Build.props:17-18`**:
   - `LatticeDbNativeVersion` = `0.19.0`
   - `LatticeDbNativeCommit` = `684fd053c11a349ed283dcec2f459540e1c9cfb7` (protected baseline)

2. **`native/upstream.json`**:
   - `repository` = `https://github.com/jenolaszlo-sketch/latticedb`
   - `reference` = `cdc/v1-native-bridge-g01-hosted-optimization-01`
   - `commit` = `684fd053c11a349ed283dcec2f459540e1c9cfb7`

Both pin the protected native baseline `684fd053`, not the corrected candidate.

## Previous Managed Corrective Candidates

| Revision | Description | Relationship to Baseline |
|---|---|---|
| `e68fcf7` | Corrected implementation (skip order-dependent test) | Ancestor of 4a27c29 |
| `a6c05af` | S03 finalize G03 qualification report | Ancestor of 4a27c29 |
| `9db0218` | Evidence seal (remediation commission) | On separate branch |
| `4a27c29` | Acceptance + documentation reconciliation | Baseline for adaptation |

## Completed Managed Defect Dispositions

| Disposition | Description |
|---|---|
| F-01 | Undocumented native CDC preconditions — closed via native correction |
| F-02 | Public exception type for CDC errors — closed via managed wrapper |
| IA-F-01 | Original S03/G03 scope ambiguity — closed by owner approval |
| IA-F-02 | Consumer documentation — closed |

## Existing Acceptance and Documentation Reconciliation Evidence

The acceptance and documentation reconciliation commission established:
- Owner-approved S03/G03 register
- CDC consumer documentation
- IA-F-01/IA-F-02 closure
- Terminal managed revision `4a27c29`

This baseline is the foundation upon which the managed adaptation commission
(`bc60ea7`) builds.