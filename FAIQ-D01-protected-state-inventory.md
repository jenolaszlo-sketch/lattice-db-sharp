# FAIQ-D01 — Protected-State and Workspace Inventory

## Pre-Commission Protected-State Inventory (captured 2026-12-23)

## Native Repository: jenolaszlo-sketch/latticedb

| Item | Identity | Location | Status |
|---|---|---|---|
| Original native baseline | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | Branch `cdc/v1-native-bridge-g01-hosted-optimization-01` | Protected — unchanged |
| Corrected native fix commit | `8829c1a9f144a59eaf6432c0d76a40f31fe8b943` | Branch `commission/latticedb-cdc-native-contract-reconciliation-01` | Protected — unchanged |
| Qualified native candidate | `461d4e5b1b2f4ffe40026e836589932d6994a627` | Branch `commission/latticedb-cdc-native-contract-reconciliation-01` | Protected — unchanged |
| Native evidence seal | `3912699d6bb4d3be13326a5324c6fb9a2eddce6e` | Branch `commission/latticedb-cdc-native-contract-reconciliation-01` | Protected — unchanged |
| Native assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` | Branch `commission/latticedb-cdc-native-contract-independent-assurance-01` | Protected — unchanged |
| Native baseline tree | `f5391c63927a89e053d38cba3e4dee8dff7cb26b` | — | Protected — unchanged |
| Native candidate tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` | — | Protected — unchanged |
| Native baseline header SHA-256 | `c26921a3c0a7c73172b12ef60989b9fe5f8971802ca6d84a89f4db424298e1db` | — | Protected — unchanged |
| Native candidate header SHA-256 | `DFCD9B1FBF3B43B368A681B6FD9C10B246C2C61BD857812BFD4DEED7207A9F67` | — | Protected — unchanged |

### Native repository remote state
- Remote: `https://github.com/jenolaszlo-sketch/latticedb.git` (fetch + push)
- Upstream remote: `https://github.com/jeffhajewski/latticedb.git` (fetch + push) — NOT pushed to
- Baseline branch tip: `684fd053c11a349ed283dcec2f459540e1c9cfb7` (verified via `git ls-remote`)
- Assurance branch tip: `99274d1ca5cf9babb09730c28211d7b8206198d0` (verified via `git ls-remote`)
- Reconciliation branch tip: `3912699d6bb4d3be13326a5324c6fb9a2eddce6e` (verified via `git ls-remote`)
- Ancestry: 684fd053 → 8829c1a → 461d4e5 → 3912699 (all `merge-base --is-ancestor` exit 0)

### Native working tree state (assurance workspace)
- Path: D:\temp\LATTICEDB-CDC-NATIVE-CONTRACT-INDEPENDENT-ASSURANCE-01\native
- HEAD: 461d4e5b1b2f4ffe40026e836589932d6994a627 (detached — candidate commit for building)
- Working tree: Clean (no uncommitted changes)
- Git worktrees: None

## Managed Repository: jenolaszlo-sketch/lattice-db-sharp

| Item | Identity | Location | Status |
|---|---|---|---|
| Managed S02/G02 baseline | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | Branch `origin/cdc/v2-managed-interop-s02-clean` | Protected — unchanged |
| Managed S03 terminal | `a6c05af7b7220398dea3398492adad975658f904` | Branch `origin/cdc/v3-managed-implementation-s03` | Protected — unchanged |
| Managed corrected implementation | `e68fcf7ba21226bb241489d447d01447b3c16aa5` | Branch `commission/latticedbsharp-cdc-s03-g03-managed-boundary-corrective-remediation-01` | Protected — unchanged |
| Managed remediation evidence seal | `9db0218df593ebce9cdc565b6a32dcb59c8d5e2a` | Branch `commission/latticedbsharp-cdc-s03-g03-managed-boundary-corrective-remediation-01` | Protected — unchanged |
| Managed acceptance terminal | `4a27c29e97965f084fef665f76f892463f221db6` | Branch `commission/latticedbsharp-cdc-s03-g03-acceptance-and-documentation-reconciliation-01` | Protected — unchanged |
| Managed adaptation candidate | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | Branch `commission/latticedbsharp-cdc-native-contract-adaptation-01` | Protected — unchanged |
| Managed adaptation evidence seal | `e69e5e73b7f2ae8513f7062e515aa0d72bd7706e` | Branch `commission/latticedbsharp-cdc-native-contract-adaptation-01` | Protected — unchanged |

### Managed repository remote state
- Remote: `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git` (fetch + push)
- Acceptance branch tip: `4a27c29e97965f084fef665f76f892463f221db6` (verified via `git ls-remote`)
- Adaptation branch tip: `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` (verified via `git ls-remote`)
- Adaptation evidence tip: `e69e5e73b7f2ae8513f7062e515aa0d72bd7706e` (verified via `git ls-remote`)
- Ancestry: 4a27c29 → e69e5e7 (`merge-base --is-ancestor` exit 0)
- Ancestry: e68fcf7 → 4a27c29 (`merge-base --is-ancestor` exit 0)

### Managed working tree state (canonical checkout)
- Path: C:\Users\Laszlos\source\repos\LatticeDBSharp
- Branch: commission/latticedbsharp-cdc-native-contract-adaptation-01
- HEAD: e69e5e73b7f2ae8513f7062e515aa0d72bd7706e
- Working tree: Clean (no uncommitted changes)
- Git worktrees: None created by this commission

## Commission Workspaces

| ID | Path | State | Budget |
|---|---|---|---|
| LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01 | D:\temp\LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01 | Prepared | Ordinary (2 GiB C:, 10 GiB D:, 1 GiB RAM) |
| LATTICEDB-CDC-NATIVE-CONTRACT-INDEPENDENT-ASSURANCE-01 | D:\temp\LATTICEDB-CDC-NATIVE-CONTRACT-INDEPENDENT-ASSURANCE-01 | Prepared | Ordinary (2 GiB C:, 12 GiB D:, 1 GiB RAM) |
| LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01 | D:\temp\LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01 | Prepared | Ordinary (2 GiB C:, 12 GiB D:, 1.5 GiB RAM) |
| LATTICEDBSHARP-CDC-NATIVE-CONTRACT-ADAPTATION-01 | (not on workstation — evidence committed to canonical repo) | Registered | Ordinary (2 GiB C:, 10 GiB D:, 1 GiB RAM) |

## Parallel Commissions (Not Disturbed)

| Commission | Path | State |
|---|---|---|
| LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-INDEPENDENT-ASSURANCE-01 | C:\Users\Laszlos\source\repos\LatticeDBSharp (shared checkout) | Not disturbed |
| LATTICEDBSHARP-CDC-NATIVE-CONTRACT-ADAPTATION-01 | C:\Users\Laszlos\source\repos\LatticeDBSharp (shared checkout) | Not disturbed |

## Protected-State Integrity Confirmation

| Check | Result |
|---|---|
| Native baseline `684fd053` branch tip unchanged | Verified via `git ls-remote` |
| Managed acceptance terminal `4a27c29` unchanged | Verified via `git ls-remote` |
| Managed protected revisions (`9425c53`, `a6c05af`, `e68fcf7`, `9db0218`) intact | Verified via `git cat-file -t` |
| No Git worktrees created by this commission | Verified (none listed in `git worktree list`) |
| No destructive Git operations performed | Verified |
| No upstream refs touched | Verified |
| No canonical integration attempted | Verified |
| Parallel commissions undisturbed | Verified |
