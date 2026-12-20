# D-R04: Native Admission Reconciliation

**Commission:** LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01 — RECOVERY-AND-CONTINUATION-01  
**Date:** 2026-12-16  
**Phase:** R04 — Reconcile S01/G01 native admission

---

## 1. Native CDC Implementation — Source of Truth Analysis

### 1.1 Claimed vs. Actual State

| Claim (Charter Historical Reference) | Actual State (Verified) |
|--------------------------------------|--------------------------|
| "Native transaction bridge implemented" | **Not in pinned upstream v0.15.0** |
| "Last known admitted native revision: `f5ff5c8`" | **Not found in LatticeDbSharp repo**; likely upstream LatticeDB commit |
| "Native branch: `cdc/v1-native-bridge-s01`" | **Not in LatticeDbSharp repo**; likely upstream branch |
| "Hosted G01 qualification run: `49551957088`" | **Not verifiable** from LatticeDbSharp; would be upstream CI run |
| "All ten hosted G01 jobs reportedly passed" | **No evidence** in LatticeDbSharp repository |
| "Native CDC integration witnesses NC01–NC05 implemented" | **Not in pinned upstream header** (`native/include/lattice.h`) |
| "H1 crash-recovery witnesses implemented" | **Not in pinned upstream** |
| "C ABI qualification harness established" | **Only v4 ABI probe exists** (`native/probes/abi.c`) |

### 1.2 Pinned Upstream (v0.15.0) — CDC Capability Assessment

**File:** `native/include/lattice.h` (archived, SHA-256 verified)

| Symbol Category | Present in v0.15.0? | Notes |
|-----------------|---------------------|-------|
| `lattice_cdc_info_v1` | **NO** | — |
| `lattice_cdc_enroll_v1` | **NO** | — |
| `lattice_cdc_status_v1` | **NO** | — |
| `lattice_cdc_anchor_v1` | **NO** | — |
| `lattice_cdc_audit_v1` | **NO** | — |
| `lattice_cdc_verify_v1` | **NO** | — |
| `lattice_cdc_read_v1` | **NO** | — |
| `lattice_cdc_trim_v1` | **NO** | — |
| `lattice_open_v5` | **NO** | Only `lattice_open_v4` present |
| CDC capability bits | **NO** | Not in `capabilities.json` |
| CDC retention enum | **NO** | Not in header |

**Conclusion:** The **currently pinned upstream (v0.15.0) has zero CDC support**. The managed S02 layer binds to symbols that do not exist in the native library LatticeDbSharp currently builds.

---

## 2. Upstream CDC Delivery — Status Investigation

### 2.1 Referenced Upstream Artifacts

| Artifact | Reference | Status |
|----------|-----------|--------|
| Upstream Issue | https://github.com/jeffhajewski/latticedb/issues/25 | **Not accessible from this context** |
| Upstream PR | https://github.com/jeffhajewski/latticedb/pull/26 | **Not accessible from this context** |
| Upstream Branch | `cdc/v1-native-bridge-s01` (in jeffhajewski/latticedb) | **Not verified** |
| Upstream Commit | `f5ff5c8` | **Not verified** |

### 2.2 Required Actions to Unblock

Since the upstream CDC implementation is **external to this repository**, the following must be resolved before G02 can proceed:

1. **Verify upstream PR #26 status** — Is it merged? Open? Stale?
2. **If merged** — Identify the new LatticeDB version/tag containing CDC. Update `native/upstream.json` to pin that version.
3. **If not merged** — Determine if `cdc/v1-native-bridge-s01` branch has a stable, testable commit. Consider pinning a CDC-enabled commit directly (with full provenance).
4. **If neither** — CDC integration cannot proceed; managed layer must wait or be deprecated.

### 2.3 Provenance Requirements for Native CDC Artifact

Per `eng/Build-Native.ps1` and `eng/Verify-UpstreamManifest.ps1`, any new native pin must provide:

| Requirement | Description |
|-------------|-------------|
| Stable version tag | `vX.Y.Z` format (e.g., `v0.16.0-cdc`) |
| Immutable commit SHA | 40-char lowercase Git commit |
| Archived `lattice.h` | Header with CDC symbols, SHA-256 recorded |
| Capability matrix | `capabilities.json` with CDC features listed |
| Patch set (if any) | JSON manifest + patch files with hashes |
| Zig version | Toolchain manifest with verified SHA-256s |
| Supported RIDs | At minimum linux-x64, win-x64; osx-arm64 preferred |
| ABI probe update | `native/probes/abi.c` extended for v5/CDC symbols |

---

## 3. ABI Compatibility — Managed Expectations vs. Native Reality

### 3.1 Managed CDC Bindings (Fixed at S02 C05)

The managed layer **assumes** the following native ABI (from `NativeMethods.cs`, `NativeCdc.cs`, `NativeOpenOptionsV5.cs`):

| Managed Binding | Native Symbol | Expected Signature |
|-----------------|---------------|-------------------|
| `CdcInfo` | `lattice_cdc_info_v1` | `int (ulong* bits, byte[32] buildId)` |
| `CdcEnroll` | `lattice_cdc_enroll_v1` | `int (nint db, byte[16] history)` |
| `CdcStatus` | `lattice_cdc_status_v1` | `int (nint db, byte[56] status)` |
| `CdcAnchor` | `lattice_cdc_anchor_v1` | `int (nint db, ulong atOrBefore, byte[89] anchor)` |
| `CdcAudit` | `lattice_cdc_audit_v1` | `int (nint db)` |
| `CdcVerify` | `lattice_cdc_verify_v1` | `int (nint db, byte[106] token)` |
| `CdcRead` | `lattice_cdc_read_v1` | `int (nint db, byte[106] token, ulong maxEvents, byte* dst, ulong capacity, ulong* used)` |
| `CdcTrim` | `lattice_cdc_trim_v1` | `int (nint db, ulong* removed)` |
| `OpenV5` | `lattice_open_v5` | `NativeErrorCode (string path, NativeOpenOptionsV5 opts, out nint db)` |

### 3.2 Managed Type Layouts (Must Match Native Exactly)

| Managed Type | Size | Layout | Critical Fields |
|--------------|------|--------|-----------------|
| `NativeCdcStatus` | **56 bytes** | `Sequential, Pack=1` | `RetentionMode`(1), `TrackingEnabled`(1), `AnchorsEnabled`(1), `CertifiedWhole`(1), `Reserved`(4), `RetentionValue`(8), `LogicalFloor`(8), `OldestSequence`(8), `LastSequence`(8), `History`(16) |
| `NativeCdcToken` | **106 bytes** | Record struct (opaque) | `History`(16), `Kind`(1), `AnchorBytes`(89) |
| `NativeCdcAnchor` | **89 bytes** | Class (v2: version=2) | `FirstSequence`(8), `LastSequence`(8), `EventCount`(8), `PreviousDigest`(16), `Digest`(16) + 1 byte version |
| `NativeOpenOptionsV5` | **TBD** | `Sequential` | `StructSize` first, then v4 fields + `ChangefeedRetention`(1), `ChangefeedRetentionValue`(8) |

### 3.3 ABI Verification Gap

| Check | Current State | Required |
|-------|---------------|----------|
| ABI probe for v5/CDC | **Not implemented** | Extend `native/probes/abi.c` |
| `lattice_open_options_v5` layout | **Unknown** | Must match `NativeOpenOptionsV5` |
| `lattice_cdc_status_v1` layout | **Unknown** | Must match 56-byte `NativeCdcStatus` |
| CDC symbol exports | **Unknown** | All 9 symbols must export |
| Error code values | **Unknown** | Must match `NativeCdcError` enum |

**Without a CDC-enabled native build, zero ABI verification is possible.**

---

## 4. Native Qualification Evidence — Gap Analysis

### 4.1 Charter Claims vs. Evidence in This Repo

| Charter Claim | Evidence in LatticeDbSharp Repo | Verdict |
|---------------|--------------------------------|---------|
| G01 run 49551957088 passed | **No artifacts, no logs, no references** | **Unsubstantiated** |
| 10 G01 jobs passed | **No job matrix definition found** | **Unsubstantiated** |
| NC01–NC05 implemented | **No test code, no native symbols** | **False for pinned upstream** |
| H1 implemented | **No test code, no native symbols** | **False for pinned upstream** |
| C ABI harness established | **Only v4 ABI probe exists** | **Incomplete** |

### 4.2 What Would Constitute Valid Native Admission Evidence

For LatticeDbSharp to admit a native CDC artifact, the following **minimum evidence package** must exist in `docs/evidence/<commission>/` or be verifiable from upstream CI:

| Evidence | Format | Verification Method |
|----------|--------|---------------------|
| Native build provenance | `asset.json` per RID | `Build-Native.ps1` output |
| ABI manifest | `abi.json` per RID | ABI probe execution |
| Symbol export verification | `asset.json.verifiedExports` | `Build-Native.ps1` nm/NativeLibrary check |
| NC01–NC05 test results | JUnit/TRX + logs | Upstream CI or LatticeDbSharp integration tests |
| H1 crash-recovery results | Test logs + WAL/CDC state verification | Upstream CI |
| C ABI harness results | Test logs + layout verification | `cabi-test` job or upstream equivalent |
| Cross-platform matrix | 3+ RIDs (linux-x64, win-x64, osx-arm64) | GitHub Actions matrix |

---

## 5. Compatibility Between Native Candidate & Managed Implementation

### 5.1 Current Managed Implementation Assumptions

The managed S02 code (HEAD `5c15962`) makes these **hard assumptions** about native CDC:

1. **All 9 CDC symbols exist** — P/Invokes will fail with `EntryPointNotFoundException` if missing
2. **`lattice_open_v5` exists** — Required for CDC provisioning via `ChangefeedRetention` options
3. **`lattice_cdc_status_v1` = 56 bytes, packed** — `NativeCdcStatus` struct layout is fixed
4. **`lattice_cdc_token_v1` = 106 bytes** — `NativeCdcToken` validation enforces this
5. **`lattice_cdc_anchor_v1` = 89 bytes, v2 format** — `NativeCdcAnchor` parser expects version byte=2
6. **Error codes match `NativeCdcError` enum** — `NativeCdcErrorMap` maps specific int codes
7. **Capability bitmask matches `NativeCdcCapabilities`** — `RequiredMask = 0x7F` enforced

### 5.2 Risk if Native ABI Differs

| Mismatch | Managed Consequence | Mitigation |
|----------|---------------------|------------|
| Missing symbols | `EntryPointNotFoundException` at load | ABI probe catches before test |
| Struct size/layout mismatch | Silent memory corruption / wrong values | ABI probe checks offsets/sizes |
| Error code mismatch | Wrong exception thrown / silent swallow | `NativeCdcErrorMap` must match exactly |
| Capability bits differ | `LatticeNativeCompatibilityException` at init | Explicit check in `CdcCapabilities` |
| `lattice_open_v5` signature differs | `NativeErrorCode` / crash | ABI probe checks v5 layout |

**The managed layer has ZERO tolerance for ABI mismatch.** The ABI probe **must** pass before any integration test runs.

---

## 6. Native Admission Decision

### 6.1 Current Verdict

| Criterion | Status |
|-----------|--------|
| Native CDC implementation exists in pinned upstream | **NO** — v0.15.0 has no CDC |
| Native CDC implementation exists in verifiable upstream branch/PR | **UNKNOWN** — PR #26, branch `cdc/v1-native-bridge-s01`, commit `f5ff5c8` not verified |
| Native artifact built with provenance | **NO** — Cannot build what doesn't exist |
| ABI compatibility verified | **NO** — No native CDC to verify against |
| NC01–NC05, H1, C ABI evidence | **NO** — No native CDC to test |
| G01 admission granted | **NO** — Prerequisites unmet |

### 6.2 Required Path Forward

**Option A: Upstream PR #26 Merged (Preferred)**
1. Confirm PR #26 merged into `jeffhajewski/latticedb` main
2. Identify new version tag (e.g., `v0.16.0` or `v0.15.1-cdc`)
3. Update `native/upstream.json` with new version, commit, header, capabilities
4. Add CDC patches to patch set if needed
5. Extend ABI probe for v5/CDC
6. Run `Build-Native.ps1` for all RIDs → produce `asset.json`, `abi.json`
7. Run G02 workflow → qualify managed layer

**Option B: Direct Branch Pin (If PR Stalled)**
1. Verify `cdc/v1-native-bridge-s01` branch has stable commit `f5ff5c8` (or newer)
2. Pin that commit directly in `upstream.json` (with `reference` as branch name or pseudo-tag)
3. Archive header, verify patches, build provenance
4. Same as Option A steps 5–7

**Option C: CDC Research Repo Integration (Amendment 01)**
1. The private `latticedb-native-cdc-research` repo may have CDC implementation
2. Requires owner authorization to promote research → production
3. Must undergo independent qualification per charter §6
4. Same provenance requirements as Option A/B

### 6.3 Recommendation

**Pursue Option A first.** Upstream ownership of native CDC is the correct architectural boundary. The LatticeDbSharp managed layer should not maintain a forked native CDC implementation.

**Block G02 continuation until native CDC artifact is available and provenance-verified.**

---

## 7. Next Phase: R05 — Managed Interoperability Reconciliation

Once native CDC artifact is available, proceed to verify:
- Native ABI compliance (A)
- Ownership/lifetime semantics (B)
- Compatibility with non-CDC consumers (C)
- NC07 witness execution (D)
- Qualification infrastructure (E)

**Current Status: BLOCKED at native admission.**

---