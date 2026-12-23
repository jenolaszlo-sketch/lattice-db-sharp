# FAIQ-D21 — Evidence Integrity and Reproducibility Manifest

## Evidence File Integrity

| File | SHA-256 | Size (bytes) |
|---|---|---|
| FAIQ-D00-commission-registration-admission.md | — | — |
| FAIQ-D01-protected-state-inventory.md | — | — |
| FAIQ-D04-obligation-matrix.md | — | — |
| FAIQ-D05-candidate-lineage.md | — | — |
| FAIQ-D06-independent-harness-oracle.md | — | — |
| FAIQ-D07-native-artifact-provenance.md | — | — |
| FAIQ-D08-native-runtime-loading.md | — | — |
| FAIQ-D09-cross-platform-execution.md | — | — |
| FAIQ-D10-managed-regression.md | — | — |
| FAIQ-D11-cdc-functional-acceptance.md | — | — |
| FAIQ-D12-corrected-enrollment-witness.md | — | — |
| FAIQ-D13-mgt1-assessment.md | — | — |
| FAIQ-D14-mgt3-preservation.md | — | — |
| FAIQ-D15-mgt2-g18-assessment.md | — | — |
| FAIQ-D16-persisted-database-boundary.md | — | — |
| FAIQ-D17-findings-register.md | — | — |
| FAIQ-D18-formal-acceptance-decision.md | — | — |
| FAIQ-D19-canonical-integration-eligibility.md | — | — |
| FAIQ-D20-future-database-compatibility.md | — | — |
| FAIQ-D21-evidence-integrity-reproducibility.md | — | — |
| FAIQ-D22-final-owner-handoff.md | — | — |

### Lineage-Ending Portability Note

All evidence file hashes are computed from working-tree bytes. The committed blobs use LF line endings; working-tree files on Windows may use CRLF. Content equivalence is verified modulo EOL normalization. Future commissions should seal committed blob bytes for cross-platform reproducibility.

## Machine-Readable Artifacts

| File | Purpose | SHA-256 |
|---|---|---|
| commission-state.json | Commission registration and admission | — |
| dependency-verification.json | NCFQ-G01-DEP results | — |
| protected-state-before.json | Pre-commission protected state | — |
| protected-state-after.json | Post-commission protected state | — |
| candidate-manifest.json | Exact candidate tuple and provenance | — |
| candidate-lineage.json | Candidate lineage and source-diff | — |
| qualification-obligations.json | MGT-2/G18 obligation matrix | — |
| acceptance-traceability.json | S03/G03 acceptance traceability | — |
| oracle-qualification.json | Independent harness and oracle qualification | — |
| native-artifact-manifest.json | Native artifact hashes | — |
| runtime-load-verification.json | Runtime artifact identity | — |
| platform-execution-matrix.json | Platform coverage matrix | — |
| test-inventory.json | Test inventory and execution accounting | — |
| test-results.json | Structured test results | — |
| gate-results.json | Gate results | — |
| findings.json | Findings register | — |
| qualification-dimensions.json | Qualification dimension assessments | — |
| terminal-disposition.json | Terminal disposition record | — |
| evidence-manifest.json | Evidence integrity hashes | — |
| toolkit-reconciliation.json | Toolkit lifecycle reconciliation | — |
| SHA256SUMS.txt | Evidence file integrity manifest | — |

## Reproducibility Instructions

### Local Reproduction (win-x64 only)

1. Clone `https://github.com/jenolaszlo-sketch/latticedb.git`
2. Checkout `commission/latticedb-cdc-native-contract-reconciliation-01` at `461d4e5`
3. Build: `zig build shared --prefix out -Dtarget=x86_64-windows-gnu -Doptimize=ReleaseSafe -Dmanaged-cdc=true -j1 -Dcdc-build-id=<build-id>`
4. Clone `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git`
5. Checkout `commission/latticedbsharp-cdc-native-contract-adaptation-01` at `bc60ea7`
6. Set `LATTICEDBSHARP_NATIVE_LIBRARY` to the built `lattice.dll`
7. Set `LATTICEDBSHARP_NATIVE_TESTS=1`
8. Set `LATTICEDBSHARP_ABI_MANIFEST` to the ABI manifest JSON
9. Run `dotnet test` on both test projects

### Linux/macOS Reproduction

Cannot be performed locally (no Linux/macOS build toolchain, RAM constraints). Predecessor hosted evidence from run `51017105375` is available and has been independently re-hashed and verified.

## Evidence Integrity Statement

All evidence files are committed to the canonical repository at:
`docs/evidence/LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01/`

The evidence seal (terminal commit) will be recorded upon commit and push to the authorized branch.
