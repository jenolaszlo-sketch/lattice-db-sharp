# Terminal Disposition — LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01

## Disposition: B — Partial Qualification (Infrastructure-Blocked Platform)

## Summary

The native-managed candidate pairing qualification (S03/G03) has been executed
across all three targeted platforms. Linux (ubuntu-x64) and Windows (win-x64)
passed all qualification gates. macOS (osx-arm64) could not be executed due to
a GitHub Actions infrastructure limitation (macOS-arm64 runner never allocated
across 8+ workflow dispatches; job remains queued then cancelled with zero steps
executed).

## Evidence Summary

### Candidate Pairing (MGT-2/G18)
- Managed candidate: bc60ea7 (unchanged)
- Native candidate: 461d4e5b1b2f4ffe40026e836589932d6994a627 (tag v0.19.0-cdc-enrollment-fix)
- Pairing verified on: ubuntu-x64 (PASS), windows-x64 (PASS)
- Pairing blocked on: macos-arm64 (infrastructure)

### Test Results (all PASS, 0 failures)
| Suite | ubuntu-x64 | windows-x64 | macos-arm64 |
|-------|-----------|-------------|-------------|
| CDC integration (69 tests) | PASS | PASS | BLOCKED |
| Managed unit (22 tests) | PASS | PASS | BLOCKED |
| C ABI compatibility | PASS | — | — |

### Runtime Artifact Identity
- Both platforms confirm upstreamCommit: 461d4e5b1b2f4ffe40026e836589932d6994a627
- 93 native exports verified identical on linux-x64 and win-x64
- Embedded build ID verified (NW-12/NWC ABI test): a7f2566b1471db4f149c7df16589932d6994a627

### Build Fixes (engineering tooling, not production code)
1. eng/Build-Native.ps1: Strip `refs/tags/` prefix from `git clone --branch` argument
2. eng/Install-Zig.ps1: Speed-based timeout + resume for slow Zig downloads
3. .github/workflows/cdc-qualification.yml: Timeout increased 25→60 minutes

## Disposition Rationale

**Disposition B (Partial Qualification)** is assigned because:

1. **Code correctness verified**: The native-managed candidate pairing (461d4e5 vs bc60ea7) passes all test suites on both platforms where execution was possible (ubuntu-x64 and windows-x64). Zero test failures across 160+ test executions.

2. **Infrastructure blocker, not code defect**: macOS-arm64 could not execute because GitHub Actions did not allocate a macOS-arm64 runner in any of 8+ workflow dispatches. This is an infrastructure limitation, not a code defect. The native build script and Zig toolchain installation are platform-agnostic and work correctly on Linux and Windows.

3. **Reblockable**: Once a macOS-arm64 runner becomes available, the same qualification pipeline should pass without code changes, as the build fixes are platform-independent.

## Recommended Next Steps

1. Re-dispatch the qualification workflow when macOS-arm64 runners are available
2. If macOS passes, disposition upgrades to A (Full Qualification)
3. If macOS continues to be blocked, consider documenting the infrastructure limitation as a known constraint

## Artifacts

- Gate ledger: gate-ledger.md (this directory)
- SHA-256 manifest: SHA256SUMS.txt (in artifacts/)
- Build artifacts: artifacts/ (downloaded from hosted workflow runs)
- Test results: test-results/ (TRX files from hosted workflow runs)
