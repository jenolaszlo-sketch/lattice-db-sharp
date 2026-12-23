# OCA-D03 — Native-Managed Candidate Provenance Manifest

## Exact Candidate Tuple

### Native Candidate
| Field | Value |
|-------|-------|
| Repository | https://github.com/jenolaszlo-sketch/latticedb.git |
| Revision | 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| Tag | v0.19.0-cdc-enrollment-fix (refs/tags/v0.19.0-cdc-enrollment-fix) |
| Branch | commission/latticedb-cdc-native-contract-reconciliation-01 |
| Description | Native corrective candidate (qualification) |
| Ancestry | 684fd053c11a349ed283dcec2f459540e1c9cfb7 → 8829c1a9f144a59eaf6432c0d76a40f31fe8b943 → 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| Independent assurance seal | 99274d1ca5cf9babb09730c28211d7b8206198d0 |

### Managed Candidate
| Field | Value |
|-------|-------|
| Repository | https://github.com/jenolaszlo-sketch/lattice-db-sharp.git |
| Revision | bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b |
| Branch | commission/latticedbsharp-cdc-native-contract-adaptation-01 |
| Description | Managed adaptation candidate (MGT-1) |
| Ancestry | 4a27c29e97965f084fef665f76f892463f221db6 → bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b → e69e5e73b7f2ae8513f7062e515aa0d72bd7706e |

### Pairing Identity
- Native-managed pairing: native 461d4e5 + managed bc60ea7
- Pairing verified on: ubuntu-x64 (PASS), windows-x64 (PASS)
- Pairing blocked on: macos-arm64 (infrastructure)

### Hosted Workflow Revision
- Workflow: .github/workflows/cdc-qualification.yml
- Revision: commission/latticedbsharp-cdc-native-contract-adaptation-01 at 029d6d5
- Run ID: 51448298966

### Toolchain
- Zig version: 0.16.0
- Build configuration: ReleaseSafe / ReleaseFast (managed-cdc=true)
- Supported target identifiers: linux-x64, win-x64, osx-arm64

## Dependency Chain Verification (NCFQ-G01-DEP)
All dependency chains independently reconciled:
- Native reconciliation chain: 684fd053 → 8829c1a → 461d4e5 → 3912699 — Verified via git rev-parse + merge-base --is-ancestor
- Native independent assurance chain: Seal 99274d1 — Verified via git rev-parse + git ls-remote
- Managed predecessor chain: 9425c53 → a6c05af → e68fcf7 → 9db0218 → 4a27c29 — Verified
- Managed adaptation chain: 4a27c29 → bc60ea7 → e69e5e7 — Verified via git merge-base + git ls-remote

## Gate Obligations Addressed
OCA-G02 (exact native-managed successor identity established): SATISFIED — exact candidate tuple documented with full provenance and ancestry verification
