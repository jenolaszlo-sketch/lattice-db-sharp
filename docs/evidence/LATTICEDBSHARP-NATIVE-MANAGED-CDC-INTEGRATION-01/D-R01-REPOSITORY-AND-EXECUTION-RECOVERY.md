# D-R01: Repository and Execution Identity Recovery

**Commission:** LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01 — RECOVERY-AND-CONTINUATION-01  
**Date:** 2026-12-16  
**Phase:** R01 — Recover repository and execution identity

---

## 1. Canonical Repository Identity

### 1.1 LatticeDbSharp (Managed Wrapper) — Canonical Product Repository

| Property | Value |
|----------|-------|
| **GitHub Repository** | https://github.com/jenolaszlo-sketch/lattice-db-sharp |
| **Local Checkout** | `C:\Users\Laszlos\source\repos\LatticeDBSharp` |
| **Git Common Directory** | `C:\Users\Laszlos\source\repos\LatticeDBSharp\.git` |
| **Configured Remote (origin)** | `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git` (fetch/push) |
| **Current Local Branch** | `cdc/v2-managed-interop-s02-clean` |
| **Local HEAD Revision** | `5c15962d31e1da4b549efe4138f79fe90ce87e76` |
| **Remote HEAD Revision (origin/cdc/v2-managed-interop-s02-clean)** | `5c15962d31e1da4b549efe4138f79fe90ce87e76` |
| **Working Tree State** | Clean (no uncommitted changes) |
| **Untracked/Partial Artifacts** | `bin/`, `obj/`, `artifacts/`, `BenchmarkDotNet.Artifacts/` (build outputs, not committed) |

**Verification:** Local and remote HEAD are identical. Branch is up-to-date with origin. No local modifications.

### 1.2 Upstream LatticeDB (Native Engine) — Pinned Dependency

| Property | Value |
|----------|-------|
| **GitHub Repository** | https://github.com/jeffhajewski/latticedb |
| **Pinned Version** | v0.15.0 |
| **Pinned Commit** | `9800159e22e200f2b6888c7c6be1810adb695506` |
| **Manifest Location** | `native/upstream.json` (schema v1, verified) |
| **Archived Header** | `native/include/lattice.h` (SHA-256: `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e`) |
| **Patch Set** | `latticedb-v0.15.0-durable-recovery` (1 patch: durable-recovery) |
| **Patch Manifest** | `native/patches/latticedb-v0.15.0.json` (SHA-256: `4aeb76b8be1a525a759ae6c2b40567acff2aa6b8731ecda3086cf27f9e018522`) |
| **Supported RIDs** | linux-x64, win-x64 (verified); osx-arm64 (candidate) |
| **Zig Version** | 0.16.0 (pinned via `native/zig-toolchains.json`) |

**Verification:** Upstream manifest verified by `eng/Verify-UpstreamManifest.ps1`. Header hash matches. Patch manifest hash matches. Patch applies cleanly to pinned commit. Zig toolchain manifest validates.

---

## 2. CDC Native Implementation — Upstream Branch Status

### 2.1 Historical Reference (from Commission Description)

| Claim | Value | Status |
|-------|-------|--------|
| Native transaction bridge implemented | — | **Not in pinned upstream (v0.15.0)** |
| Last known admitted native revision | `f5ff5c8` | **Not found in LatticeDbSharp repo** |
| Native branch | `cdc/v1-native-bridge-s01` | **Not in LatticeDbSharp repo** |
| Hosted G01 qualification run | `49551957088` | **Not verifiable from LatticeDbSharp** |
| NC01–NC05 implemented | — | **Not in pinned upstream header** |
| H1 crash-recovery witnesses | — | **Not in pinned upstream header** |
| C ABI qualification harness | — | **Not in pinned upstream** |

### 2.2 Actual State: Native CDC Not Present in Pinned Upstream

The pinned upstream LatticeDB v0.15.0 (`9800159e22e200f2b6888c7c6be1810adb695506`) **does not export CDC symbols**. Verification:

- `native/include/lattice.h` contains no `lattice_cdc_*` or `lattice_open_v5` declarations
- `native/probes/abi.c` probes only v4 open options, not v5 or CDC
- `native/capabilities.json` lists no CDC features
- Patch set `latticedb-v0.15.0-durable-recovery` modifies only `database.zig` and `wal.zig` (WAL durability), not CDC

**Conclusion:** The "native CDC implementation" referenced in the historical summary exists (if at all) in a **separate upstream branch** (`cdc/v1-native-bridge-s01` in `jeffhajewski/latticedb`), not in the pinned v0.15.0 that LatticeDbSharp currently builds against.

### 2.3 Upstream CDC References (External)

| Reference | URL | Status |
|-----------|-----|--------|
| Upstream Issue | https://github.com/jeffhajewski/latticedb/issues/25 | Referenced, not verified |
| Upstream PR | https://github.com/jeffhajewski/latticedb/pull/26 | Referenced, not verified |
| CDC Research Repo (Amendment 01) | `latticedb-native-cdc-research` (private) | Owner-authorized exception, not consolidated |

**Action Required:** The native CDC integration **cannot be qualified** against the current pinned upstream. Either:
1. Upstream CDC PR #26 must be merged and a new LatticeDB version pinned, OR
2. A CDC-enabled native build must be sourced from the `cdc/v1-native-bridge-s01` branch with full provenance.

---

## 3. Managed CDC Implementation — Current State (S02)

### 3.1 Branch and Revision

| Property | Value |
|----------|-------|
| **Branch** | `cdc/v2-managed-interop-s02-clean` |
| **Current HEAD** | `5c15962d31e1da4b549efe4138f79fe90ce87e76` |
| **Commit History (S02 increments)** | See Section 3.2 |

### 3.2 S02 Implementation Commits (Chronological)

| Commit | Short SHA | Message | Area |
|--------|-----------|---------|------|
| Base | `47e0278` | Implement managed CDC interoperability layer (P/Invoke + v5 open + child leases) | Core interop |
| C01 | `790e2e5` | Fix NativeCdcException constructor parameter name | Exception mapping |
| C02 | `8000ae9` | Fix NC07 - CDC lease ownership for database close | Lifetime/ownership |
| C03 | `21b1ced` | Fix NativeCdcStatus struct layout for ABI compatibility | ABI layout |
| C04 | `9bb59f8` | Add G02 hosted qualification workflow (cdc-qualification.yml) | CI/CD |
| C05 (HEAD) | `5c15962` | Fix SafeCdcLeaseHandle ownership - change ownsHandle to true | SafeHandle semantics |

### 3.3 Implemented Managed CDC Surface

**P/Invoke Layer (`src/LatticeDbSharp/Interop/NativeMethods.cs`):**
- `CdcInfo` → `lattice_cdc_info_v1`
- `CdcEnroll` → `lattice_cdc_enroll_v1`
- `CdcStatus` → `lattice_cdc_status_v1`
- `CdcAnchor` → `lattice_cdc_anchor_v1`
- `CdcAudit` → `lattice_cdc_audit_v1`
- `CdcVerify` → `lattice_cdc_verify_v1`
- `CdcRead` → `lattice_cdc_read_v1`
- `CdcTrim` → `lattice_cdc_trim_v1`
- `OpenV5` → `lattice_open_v5` (CDC provisioning)

**Type Definitions (`src/LatticeDbSharp/Interop/NativeCdc.cs`):**
- `NativeCdcCapabilities` (bitmask, matches native v1 spec)
- `NativeCdcStatus` (56-byte struct, `LayoutKind.Sequential, Pack=1`)
- `NativeCdcToken` (106-byte record: 16B history + 1B kind + 89B anchor)
- `NativeCdcAnchor` (89-byte v2 anchor: sequences, counts, digests)
- `NativeCdcError` enum + `NativeCdcErrorMap` + `NativeCdcException`

**Ownership & Lifetime (`src/LatticeDbSharp/Interop/NativeHandles.cs`):**
- `SafeCdcLeaseHandle` : `SafeHandleZeroOrMinusOneIsInvalid` with `ownsHandle: true`
- Acquires `DangerousAddRef` on parent `SafeLatticeDatabaseHandle`
- `ReleaseHandle()` calls `DangerousRelease()` on parent + owner callback
- Active lease tracking in `LatticeDatabase` (`activeCdcLeases` counter)

**Database Integration (`src/LatticeDbSharp/LatticeDatabase.cs`):**
- `AcquireCdcLease()` / `ReleaseCdcChild()` — lease lifecycle
- Internal CDC operations: `GetCdcCapabilities()`, `CdcEnroll()`, `CdcStatus()`, `CdcAnchor()`, `CdcAudit()`, `CdcVerify()`, `CdcRead()`, `CdcTrim()`
- Close rejects active CDC leases (NC07 negative control)

**Public API (Unshipped — `PublicAPI.Unshipped.txt`):**
- `LatticeNative.IsCdcAvailable` (bool)
- `LatticeNative.CdcCapabilities` (ulong)
- `LatticeDatabaseOptions.ChangefeedRetention` (byte)
- `LatticeDatabaseOptions.ChangefeedRetentionValue` (ulong)

**Open Options v5 (`src/LatticeDbSharp/Interop/NativeOpenOptionsV5.cs`):**
- `NativeOpenOptionsV5` struct with CDC retention fields
- `CreateForCdc()` factory for CDC provisioning

---

## 4. Qualification Infrastructure — G02 Workflow

### 4.1 Workflow Definition (`.github/workflows/cdc-qualification.yml`)

| Job | Runner | Purpose |
|-----|--------|---------|
| `native-ubuntu-x64` | ubuntu-24.04 | Build native, run CDC integration tests |
| `native-windows-x64` | windows-2025 | Build native, run CDC integration tests |
| `native-macos-arm64` | macos-15 | Build native, run CDC integration tests |
| `cabi-test` | ubuntu-24.04 | Run C ABI tests (needs native-linux-x64) |

**Key Properties:**
- Triggers on push to `cdc/v2-managed-interop-s02-clean`
- Verifies upstream manifest (`Verify-UpstreamManifest.ps1 -VerifyRemote`)
- Installs pinned Zig 0.16.0 per RID
- Builds native with patch set (`Build-Native.ps1`)
- Runs `dotnet test` on `LatticeDbSharp.IntegrationTests` with `LATTICEDBSHARP_NATIVE_TESTS=true`
- Uploads staging artifacts (library, abi.json, asset.json)

### 4.2 G02 Execution History (GitHub Actions)

| Run ID | Commit | Branch | Status | Jobs | Notes |
|--------|--------|--------|--------|------|-------|
| 49757707478 | `9bb59f8` (Add G02 workflow) | cdc/v2-managed-interop-s02-clean | **Failure** | 0 jobs | Workflow parsed but no jobs created |
| 49765760944 | `5c15962` (HEAD, SafeCdcLeaseHandle fix) | cdc/v2-managed-interop-s02-clean | **Failure** | 0 jobs | Workflow parsed but no jobs created |

**Critical Finding:** Both G02 workflow runs show **zero jobs executed**. The workflow YAML is syntactically valid but GitHub Actions did not dispatch any job matrix. Likely cause: branch name pattern mismatch or workflow dispatch failure.

### 4.3 Local Test State

| Test Project | Tests | Status | Notes |
|--------------|-------|--------|-------|
| `LatticeDbSharp.Tests` (unit) | 16 (incl. 4 NC07) | **Pass (local, no native)** | NC07 tests skipped (`Skip` attribute) |
| `LatticeDbSharp.IntegrationTests` | 3 CDC ABI tests + feasibility | **Skipped (no native)** | Require `LATTICEDBSHARP_NATIVE_TESTS` env var |

**NC07 Negative Controls (4 tests, all skipped locally):**
1. `Nc07_database_close_rejects_active_cdc_lease`
2. `Nc07_database_close_succeeds_without_active_lease`
3. `Nc07_acquire_release_lease_balances_counter`
4. `Nc07_lease_protects_during_cdc_operation`

---

## 5. Existing CDC Branches (Local & Remote)

| Branch | Local HEAD | Remote HEAD | Status |
|--------|------------|-------------|--------|
| `cdc/v2-managed-interop-s02` | `5c15962` | `5c15962` | Pre-cleanup version |
| `cdc/v2-managed-interop-s02-clean` | `5c15962` | `5c15962` | **Current working branch** |
| `cdc/v2-s03-preservation` | (diverged) | (diverged) | Future stage branch |
| `cdc/v1-native-bridge-s01` | **Not present** | **Not present** | Native branch (upstream) |

---

## 6. Worktree Inventory

```powershell
> git worktree list
C:\Users\Laszlos\source\repos\LatticeDBSharp  5c15962d [cdc/v2-managed-interop-s02-clean]
```

**Only one worktree exists** (the canonical checkout). No additional worktrees created. Compliant with governance.

---

## 7. Outstanding Artifacts & Evidence Gaps

| Artifact | Location | Status |
|----------|----------|--------|
| Native CDC library (CDC-enabled) | Not built | **Missing — upstream CDC not in pinned version** |
| G02 workflow job logs | GitHub Actions | **Missing — 0 jobs dispatched** |
| NC01–NC05 execution evidence | N/A | **Not applicable — native CDC not available** |
| H1 crash-recovery evidence | N/A | **Not applicable — native CDC not available** |
| C ABI harness evidence | N/A | **Not applicable — native CDC not available** |
| ABI manifest for v5/CDC | `native/staging/*/abi.json` | **Not generated — native build fails CDC symbol check** |

---

## 8. Recovery Summary for R01

| Item | Finding |
|------|---------|
| **Canonical managed repo** | Verified: `C:\Users\Laszlos\source\repos\LatticeDBSharp`, branch `cdc/v2-managed-interop-s02-clean`, HEAD `5c15962d31e1da4b549efe4138f79fe90ce87e76` |
| **Canonical native repo** | Upstream `jeffhajewski/latticedb` pinned at v0.15.0 (`9800159e22e200f2b6888c7c6be1810adb695506`) — **CDC not present** |
| **Native CDC branch** | Referenced as `cdc/v1-native-bridge-s01` at `f5ff5c8` — **not in LatticeDbSharp repo, not verified** |
| **Managed S02 implementation** | Complete at C05 (HEAD). All 8 CDC P/Invokes, types, ownership, lease tracking, NC07 witnesses implemented. |
| **G02 qualification** | **Failed to execute** — workflow dispatched but 0 jobs ran. No hosted evidence produced. |
| **Native interoperability** | **Blocked** — pinned upstream lacks CDC exports. Managed layer cannot be qualified against current native. |
| **NC07 witnesses** | Implemented but **unexecuted** — require native CDC library. |
| **Resource admission** | Workstation has sufficient capacity for managed builds; native builds require hosted runners. |

---

## 9. Next Phase: R02 — Architectural Authority Recovery

Proceed to locate and validate the sealed architecture governing CDC integration, including:
- Implementation plan with stage sequence
- Native ABI contract (v5 open options, CDC v1 symbols)
- Managed interoperability contract
- Negative control registry (NC01–NC07, H1)
- Stage admission rules

**Critical Prerequisite for Continuation:** Native CDC implementation must be sourced, built, and provenance-verified before any downstream qualification can proceed.

---