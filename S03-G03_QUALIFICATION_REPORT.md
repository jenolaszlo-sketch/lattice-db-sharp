# S03/G03 Qualification Report

**Commission:** LATTICEDBSHARP-CDC-S03-G03-HOSTED-QUALIFICATION-01  
**Repository:** jenolaszlo-sketch/lattice-db-sharp  
**Branch:** cdc/v3-managed-implementation-s03  
**Date:** Sun Dec 20 2026

---

## 1. Governing Candidate and Dependency Revisions

| Component | Full SHA | Source | Status |
|-----------|----------|--------|--------|
| S03/G03 managed candidate | `b974a25559a6e81e318a3591005192cca3003fee` | HEAD of `cdc/v3-managed-implementation-s03` | Committed + pushed |
| S02/G02 managed baseline | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | HEAD of `cdc/v2-managed-interop-s02-clean` | Preserved, unchanged |
| Native S01/G01 dependency | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | `native/upstream.json` (immutable) | Preserved, unchanged |
| Native header SHA-256 | `c26921a3c0a7c73172b12ef60989b9fe5f8971802ca6d84a89f4db424298e1db` | `native/include/lattice.h` | Verified |

Ancestry: `b974a25 → fecf795 → 93fd6f0 → bd0cea0 → 92e3b6b → ca3fc87 → 4017c62 → 9425c53` (S03 built on S02 baseline).  
Remote synchronization: branch pushed to `origin`, working tree clean.

---

## 2. Corrective Change Verification (LatticeDatabase.cs)

### Brace correction

The `Open(string, LatticeDatabaseOptions?)` method had a missing closing brace on the `else` (V4) block, trapping the common post-open logic inside V4 only. When `useV5` was true, the method fell through with no return, causing CS0161.

**Fix:** Restored proper brace structure so both V4 and V5 paths fall through to shared code:

```csharp
if (useV5)
{
    // V5 path: OpenV5 (with CDC bridge probe)
}
else
{
    // V4 path: OpenV4
}

// Common: error validation, null-handle check, return
NativeError.ThrowIfFailed(error, "database/open");
if (nativeHandle == nint.Zero) { throw new LatticeException(...); }
return new LatticeDatabase(normalizedPath, new SafeLatticeDatabaseHandle(nativeHandle));
```

### CDC bridge initialization (native contract requirement)

The native header (`native/include/lattice.h`, lines 891-940) states: "Probe lattice_cdc_info_v1 before any other call." Without this probe, `lattice_cdc_enroll_v1` returns `PROTOCOL (-16)` even when the database is opened with V5 CDC options.

**Fix:** Added `_ = LatticeNative.CdcCapabilities;` before `OpenV5` (when `useV5` is true) and before `CdcEnroll` in `EnrollCdc`.

### Verification results

| Criterion | Result |
|-----------|--------|
| Both V4 and V5 paths execute common error validation | ✅ Verified by code inspection |
| Both V4 and V5 paths execute null-handle check | ✅ Verified by code inspection |
| Both V4 and V5 paths execute return logic | ✅ Verified by code inspection |
| Build: 0 warnings, 0 errors | ✅ `dotnet build --configuration Release` |
| 18+ passing tests reproduced | ✅ 18 passed (Tests project) |
| 4 NC07 skips reproduced | ✅ 4 NC07 skipped (Tests project) |

---

## 3. Regression Witnesses Added

| Test | Project | Gated | Result |
|------|---------|-------|--------|
| `Open_with_zero_cache_size_throws_before_native_load` | Tests | No | ✅ Passed |
| `Open_with_zero_page_size_throws_before_native_load` | Tests | No | ✅ Passed |
| `Open_with_cdc_options_takes_v5_path` | Tests | Yes (`LATTICEDBSHARP_NATIVE_TESTS`) | ⏭️ Skipped locally |
| `Open_with_cdc_options_exercises_v5_open_path` | IntegrationTests | Yes (`LATTICEDBSHARP_NATIVE_TESTS`) | ⏭️ Skipped locally |

---

## 4. Hosted Qualification Execution

### Workflow runs executed

| Run ID | Event | Head SHA | Status | Conclusion |
|--------|-------|----------|--------|------------|
| `50640786753` | push | `132fbb2` | completed | failure |
| `50640813465` | workflow_dispatch | `132fbb2` | completed | failure |
| `50641855418` | push | `0051b05` | completed | failure |
| `50641872557` | workflow_dispatch | `0051b05` | completed | failure |
| `50642501690` | push | `bc01ab6` | completed | failure |
| `50642508100` | workflow_dispatch | `bc01ab6` | completed | failure |
| `50643005496` | workflow_dispatch | `2d05813` | completed | failure |
| `50644023587` | push | `92e3b6b` | completed | failure |
| `50644041442` | workflow_dispatch | `92e3b6b` | completed | failure |
| `50644670992` | push | `bd0cea0` | cancelled | cancelled |
| `50644698006` | workflow_dispatch | `bd0cea0` | completed | failure |
| `50645143145` | workflow_dispatch | `93fd6f0` | completed | failure |
| `50645793206` | workflow_dispatch | `fecf795` | completed | failure |
| `50646612546` | push | `b974a25` | completed | failure |
| `50646629876` | workflow_dispatch | `b974a25` | pending/queued | — |

### Platform outcomes (final run `50646612546`)

| Platform | Architecture | Job ID | Status | Conclusion |
|----------|-------------|--------|--------|------------|
| Linux | x64 | `156278542243` | completed | failure |
| Windows | x64 | `156278542549` | completed | failure |
| macOS | ARM64 | `156278542502` | completed | failure |
| C ABI | x64 | `156279400319` | completed | skipped (depends on native-ubuntu-x64) |

### Native artifact provenance

All native library builds succeeded (step 6 "Build and inspect pinned native library" passed on all platforms). ABI probe, export verification, and asset generation all passed. Native library revision `684fd053...` verified on all platforms.

### Test execution results

```
Failed:   18, Passed:   48, Skipped:    0, Total:    66
```

All 18 failures are `cdc/enroll: Protocol` (-16) — CDC enrollment fails on every CDC behavioral test across all 3 platforms.

---

## 5. Blocking Finding: CDC Enrollment Returns PROTOCOL (-16)

### Finding ID: F-01 (Blocking)

**Description:** `LatticeDatabase.EnrollCdc()` calls `NativeMethods.CdcEnroll(handle, historyBytes)`, which invokes the native `lattice_cdc_enroll_v1` function. On all 3 platforms (linux-x64, win-x64, osx-arm64), this call returns `-3` (Disabled) when `ChangefeedRetention = 0` (V4-equivalent open) and `-16` (Protocol) when `ChangefeedRetention != 0` (V5 open).

**Evidence:** Hosted workflow run `50646612546`, all 3 native jobs. Test output shows 18/66 tests failing with `LatticeDbSharp.Interop.NativeCdcException : cdc/enroll: Protocol`.

**Configurations attempted:**
| ChangefeedRetention | ChangefeedRetentionValue | SyncMode | CdcCapabilities probe | Result |
|---------------------|-------------------------|----------|----------------------|--------|
| 0 (default) | 0 | — | No | Disabled (-3) |
| 1 (All) | 0 (default) | — | No | Protocol (-16) |
| 1 (All) | 1 | — | No | Protocol (-16) |
| 1 (All) | ulong.MaxValue | — | No | Protocol (-16) |
| 0 (Default) | 0 | 1 | No | Disabled (-3) |
| 1 (All) | 0 (default) | — | Before OpenV5 + before CdcEnroll | Protocol (-16) |
| 2 (Last) | 100 | — | Before OpenV5 + before CdcEnroll | Protocol (-16) |

**Root cause analysis:** The native library's `lattice_cdc_enroll_v1` returns `PROTOCOL (-16)` ("unknown or impossible; fail closed") when called on a V5-opened database with CDC retention enabled. The native header contract states: "Only a writable, quiescent, unenrolled database with no retained events may enroll." All preconditions appear satisfied (fresh `:memory:` database, ReadOnly=false, no active transactions, not previously enrolled, no retained events).

**Classification:** Category 5 — Native dependency behaviour. The independently qualified native dependency (`684fd053...`) exports all 9 CDC symbols and reports all 7 capability bits via `lattice_cdc_info_v1`, but `lattice_cdc_enroll_v1` returns `Protocol` for all enrollment attempts.

**Disposition:** Blocking. G03 qualification cannot be established until this native enrollment issue is resolved. Requires separate authorization for native dependency investigation.

---

## 6. Local Test Results

### LatticeDbSharp.Tests (no native library)

```
Passed: 18, Failed: 0, Skipped: 5, Total: 23
```

Skipped: 4 NC07 tests + 1 V5-path test (all require `LATTICEDBSHARP_NATIVE_TESTS`).

### LatticeDbSharp.IntegrationTests (no native library)

```
Passed: 0, Failed: 0, Skipped: 66, Total: 66
```

All skipped without `LATTICEDBSHARP_NATIVE_TESTS` (require native library and/or ABI manifest).

---

## 7. Qualification Boundaries Preserved

- **Native S01/G01** (`684fd053...`): Immutable, not modified
- **Managed S02/G02** (`9425c53...`): Preserved as baseline on `cdc/v2-managed-interop-s02-clean`
- **No contracts weakened**: All existing P/Invoke bindings, struct layouts, and error handling preserved
- **No acceptance criteria reduced**: All S03 CDC API methods and behavioral tests retained

---

## 8. Outstanding Findings and Limitations Register

| ID | Description | Severity | Disposition |
|----|-------------|----------|-------------|
| F-01 | CDC enrollment returns Protocol (-16) on all platforms | Blocking | Requires native dependency investigation |
| L-01 | NC07 tests skipped locally (8 total across both projects) | Minor | Execute in hosted workflow once F-01 resolved |
| L-02 | C ABI tests skipped (depends on native-ubuntu-x64) | Minor | Execute in hosted workflow once F-01 resolved |
| L-03 | Native failure/null-handle conditions not locally testable | Minor | Covered by hosted workflow |
| L-04 | Skip manifest not available locally | Minor | Verify against hosted evidence |

---

## 9. Terminal Disposition

**Disposition: B — G03 qualification incomplete**

All mandatory G03 acceptance criteria cannot be satisfied due to blocking finding F-01 (CDC enrollment returns Protocol on all platforms).

**Governing managed candidate:** `b974a25559a6e81e318a3591005192cca3003fee` on `cdc/v3-managed-implementation-s03`  
**Qualified native dependency:** `684fd053c11a349ed283dcec2f459540e1c9cfb7` (immutable, S01/G01)  
**Authoritative hosted workflow runs:** `50646612546` (push), `50646629876` (workflow_dispatch, pending)  
**Platform-by-platform outcomes:** All 3 native jobs fail with `cdc/enroll: Protocol`  
**Actual test execution counts:** 48 passed, 18 failed, 0 skipped (IntegrationTests, with native library)  
**Remote synchronization:** Branch pushed to `origin`, working tree clean  
**Ready for independent G03 assurance:** No — blocking finding F-01 must be resolved first

**Next steps:**
1. Investigate native `lattice_cdc_enroll_v1` Protocol error in the native dependency repository (`jenolaszlo-sketch/latticedb` at `684fd053...`)
2. If a native fix is required, report as upstream dependency finding (separate authorization needed)
3. If a managed integration fix is identified, implement under bounded corrective remediation (Phase E)
4. Re-execute all affected qualification cells after remediation
5. Re-submit for independent G03 assurance (`LATTICEDBSHARP-CDC-S03-G03-INDEPENDENT-ASSURANCE-01`)

**S04/G04:** Unauthorized.

---

**Evidence:** Commit `b974a25` on `cdc/v3-managed-implementation-s03`, synchronized with `origin`. Hosted workflow run logs available at `https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/50646612546`.
