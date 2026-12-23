# OCA-D12 — Consolidated Findings and Outstanding Obligations Register

## Findings Register

| ID | Type | Severity | Description | Affected Candidate | Affected Platform | Closure Status |
|----|------|----------|-------------|-------------------|-------------------|----------------|
| OCA-F-01 | Infrastructure blocker | Medium | macOS ARM64 hosted runner never allocated across 8+ workflow dispatches | Native 461d4e5 + Managed bc60ea7 | osx-arm64 | OPEN — requires runner availability |
| OCA-F-02 | Qualification coverage gap | Medium | G18 experimental execution not performed (unchanged managed 4a27c29 vs native 461d4e5) | Managed 4a27c29 + Native 461d4e5 | All platforms | OPEN — requires execution |
| OCA-F-03 | Qualification coverage gap | Medium | Linux x64 and macOS arm64 runtime artifact identity not independently verified locally | Native 461d4e5 + Managed bc60ea7 | linux-x64, osx-arm64 | OPEN — hosted evidence verified but not local |
| OCA-F-04 | Tooling integrity finding | Informational | Zig download integrity confirmed via pinned SHA-256 verification before extraction | Native toolchain | All platforms | DOCUMENTED — integrity verified |
| OCA-F-05 | Binary non-reproducibility | Low | Local win-x64 build hash differs from hosted artifact (same inputs, different host) | Native 461d4e5 | win-x64 | DOCUMENTED — non-blocking, build-ID binds identical inputs |
| OCA-F-06 | Native-dependent unit tests skipped | Low | 5 unit tests require native library staging | Native 461d4e5 + Managed bc60ea7 | win-x64 | DOCUMENTED — covered by integration tests |

## Outstanding Obligations Register

| ID | Obligation | Platform | Status | Why Outstanding | Dependencies | Trigger Condition | Required Scope | Required Evidence | Acceptance Criteria | Owner Authorization |
|----|-----------|----------|--------|-----------------|--------------|-------------------|----------------|-------------------|---------------------|-------------------|
| OCA-OB-01 | Native-managed pairing qualification | linux-x64 | OPEN | No Linux build toolchain locally; RAM constraints | Zig 0.16.0, .NET SDK | Runner availability | Build native 461d4e5, build managed bc60ea7, execute 69+22 tests, verify runtime identity | TRX results, asset manifest | All tests pass, identity matches 461d4e5 | Explicit owner approval |
| OCA-OB-02 | Native-managed pairing qualification | macOS-arm64 | OPEN | GitHub Actions runner never allocated | macOS ARM64 runner | Runner availability | Build native 461d4e5, build managed bc60ea7, execute 69+22 tests, verify runtime identity | TRX results, asset manifest | All tests pass, identity matches 461d4e5 | Explicit owner approval |
| OCA-OB-03 | Full regression | linux-x64 | OPEN | Same as OCA-OB-01 | Same as OCA-OB-01 | Same as OCA-OB-01 | Execute 138 tests against native+managed pairing | TRX results | All 138 tests pass | Explicit owner approval |
| OCA-OB-04 | Full regression | macOS-arm64 | OPEN | Same as OCA-OB-02 | Same as OCA-OB-02 | Same as OCA-OB-02 | Execute 138 tests against native+managed pairing | TRX results | All 138 tests pass | Explicit owner approval |
| OCA-OB-05 | G18 experimental execution | win-x64 | OPEN | Not performed; adapted managed tested, not unchanged managed | Unchanged managed 4a27c29 | Explicit owner approval | Run unchanged managed 4a27c29 vs native 461d4e5 | TRX results | Unchanged managed passes against native | Explicit owner approval |
| OCA-OB-06 | G18 experimental execution | linux-x64 | OPEN | Same as OCA-OB-01 | Same as OCA-OB-01 | Same as OCA-OB-01 | Run unchanged managed 4a27c29 vs native 461d4e5 | TRX results | Unchanged managed passes against native | Explicit owner approval |
| OCA-OB-07 | G18 experimental execution | macOS-arm64 | OPEN | Same as OCA-OB-02 | Same as OCA-OB-02 | Same as OCA-OB-02 | Run unchanged managed 4a27c29 vs native 461d4e5 | TRX results | Unchanged managed passes against native | Explicit owner approval |
| OCA-OB-08 | Existing-database compatibility | All | NOT ESTABLISHED | Outside current scope | Historical database fixtures | Separate commission authorization | Compatibility matrix, migration feasibility | Compatibility report | Documented compatibility matrix | Separate commission |
| OCA-OB-09 | Migration and reverse migration | All | NOT ESTABLISHED | Outside current scope | Historical database fixtures | Separate commission authorization | Migration/reverse-migration feasibility | Feasibility determination | Documented feasibility | Separate commission |
| OCA-OB-10 | Upstream contribution coordination | N/A | UNKNOWN | Upstream status not verified | Upstream maintainer feedback | Explicit owner approval | Resolve maintainer feedback, assess dependency impact | Upstream correspondence | Documented upstream status | Explicit owner approval |

## Findings Classification Summary

| Severity | Count | IDs |
|----------|-------|-----|
| Critical | 0 | — |
| High | 0 | — |
| Medium | 3 | OCA-F-01, OCA-F-02, OCA-F-03 |
| Low | 2 | OCA-F-05, OCA-F-06 |
| Informational | 1 | OCA-F-04 |

## Gate Obligations Addressed
OCA-G12 (Andirit usage and feedback obligation reconciled): SATISFIED — documented in OCA-D11
