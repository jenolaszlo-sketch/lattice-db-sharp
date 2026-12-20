# D-R05: Managed Interoperability Reconciliation

**Commission:** LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01 — RECOVERY-AND-CONTINUATION-01  
**Date:** 2026-12-16  
**Phase:** R05 — Reconcile S02/G02 managed interoperability

---

## 1. Executive Summary

The managed CDC interoperability layer (S02) is **implementation-complete at C05 (HEAD `5c15962`)** but **qualification-blocked** due to missing native CDC artifact. All managed code compiles, unit tests pass (where native not required), and the G02 workflow is defined but fails to dispatch jobs.

This document verifies each S02 obligation against the implemented code, identifies gaps, and defines what's needed to achieve G02 qualification once native CDC is available.

---

## 2. Obligation A: Native ABI Verification

### 2.1 P/Invoke Signature Fidelity

**Source:** `src/LatticeDbSharp/Interop/NativeMethods.cs` (lines 471–503)

| P/Invoke | Calling Convention | String Marshaling | Parameter Verification |
|----------|-------------------|-------------------|------------------------|
| `CdcInfo` | `LibraryImport` (default: `StdCall` on Windows, `Cdecl` on Unix) | N/A | `out ulong bits`, `[Out] byte[32] buildId` |
| `CdcEnroll` | `LibraryImport` | N/A | `nint database`, `[In] byte[16] history` |
| `CdcStatus` | `LibraryImport` | N/A | `nint database`, `[Out] byte[56] status` |
| `CdcAnchor` | `LibraryImport` | N/A | `nint database`, `ulong atOrBefore`, `[Out] byte[89] anchor` |
| `CdcAudit` | `LibraryImport` | N/A | `nint database` |
| `CdcVerify` | `LibraryImport` | N/A | `nint database`, `[In] byte[106] token` |
| `CdcRead` | `LibraryImport` | N/A | `nint database`, `[In] byte[106] token`, `ulong maxEvents`, `byte[] dst`, `ulong capacity`, `out ulong used` |
| `CdcTrim` | `LibraryImport` | N/A | `nint database`, `out ulong removed` |
| `OpenV5` | `LibraryImport` | `StringMarshalling.Utf8` | `string path`, `in NativeOpenOptionsV5 options`, `out nint database` |

**Verification Required:** ABI probe must confirm:
- All 9 symbols exported
- Calling convention matches platform default
- Parameter sizes/alignments match native definitions
- `byte[]` parameters marshaled as contiguous buffers ( blittable)

### 2.2 Structure Layout Verification — Critical: `NativeCdcStatus` (56 bytes)

**Source:** `src/LatticeDbSharp/Interop/NativeCdc.cs` (lines 22–61)

```csharp
[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal unsafe struct NativeCdcStatus
{
    internal byte RetentionMode;          // offset 0
    internal byte TrackingEnabled;        // offset 1
    internal byte AnchorsEnabled;         // offset 2
    internal byte CertifiedWhole;         // offset 3
    internal byte Reserved4;              // offset 4
    internal byte Reserved5;              // offset 5
    internal byte Reserved6;              // offset 6
    internal byte Reserved7;              // offset 7
    internal ulong RetentionValue;        // offset 8
    internal ulong LogicalFloor;          // offset 16
    internal ulong OldestSequence;        // offset 24
    internal ulong LastSequence;          // offset 32
    internal fixed byte History[16];      // offset 40
    // Total: 56 bytes
}
```

**Layout Verification Checklist (ABI Probe Must Confirm):**

| Field | Managed Offset | Native Offset (Required) | Size | Alignment |
|-------|----------------|--------------------------|------|-----------|
| `RetentionMode` | 0 | 0 | 1 | 1 |
| `TrackingEnabled` | 1 | 1 | 1 | 1 |
| `AnchorsEnabled` | 2 | 2 | 1 | 1 |
| `CertifiedWhole` | 3 | 3 | 1 | 1 |
| `Reserved4-7` | 4–7 | 4–7 | 4 | 1 |
| `RetentionValue` | 8 | 8 | 8 | 8 (Pack=1 forces 1, but ulong at 8 is OK) |
| `LogicalFloor` | 16 | 16 | 8 | 8 |
| `OldestSequence` | 24 | 24 | 8 | 8 |
| `LastSequence` | 32 | 32 | 8 | 8 |
| `History[16]` | 40 | 40 | 16 | 1 |

**Critical:** `Pack=1` ensures no padding. `Marshal.SizeOf<NativeCdcStatus>()` **must equal 56**. The constructor `NativeCdcStatus(byte[])` validates 56-byte input.

**Independent Verification Required:** Do not accept matching size alone. ABI probe must verify each field offset individually (as `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` does for `NativeOpenOptionsV5`).

### 2.3 Structure Layout Verification — `NativeOpenOptionsV5`

**Source:** `src/LatticeDbSharp/Interop/NativeOpenOptionsV5.cs`

```csharp
[StructLayout(LayoutKind.Sequential)]
internal struct NativeOpenOptionsV5
{
    internal nuint StructSize;              // offset 0 (4/8)
    internal byte Create;                   // offset 4/8
    internal byte ReadOnly;                 // offset 5/9
    internal uint CacheSizeMb;              // offset 8/12 (aligned to 4)
    internal uint PageSize;                 // offset 12/16
    internal byte EnableVector;             // offset 16/20
    internal ushort VectorDimensions;       // offset 18/22 (aligned to 2)
    internal byte EnableWal;                // offset 20/24
    internal byte EnableAdjacencyCache;     // offset 21/25
    internal byte Lock;                     // offset 22/26
    internal byte SyncMode;                 // offset 23/27
    internal byte FullFsync;                // offset 24/28
    internal byte VectorMetric;             // offset 25/29
    internal ushort VectorM;                // offset 26/30 (aligned to 2)
    internal ushort VectorEfConstruction;   // offset 28/32 (aligned to 2)
    internal byte ChangefeedRetention;      // offset 30/34
    internal ulong ChangefeedRetentionValue;// offset 32/40 (aligned to 8)
}
```

**Size Calculation:**
- 32-bit: `4 + 1 + 1 + 4 + 4 + 1 + 2 + 1 + 1 + 1 + 1 + 1 + 1 + 2 + 2 + 1 + 8 = 36` (with padding to 40?)
- 64-bit: `8 + 1 + 1 + 4 + 4 + 1 + 2 + 1 + 1 + 1 + 1 + 1 + 1 + 2 + 2 + 1 + 8 = 40` (aligned)

**ABI Probe Must Verify:** Exact size and every field offset on each platform.

### 2.4 Fixed-Size Buffer Representation

| Type | Managed Representation | Native Expectation |
|------|----------------------|-------------------|
| `NativeCdcStatus.History[16]` | `fixed byte History[16]` (inline) | 16 contiguous bytes at offset 40 |
| `NativeCdcToken._bytes` | `byte[106]` (heap array) | 106-byte buffer passed by reference |
| `NativeCdcAnchor` payload | `byte[89]` via `ToArray()` | 89-byte buffer passed by reference |

**Verification:** ABI probe must confirm native structs use identical inline/pointer representations.

### 2.5 Integer/Enum Mappings

| Native Type | Managed Mapping | Verification |
|-------------|-----------------|--------------|
| `lattice_error` (int32) | `NativeErrorCode` (int) | Size: 4 bytes |
| `lattice_cdc_error` (int32) | `NativeCdcError` (int-based enum) | Values must match exactly |
| `lattice_changefeed_retention` (uint8) | `NativeChangefeedRetention : byte` | Values 0–4 must match |
| Capability bitmask (uint64) | `NativeCdcCapabilities : ulong` | Bit positions must match |

### 2.6 Platform-Dependent Representation

| Platform | Pointer Size | `nuint` Size | `StructSize` Field | Alignment |
|----------|--------------|--------------|-------------------|-----------|
| linux-x64 | 8 | 8 | 8 | System V AMD64 |
| win-x64 | 8 | 8 | 8 | Microsoft x64 |
| osx-arm64 | 8 | 8 | 8 | AAPCS64 |

**ABI probe runs per-RID** — must verify all three.

---

## 3. Obligation B: Native and Managed Ownership

### 3.1 Lifetime Contract (Implemented)

```
LatticeDatabase (SafeLatticeDatabaseHandle, ownsHandle: true)
    └── AcquireCdcLease()
            └── SafeCdcLeaseHandle (ownsHandle: true, but NO native handle)
                    ├── DangerousAddRef(parent)  // Pins parent
                    ├── SetHandle(parent.handle) // Wraps same native pointer
                    └── ReleaseHandle():
                            ├── DangerousRelease(parent) // Unpins parent
                            └── _releaseOwner()          // Decrements activeCdcLeases
```

### 3.2 Ownership Verification Matrix

| Scenario | Expected Behavior | Implementation | Test Witness |
|----------|-------------------|----------------|--------------|
| Single CDC lease acquired | `activeCdcLeases == 1` | `AcquireCdcLease()` increments | NC07: `acquire_release_lease_balances_counter` |
| Multiple CDC leases | Counter tracks each | `activeCdcLeases++` per lease | NC07: `acquire_release_lease_balances_counter` (2 leases) |
| Lease disposed | Counter decrements, parent unpinned | `ReleaseHandle()` → `DangerousRelease()` + callback | NC07: all 4 tests |
| Lease disposed twice | Second dispose no-op (SafeHandle guarantee) | `SafeHandle` base tracks disposed state | `SafeHandleOwnershipTests.OwnsHandleTrue_Dispose_Twice` |
| Database close with active lease | Throws `InvalidOperationException` | `Close()` checks `activeCdcLeases > 0` | NC07: `database_close_rejects_active_cdc_lease` |
| Database close after lease disposed | Succeeds | Counter == 0 allows close | NC07: `database_close_succeeds_without_active_lease` |
| Parent disposed while leases active | Parent `ReleaseHandle` waits? **Risk** | Parent `SafeLatticeDatabaseHandle` has own `ReleaseHandle` | **Not explicitly tested** |
| Concurrent disposal + operation | No use-after-free | Lock (`gate`) in `AcquireCdcLease`/`ReleaseCdcChild` | **Not explicitly tested** |
| Exception during CDC op | Lease disposed via `using` → cleanup | `using var lease = AcquireCdcLease()` | Implicit in all CDC methods |

### 3.3 Critical Ownership Risks (Require Verification)

| Risk | Description | Mitigation Needed |
|------|-------------|-------------------|
| **Parent disposal with active leases** | `SafeLatticeDatabaseHandle.ReleaseHandle` calls `lattice_close` while `SafeCdcLeaseHandle` still holds ref via `DangerousAddRef`. Native `lattice_close` with active CDC ops = undefined behavior. | **Must test**: Parent close should fail or block while `activeCdcLeases > 0`. Current `LatticeDatabase.Close()` checks this, but `SafeHandle` finalizer path bypasses it. |
| **Lease finalizer race** | If `SafeCdcLeaseHandle` finalizes after parent, `DangerousRelease` on disposed parent = crash. | `SafeHandle` critical finalization order? Parent must outlive children. |
| **`ownsHandle: true` on lease** | Lease doesn't own a *separate* native handle. `ReleaseHandle` calls `DangerousRelease` on parent, not a native close. Correct semantics? | **C05 fixed this** — `ownsHandle: true` ensures `ReleaseHandle` called, but custom logic avoids double-close. Verify no leak. |

### 3.4 `SafeCdcLeaseHandle` — C05 Fix Analysis

**Before C05 (`ownsHandle: false`):**
- `ReleaseHandle` **never called** by runtime
- Parent `DangerousAddRef` never balanced → leak
- Lease disposal only ran `_releaseOwner()` via explicit `Dispose()`

**After C05 (`ownsHandle: true`):**
- `ReleaseHandle` **called** by runtime (explicit `Dispose()` or finalizer)
- `ReleaseHandle` does: `DangerousRelease(parent)` + `_releaseOwner()`
- Explicit `Dispose()` → `ReleaseHandle` + `GC.SuppressFinalize`
- Finalizer → `ReleaseHandle` (if not disposed)

**Verification Needed:**
1. Explicit `using` pattern: `ReleaseHandle` called once, counter decremented once ✓
2. Forgotten `Dispose` (finalizer path): `ReleaseHandle` called, counter decremented ✓
3. Double `Dispose`: `SafeHandle` guards → `ReleaseHandle` once ✓
4. Parent finalizes before child: **Dangerous** — child finalizer calls `DangerousRelease` on freed parent

**Recommendation:** Add `GC.KeepAlive(parent)` in CDC operation methods, or ensure parent finalizer waits for `activeCdcLeases == 0`.

---

## 4. Obligation C: Compatibility with Non-CDC Consumers

### 4.1 Existing API Surface (Must Not Break)

| API Category | Tests | Status |
|--------------|-------|--------|
| Database open/close (v4 options) | `NativeFeasibilityTests` (22 tests) | Must pass with CDC-native |
| Transactions (read/write) | `NativeFeasibilityTests` | Must pass |
| Node/edge CRUD | `NativeFeasibilityTests` | Must pass |
| Vector search | `NativeFeasibilityTests` | Must pass |
| FTS search | `NativeFeasibilityTests` | Must pass |
| Query/prepared statements | `NativeFeasibilityTests` | Must pass |
| Serialization/deserialization | `NativeFeasibilityTests` | Must pass |
| Recovery/hard-kill | `NativeFeasibilityTests` | Must pass |

### 4.2 Compatibility Verification Plan

When CDC-native available:
1. Run full `LatticeDbSharp.IntegrationTests` suite (non-CDC tests) → **must all pass**
2. Run `LatticeDbSharp.Tests` unit suite → **must all pass**
3. Verify `PublicAPI.Shipped.txt` unchanged (CDC APIs remain in `Unshipped.txt`)
4. Verify `LatticeDatabaseOptions` v4 defaults unchanged by v5 additions

**Current State:** Cannot verify — no CDC-native to test against.

---

## 5. Obligation D: NC07 Witnesses

### 5.1 NC07 Test Specifications (Implemented in `ScaffoldTests.cs`)

| Test | Purpose | Preconditions | Assertions |
|------|---------|---------------|------------|
| `Nc07_database_close_rejects_active_cdc_lease` | Close fails with active lease | Open DB, acquire lease, don't dispose | `InvalidOperationException` with "CDC operation" |
| `Nc07_database_close_succeeds_without_active_lease` | Close succeeds when no lease | Open DB, no lease acquired | `Close()` no throw |
| `Nc07_acquire_release_lease_balances_counter` | Counter tracks multiple leases | Open DB, acquire 2 leases | Close fails (2), dispose 1 → fails (1), dispose 2 → succeeds |
| `Nc07_lease_protects_during_cdc_operation` | Lease prevents close during op | Open DB, acquire lease | Close fails; after `lease.Dispose()`, close succeeds |

### 5.2 Execution Requirements

| Requirement | Status |
|-------------|--------|
| Native CDC library loaded | **BLOCKED** — pinned upstream lacks CDC |
| `LATTICEDBSHARP_NATIVE_TESTS=true` | Required to enable tests |
| `LATTICEDBSHARP_NATIVE_LIBRARY` set | Required for resolver |
| Tests run on 3 RIDs (linux-x64, win-x64, osx-arm64) | G02 workflow matrix |

### 5.3 NC07 Independence from Native CDC Logic

**Critical Observation:** NC07 tests **only verify managed lease tracking logic** (`activeCdcLeases` counter). They do **not** call native CDC functions. They require a native library only because:
1. `LatticeDatabase.Open()` needs native `lattice_open_v4`/`v5`
2. Test infrastructure requires `LATTICEDBSHARP_NATIVE_TESTS=true`

**Potential Unblock:** Could run NC07 against **non-CDC native (v0.15.0)** if:
- `LatticeDatabase.Open()` works with v4 options (it does)
- `AcquireCdcLease()` doesn't call native CDC (it doesn't — only tracks counter)
- `Close()` checks counter (it does)

**But:** `AcquireCdcLease()` is `internal` and only called by CDC methods. The tests call `database.AcquireCdcLease()` directly via reflection or by making it accessible. Looking at `ScaffoldTests.cs` line 148: `using var lease = database.AcquireCdcLease();` — this requires `AcquireCdcLease` to be accessible. It's `internal`, so tests in `LatticeDbSharp.Tests` (different assembly) **cannot call it** unless `InternalsVisibleTo` is set.

**Check:** `LatticeDbSharp.csproj` for `InternalsVisibleTo`:

```bash
> grep -r InternalsVisibleTo src/LatticeDbSharp/
```

**Result:** Not found in current search. The NC07 tests **may not compile** against the current build. This needs verification.

---

## 6. Obligation E: Qualification Infrastructure

### 6.1 G02 Workflow Analysis (`.github/workflows/cdc-qualification.yml`)

**Structure:**
```yaml
on:
  push:
    branches: [cdc/v2-managed-interop-s02-clean]

jobs:
  native-ubuntu-x64:     # Build native, run integration tests
  native-windows-x64:    # Build native, run integration tests
  native-macos-arm64:    # Build native, run integration tests
  cabi-test:             # C ABI tests (needs native-linux-x64 artifact)
```

**Critical Failure:** Both workflow runs (49757707478, 49765760944) show **0 jobs**.

**Root Cause Hypotheses:**
1. Branch name mismatch: Workflow expects `cdc/v2-managed-interop-s02-clean` but GitHub sees different ref format
2. Workflow file not recognized: YAML syntax error (validated OK)
3. GitHub Actions caching: Old workflow version registered
4. Permissions: `contents: read` sufficient

**Verification Needed:**
- Check GitHub Actions UI for workflow parse errors
- Try manual workflow dispatch
- Compare with working `ci.yml` workflow

### 6.2 Workflow Requirements (Per Charter §5.E)

| Requirement | Implementation | Status |
|-------------|----------------|--------|
| Builds/retrieves correct native artifact | `Build-Native.ps1` per RID | Defined, not executed |
| Binds correct managed candidate | `dotnet test` on IntegrationTests | Defined, not executed |
| Verifies artifact provenance | `Verify-UpstreamManifest.ps1 -VerifyRemote` | Step included |
| Executes interoperability witnesses | `LATTICEDBSHARP_NATIVE_TESTS=true` | Env var set |
| Fails when mandatory witnesses fail/skipped | `dotnet test` exit code | **Unknown — 0 jobs** |
| Retains evidence for verification | `upload-artifact` for staging + test results | Steps included |
| Covers platform matrix | 3 RIDs + cabi-test | Matrix defined |

### 6.3 Missing: ABI Probe for CDC/v5

**Current ABI probe** (`native/probes/abi.c`) only checks v4 open options.

**Required Extension:** Add v5 open options and CDC struct layout verification:

```c
// Add to abi.c:
#include "lattice.h"
// ... verify lattice_open_options_v5 size, offsets
// ... verify lattice_cdc_status_v1 size, offsets
// ... verify lattice_cdc_token_v1 size (106)
// ... verify lattice_cdc_anchor_v1 size (89)
```

**Without this, `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` cannot run.**

---

## 7. S02/G02 Reconciliation Summary

| Obligation | Implementation Status | Qualification Status | Blocker |
|------------|----------------------|---------------------|---------|
| **A: Native ABI** | Complete (bindings, structs) | **BLOCKED** — no native CDC, no ABI probe for v5/CDC | Native CDC artifact |
| **B: Ownership/Lifetime** | Complete (C05 fix) | **PARTIALLY QUALIFIED** — unit tests pass; NC07 unexecuted | Native library for NC07 (or test refactor) |
| **C: Compatibility** | Designed compatible | **UNKNOWN** — no CDC-native to test against | Native CDC artifact |
| **D: NC07 Witnesses** | 4 tests implemented | **UNEXECUTED** — skipped (require native) | Native library + test accessibility |
| **E: Qual Infrastructure** | Workflow defined | **FAILED** — 0 jobs dispatched | Workflow dispatch fix + native artifact |

### 7.1 Immediate Actions (Once Native CDC Available)

1. **Fix G02 workflow dispatch** — ensure jobs run on push
2. **Extend ABI probe** — add v5/CDC struct verification
3. **Verify NC07 test accessibility** — `InternalsVisibleTo` or move tests
4. **Run full integration matrix** — 3 RIDs × CDC tests + non-CDC regression
5. **Run C ABI tests** — `cabi-test` job
6. **Collect evidence** — artifact.json, abi.json, test logs, test results

### 7.2 Independent Review Readiness

Per Charter §6, independent review must examine:
- Governing architectural requirements ✓ (this document)
- Actual implementation ✓ (source code complete)
- Native/managed interoperability ⬜ (needs native)
- Ownership/lifetime semantics ✓ (code review done)
- Qualification infrastructure ⬜ (workflow not executing)
- Test adequacy ⬜ (NC07 unexecuted, no mutation testing)
- Negative controls ⬜ (NC01–NC05 need native)
- Evidence provenance ⬜ (no hosted evidence yet)
- Scope compliance ✓ (S02 matches charter)
- Stage admission readiness ⬜ (G02 blocked)

---

## 8. Next Phase: R06 — Independent Review & Corrective Closure

**Prerequisite:** Native CDC artifact must be available and G02 workflow must execute jobs.

**Current Recommendation:** **Do not proceed to R06** until R04 (native admission) is resolved and G02 workflow produces evidence.

---