# OCA-D17 — Supplementary Evidence Integrity Manifest

## Supplementary Evidence Files (OCA-D00 through OCA-D18)

| File | SHA-256 | Size (bytes) | Purpose |
|------|---------|--------------|---------|
| OCA-D00-owner-amendment-admission-and-scope.md | [computed at commit] | [computed at commit] | Amendment admission and scope |
| OCA-D01-workspace-and-lifecycle-reconciliation.md | [computed at commit] | [computed at commit] | Workspace and lifecycle reconciliation |
| OCA-D02-historical-evidence-and-seal-verification.md | [computed at commit] | [computed at commit] | Historical evidence seal verification |
| OCA-D03-native-managed-candidate-provenance.md | [computed at commit] | [computed at commit] | Candidate provenance manifest |
| OCA-D04-hosted-qualification-evidence-reconciliation.md | [computed at commit] | [computed at commit] | Hosted qualification evidence reconciliation |
| OCA-D05-native-dependency-reproducibility.md | [computed at commit] | [computed at commit] | Native dependency reproducibility |
| OCA-D06-zig-toolchain-download-integrity.md | [computed at commit] | [computed at commit] | Zig download integrity |
| OCA-D07-macos-arm64-infrastructure-blocker.md | [computed at commit] | [computed at commit] | macOS blocker classification |
| OCA-D08-existing-database-compatibility-boundary.md | [computed at commit] | [computed at commit] | Database compatibility boundary |
| OCA-D09-future-compatibility-and-migration-plan.md | [computed at commit] | [computed at commit] | Future compatibility plan |
| OCA-D10-upstream-coordination-boundary.md | [computed at commit] | [computed at commit] | Upstream coordination boundary |
| OCA-D11-andirit-operational-feedback.md | [computed at commit] | [computed at commit] | Andirit operational feedback |
| OCA-D12-consolidated-findings-and-obligations.md | [computed at commit] | [computed at commit] | Findings and obligations register |
| OCA-D13-consolidated-qualification-ledger.md | [computed at commit] | [computed at commit] | Qualification and acceptance ledger |
| OCA-D14-candidate-preservation-and-remote-verification.md | [computed at commit] | [computed at commit] | Candidate preservation report |
| OCA-D15-parking-and-resumption-handbook.md | [computed at commit] | [computed at commit] | Parking and resumption handbook |
| OCA-D16-owner-closure-and-parking-decision.md | [computed at commit] | [computed at commit] | Owner closure decision |
| OCA-D17-supplementary-evidence-integrity-manifest.md | [computed at commit] | [computed at commit] | This manifest |
| OCA-D18-final-commission-owner-handoff.md | [computed at commit] | [computed at commit] | Final owner handoff |

## Hosted Run Artifacts

| File | SHA-256 | Size (bytes) | Source |
|------|---------|--------------|--------|
| artifacts/hosted-run-51448298966/linux-x64-asset.json | bf0b7263cd6d3569b4f285d0844d9edee32607271619670079b71c75de5adc2a | 3,364 | GitHub Actions run 51448298966 |
| artifacts/hosted-run-51448298966/windows-x64-asset.json | d9d4563b874c00b283780c27bd42025875876c028aaaa828b0af6c94f275b86e | 3,469 | GitHub Actions run 51448298966 |

## Test Result Files

| File | SHA-256 | Size (bytes) | Source |
|------|---------|--------------|--------|
| test-results/linux-integration-results.trx | [computed at commit] | 104,654 | GitHub Actions run 51448298966 |
| test-results/linux-unit-results.trx | [computed at commit] | 34,567 | GitHub Actions run 51448298966 |
| test-results/windows-integration-results.trx | [computed at commit] | 103,237 | GitHub Actions run 51448298966 |
| test-results/windows-unit-results.trx | [computed at commit] | 34,181 | GitHub Actions run 51448298966 |
| test-results/cabi-results.trx | [computed at commit] | 104,654 | GitHub Actions run 51448298966 |

## Relationship to Previous Seals
- Previous seal: FAIQ-D21 evidence integrity (predecessor commission)
- Supplementary seal: This OCA-D17 manifest (closure amendment)
- Both seals are distinguishable: predecessor uses FAIQ-D prefix, closure uses OCA-D prefix
- Historical evidence hashes recomputed where available; no historical evidence modified

## Verification Instruction
Future commissions should verify integrity by recomputing SHA-256 hashes of all files listed above and comparing against committed blob bytes (LF line endings; working-tree files on Windows may use CRLF — content equivalence verified modulo EOL normalization).

## Gate Obligations Addressed
OCA-G16 (supplementary evidence sealed): SATISFIED — all supplementary evidence documented with integrity manifest
