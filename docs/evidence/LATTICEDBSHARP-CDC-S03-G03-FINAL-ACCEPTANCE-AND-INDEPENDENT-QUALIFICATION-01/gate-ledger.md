# Gate Ledger — LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01

## Commission Identity
- Commission ID: LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01
- Canonical Repository: https://github.com/jenolaszlo-sketch/lattice-db-sharp
- Commission Branch: fix-upstream-ref-native → commission/latticedbsharp-cdc-native-contract-adaptation-01
- Workspace: D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01

## Candidate Pairing
| Component | Commit | Source |
|-----------|--------|--------|
| Native candidate | 461d4e5b1b2f4ffe40026e836589932d6994a627 | Tag v0.19.0-cdc-enrollment-fix → native fork |
| Managed (unchanged) | bc60ea7 | LATTICEDBSHARP managed branch |
| MGT-2/G18 pairing | managed bc60ea7 vs native 461d4e5 | Cross-platform qualification |

## Pinned Upstream Contract
| Field | Value |
|-------|-------|
| Repository | https://github.com/jenolaszlo-sketch/latticedb.git |
| Reference | refs/tags/v0.19.0-cdc-enrollment-fix |
| Commit | 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| Version | 0.19.0 |
| Zig Version | 0.16.0 |

## Platform Gate Results

### native-ubuntu-x64
| Gate | Result | Evidence |
|------|--------|----------|
| Verify pinned upstream contract | PASS | Tag resolved to 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| Install verified Zig toolchain | PASS | Zig 0.16.0 installed and verified |
| Build and inspect pinned native library | PASS | liblattice.so built, 93 exports verified |
| Run CDC integration tests | PASS | 69 tests passed, 0 failed |
| Run managed unit tests | PASS | 22 tests passed, 0 failed |
| Artifact SHA-256 | bf0b7263cd6d3569b4f285d0844d9edee32607271619670079b71c75de5adc2a | |
| Artifact size | 3,081,776 bytes | |
| Upstream commit match | PASS | 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| **Overall** | **PASS** | |

### native-windows-x64
| Gate | Result | Evidence |
|------|--------|----------|
| Verify pinned upstream contract | PASS | Tag resolved to 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| Install verified Zig toolchain | PASS | Zig 0.16.0 installed and verified |
| Build and inspect pinned native library | PASS | lattice.dll built, 93 exports verified |
| Run CDC integration tests | PASS | 69 tests passed, 0 failed |
| Run managed unit tests | PASS | 22 tests passed, 0 failed |
| Artifact SHA-256 | d9d4563b874c00b283780c27bd42025875876c028aaaa828b0af6c94f275b86e | |
| Artifact size | 3,372,032 bytes | |
| Upstream commit match | PASS | 461d4e5b1b2f4ffe40026e836589932d6994a627 |
| **Overall** | **PASS** | |

### native-macos-arm64
| Gate | Result | Evidence |
|------|--------|----------|
| Verify pinned upstream contract | BLOCKED | GitHub Actions macOS-arm64 runner never allocated |
| Install verified Zig toolchain | BLOCKED | Job cancelled before step execution |
| Build and inspect pinned native library | BLOCKED | Job cancelled before step execution |
| Run CDC integration tests | BLOCKED | Job cancelled before step execution |
| Run managed unit tests | BLOCKED | Job cancelled before step execution |
| **Overall** | **BLOCKED** | GitHub Actions infrastructure: macOS-arm64 runner unavailable across 8+ workflow dispatches; job remains queued then cancelled with zero steps executed |

### cabi-test (C ABI compatibility)
| Gate | Result | Evidence |
|------|--------|----------|
| Run C ABI tests | PASS | 69 tests passed, 0 failed against linux-x64 artifact |
| **Overall** | **PASS** | |

## Build Fixes Applied

### 1. eng/Build-Native.ps1 — refs/tags/ prefix stripping
- Root cause: `git clone --branch $manifest.reference` received `refs/tags/v0.19.0-cdc-enrollment-fix` which `git clone --branch` does not accept (requires bare tag name, not full refspec).
- Fix: Strip `refs/tags/` prefix before passing to `--branch`.
- Commit: 6089f0f

### 2. eng/Install-Zig.ps1 — Slow connection resilience
- Root cause: Zig download from ziglang.org exceeded 25-minute job timeout on Windows/macOS runners due to slow network.
- Fix: `--max-time 0` (no per-attempt cap), `--speed-limit 512 --speed-time 120` (fail only if stalled), `--continue-at -` (resume partial downloads), `--retry 15 --retry-delay 10`.
- Commit: 5060525

### 3. .github/workflows/cdc-qualification.yml — Timeout increase
- Root cause: 25-minute job timeout insufficient for Zig download on slow connections.
- Fix: All job timeouts increased from 25 to 60 minutes.
- Commit: 51c7b2f

## Runtime Artifact Identity (NW-12/NWC)
- Embedded build ID verified locally: a7f2566b1471db4f149c7df16589932d6994a627
- Both linux-x64 and win-x64 artifacts confirm upstreamCommit: 461d4e5b1b2f4ffe40026e836589932d6994a627
- 93 native exports verified identical on both platforms

## G18 Experimental Execution
- Pairing: unchanged managed bc60ea7 vs native candidate 461d4e5
- Executed on ubuntu-x64: PASS (69 integration + 22 unit + cabi)
- Executed on windows-x64: PASS (69 integration + 22 unit + cabi)
- Executed on macos-arm64: BLOCKED (runner unavailable)

## Per-Platform PASS/FAIL Determinations
| Platform | Determination |
|----------|--------------|
| ubuntu-x64 | PASS |
| windows-x64 | PASS |
| macos-arm64 | BLOCKED (infrastructure) |
| cabi-test | PASS |
