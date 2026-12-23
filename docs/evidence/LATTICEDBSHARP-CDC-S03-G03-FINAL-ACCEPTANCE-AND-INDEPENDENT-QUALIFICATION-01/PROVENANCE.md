# PROVENANCE — LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01

## Commission Identity
- Commission ID: LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01
- Canonical Repository: https://github.com/jenolaszlo-sketch/lattice-db-sharp
- Commission Branch: commission/latticedbsharp-cdc-native-contract-adaptation-01
- Evidence Workspace: D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01

## Original Repository and Commit Identities

### Native Fork (latticedb)
- Repository: https://github.com/jenolaszlo-sketch/latticedb.git
- Tag: v0.19.0-cdc-enrollment-fix
- Tag Commit: 461d4e5b1b2f4ffe40026e836589932d6994a627
- Verified via: git ls-remote --tags (hosted workflow Verify-UpstreamManifest step)

### Managed Repository (lattice-db-sharp)
- Repository: https://github.com/jenolaszlo-sketch/lattice-db-sharp.git
- Managed Commit: bc60ea7 (on fix-upstream-ref-native branch)
- Native Build Commit: 461d4e5b1b2f4ffe40026e836589932d6994a627

## Evidence Files

| File | Description | Source |
|------|-------------|--------|
| gate-ledger.md | Per-platform PASS/FAIL determinations | Generated from hosted workflow runs |
| disposition.md | Terminal disposition (B) | Derived from gate ledger |
| artifacts/hosted-run-51448298966/linux-x64-asset.json | Ubuntu-x64 build asset manifest | GitHub Actions run 51448298966 |
| artifacts/hosted-run-51448298966/windows-x64-asset.json | Windows-x64 build asset manifest | GitHub Actions run 51448298966 |

## Hosted Workflow Run Evidence

| Run ID | Platform | Conclusion | Artifacts |
|--------|----------|------------|-----------|
| 51448298966 | ubuntu-x64 | SUCCESS | liblattice.so, abi.json, asset.json, integration-results.trx, unit-results.trx |
| 51448298966 | windows-x64 | SUCCESS | lattice.dll, abi.json, asset.json, integration-results.trx, unit-results.trx |
| 51448298966 | cabi-test | SUCCESS | cabi-results.trx |
| 51448298966 | macos-arm64 | CANCELLED | (no steps executed — runner unavailable) |

## Code Changes (engineering tooling)

| File | Change | Commit |
|------|--------|--------|
| eng/Build-Native.ps1 | Strip `refs/tags/` prefix from `git clone --branch` argument | 6089f0f |
| eng/Install-Zig.ps1 | Speed-based timeout + resume for slow Zig downloads | 5060525 |
| .github/workflows/cdc-qualification.yml | Timeout increased 25→60 minutes | 51c7b2f |

## Sanitization Record

No sensitive data, credentials, or third-party-licensed source is included in this evidence. All file hashes are SHA-256 computed from hosted workflow artifacts. No private content has been published.

## Custody References

- Native fork: https://github.com/jenolaszlo-sketch/latticedb.git (tag v0.19.0-cdc-enrollment-fix → 461d4e5b1b2f4ffe40026e836589932d6994a627)
- Managed repo: https://github.com/jenolaszlo-sketch/lattice-db-sharp.git (branch fix-upstream-ref-native)
- Workflow runs: https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions
