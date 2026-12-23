# FAIQ-D17 — Findings and Residual-Risk Register

## Findings Register

| ID | Type | Severity | Description | Affected Candidate | Affected Platform | Reproduction Evidence | Expected Behavior | Observed Behavior | Qualification Impact | Required Disposition | Closure Status |
|---|---|---|---|---|---|---|---|---|---|---|---|
| FAIQ-F-01 | Qualification coverage gap | Medium | Linux x64 and macOS arm64 runtime artifact identity not independently verified locally | Native 461d4e5 + Managed bc60ea7 | linux-x64, osx-arm64 | Predecessor hosted artifacts re-hashed; local build not possible due to RAM | Runtime identity verified locally | Runtime identity NOT verified locally (hosted evidence only) | Prevents Disposition A — prevents full cross-platform exact-pairing qualification | Independent Linux/macOS build and test | OPEN |
| FAIQ-F-02 | Qualification coverage gap | Medium | G18 experimental execution not performed | Managed 4a27c29 (unchanged) + Native 461d4e5 | All platforms | Adapted managed (bc60ea7) tested against native, not unchanged managed (4a27c29) | Unchanged managed suite passes against native candidate | Not tested against unchanged managed suite | Prevents Disposition A — G18 not established | Execute unchanged managed suite against native candidate on all platforms | OPEN |
| FAIQ-F-03 | Cross-host binary non-reproducibility | Low | Local win-x64 build hash differs from hosted artifact | Native 461d4e5 | win-x64 | Local build SHA-256 `9E8E3EE5...` vs hosted `3bc86ebd...` | Binary hash identical across hosts | Hash differs (same size, same build inputs, different host) | None — build-ID binds identical inputs | Document as observation | DOCUMENTED |
| FAIQ-F-04 | Native-dependent unit tests skipped | Low | 5 unit tests require LATTICEDBSHARP_NATIVE_TESTS + native library staging | Native 461d4e5 + Managed bc60ea7 | win-x64 | Tests skipped with reason "Native library not staged" | Tests executed | Tests skipped | None — covered by integration tests | Stage native library and execute | DOCUMENTED |

## Findings Classification Summary

| Severity | Count | Disposition |
|---|---|---|
| Critical | 0 | — |
| High | 0 | — |
| Medium | 2 | FAIQ-F-01, FAIQ-F-02 — prevent Disposition A |
| Low | 2 | FAIQ-F-03, FAIQ-F-04 — documented, not blocking |
| Informational | 0 | — |

## Acceptance-Blocking Findings

FAIQ-F-01 and FAIQ-F-02 are acceptance-blocking because they prevent Disposition A (which requires all mandatory platform obligations satisfied and MGT-2/G18 established).

## Non-Blocking Observations

FAIQ-F-03 and FAIQ-F-04 are non-blocking — documented for future reference but do not affect the terminal disposition.
