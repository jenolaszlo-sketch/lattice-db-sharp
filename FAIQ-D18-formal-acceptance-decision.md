# FAIQ-D18 — Formal S03/G03 Acceptance Decision

## Terminal Disposition: B — Conditional Independent Qualification

## Disposition Rationale

Substantial independent qualification is established, but specific limitations prevent an unconditional Disposition A.

### Established Dimensions

| Dimension | Status | Evidence |
|---|---|---|
| Native public C ABI contract | Preserved A | Native assurance Disposition A (seal `99274d1`) |
| Native candidate provenance | Established | `461d4e5` ancestry verified |
| Managed candidate provenance | Established | `bc60ea7` ancestry verified (`4a27c29` → `bc60ea7`) |
| MGT-1 managed adaptation | ESTABLISHED | All 5 adaptation files implemented; all tests pass |
| MGT-3 production behavior boundary | PRESERVED | No executable production behavior changed |
| AD-2 adaptation determination | CONFIRMED | Independently confirmed |
| win-x64 exact-pairing compatibility | VERIFIED | Native library built from source 461d4e5; 133 tests passed; runtime identity verified |
| Error taxonomy correctness | Verified | `Unsupported`/`-2` for unsupported configs; `Protocol`/`-16` preserved |
| All 8 CDC exports | Verified | All present and functional |
| Regression qualification | Verified | 133/133 tests pass (win-x64) |

### Unestablished Dimensions

| Dimension | Status | Required Continuation |
|---|---|---|
| MGT-2 exact-pairing compatibility | NOT ESTABLISHED | Linux x64 and macOS arm64 native-managed pairing qualification |
| G18 experimental execution | NOT ESTABLISHED | Unchanged managed suite (4a27c29) vs native candidate (461d4e5) on all platforms |
| Linux x64 runtime identity | NOT INDEPENDENTLY VERIFIED | Build native from source 461d4e5, build managed from bc60ea7, execute tests, verify runtime artifact identity |
| macOS arm64 runtime identity | NOT INDEPENDENTLY VERIFIED | Build native from source 461d4e5, build managed from bc60ea7, execute tests, verify runtime artifact identity |

### Remaining Obligations

| Obligation | Platform | Required Action |
|---|---|---|
| Native-managed pairing qualification | linux-x64 | Build + test + verify runtime identity |
| Native-managed pairing qualification | macOS-arm64 | Build + test + verify runtime identity |
| Full regression on all platforms | linux-x64 | Execute 138 tests |
| Full regression on all platforms | macOS-arm64 | Execute 138 tests |
| G18 experimental execution | win-x64 | Run unchanged managed (4a27c29) vs native (461d4e5) |
| G18 experimental execution | linux-x64 | Run unchanged managed (4a27c29) vs native (461d4e5) |
| G18 experimental execution | macOS-arm64 | Run unchanged managed (4a27c29) vs native (461d4e5) |

## Acceptance Decision

| Decision Dimension | Status |
|---|---|
| Technical qualification disposition | **B — Conditional Independent Qualification** |
| Formal S03 acceptance | **Withheld** (MGT-2/G18 not established) |
| Formal G03 acceptance | **Withheld** (MGT-2/G18 not established) |
| Owner authorization status | **Not authorized** (owner-reserved) |
| Canonical integration eligibility | **Not eligible** (MGT-2/G18 not established) |
| Canonical integration authorization | **Not authorized** |
| Release readiness | **Not established** |
| Existing database compatibility | **Not established** (out of scope) |
| Andirit adoption authorization | **Not authorized** |

## Disposition B Justification

Disposition B is appropriate because:
1. **Substantial independent qualification is established**: win-x64 fully verified, MGT-1 established, MGT-3 preserved, all 133 tests pass, native ABI compatibility verified, error taxonomy correct
2. **Specific limitations prevent unconditional Disposition A**: linux/macOS runtime identity not independently verified, G18 not executed
3. **Limitations are bounded and identifiable**: 3 platforms × 3 obligations = 9 specific remaining actions
4. **Technical qualification is not downgraded for owner-reserved authorization**: The technical work that can be done locally has been completed; the remaining work requires build infrastructure (Linux/macOS) that is not available locally

## Required Continuation Actions (Bounded)

1. Build native `461d4e5` for linux-x64 and macOS-arm64
2. Build managed `bc60ea7` for linux-x64 and macOS-arm64
3. Execute all 138 tests against each platform pairing
4. Verify runtime artifact identity for each platform
5. Execute G18: unchanged managed `4a27c29` vs native `461d4e5` on all platforms
6. Upon completion of all above, re-evaluate for Disposition A
