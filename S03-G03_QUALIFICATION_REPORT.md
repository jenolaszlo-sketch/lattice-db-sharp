# S03/G03 Qualification Report

**Commission:** LATTICEDBSHARP-CDC-S03-G03-CONTINUATION-01  
**Repository:** jenolaszlo-sketch/lattice-db-sharp  
**Branch:** cdc/v3-managed-implementation-s03  
**Date:** Sun Dec 20 2026

---

## 1. Governing Candidate and Dependency Revisions

| Component | Revision | Source | Status |
|-----------|----------|--------|--------|
| S03/G03 managed candidate | `ca3fc87` | HEAD of `cdc/v3-managed-implementation-s03` | Committed + pushed |
| S02/G02 managed baseline | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | HEAD of `cdc/v2-managed-interop-s02-clean` | Preserved, unchanged |
| Native S01/G01 dependency | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | `native/upstream.json` (immutable) | Preserved, unchanged |
| Native header SHA-256 | `c26921a3...` | `native/include/lattice.h` | Verified |

Remote synchronization: branch `cdc/v3-managed-implementation-s03` pushed to `origin`, working tree clean.

---

## 2. Corrective Change Verification (LatticeDatabase.cs)

### Brace correction

The `Open(string, LatticeDatabaseOptions?)` method had a missing closing brace on the `else` (V4) block, which trapped the common post-open logic (`NativeError.ThrowIfFailed`, null-handle check, `return`) inside the V4 branch only. When `useV5` was true, the method fell through with no return, causing CS0161.

**Fix:** Restored proper brace structure so both V4 and V5 paths fall through to shared code:

```csharp
if (useV5)
{
    // V5 path: OpenV5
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

### Verification results

| Criterion | Result |
|-----------|--------|
| Both V4 and V5 paths execute common error validation | ✅ Verified by code inspection |
| Both V4 and V5 paths execute null-handle check | ✅ Verified by code inspection |
| Both V4 and V5 paths execute return logic | ✅ Verified by code inspection |
| Build: 0 warnings, 0 errors | ✅ `dotnet build --configuration Release` |
| 16+ passing tests reproduced | ✅ 18 passed (Tests project) |
| 4 NC07 skips reproduced | ✅ 4 NC07 skipped (Tests project) |
| NC07 skips match approved skip manifest | ⚠️ Manifest not available locally; skips are expected without `LATTICEDBSHARP_NATIVE_TESTS` |

---

## 3. Regression Witnesses Added

| Test | Project | Gated | Result |
|------|---------|-------|--------|
| `Open_with_zero_cache_size_throws_before_native_load` | Tests | No | ✅ Passed |
| `Open_with_zero_page_size_throws_before_native_load` | Tests | No | ✅ Passed |
| `Open_with_cdc_options_takes_v5_path` | Tests | Yes (`LATTICEDBSHARP_NATIVE_TESTS`) | ⏭️ Skipped locally |
| `Open_with_cdc_options_exercises_v5_open_path` | IntegrationTests | Yes (`LATTICEDBSHARP_NATIVE_TESTS`) | ⏭️ Skipped locally |

The two non-gated options validation tests exercise the pre-native validation logic in `ToNative()` / `ToNativeV5()` (CacheSizeMb, PageSize checks) which runs before `LatticeNative.Version` loads the native library.

The two gated V5-path tests will exercise the V5 `OpenV5` branch when the pinned native library is available in the hosted workflow.

---

## 4. Native Failure and Null-Handle Conditions

These conditions require the native library to return non-zero error codes or null handles. They **cannot be exercised locally** without the pinned native library staged. Coverage is provided by the hosted G03 qualification workflow (`cdc-qualification.yml`) which:

- Builds the pinned native library (`684fd053...`) on all 3 platforms
- Runs both test projects with `-p:DefineConstants=LATTICEDBSHARP_NATIVE_TESTS`
- Executes all CDC behavioral tests including NC07 controls
- Runs C ABI tests against the native library

---

## 5. Local Test Results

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

## 6. Qualification Boundaries Preserved

- **Native S01/G01** (`684fd053...`): Immutable, not modified
- **Managed S02/G02** (`9425c53...`): Preserved as baseline on `cdc/v2-managed-interop-s02-clean`
- **No contracts weakened**: All existing P/Invoke bindings, struct layouts, and error handling preserved
- **No acceptance criteria reduced**: All S03 CDC API methods and behavioral tests retained

---

## 7. Outstanding Findings and Limitations

| ID | Description | Disposition |
|----|-------------|-------------|
| L-01 | Native failure / null-handle conditions not testable locally | Requires hosted G03 execution with native library |
| L-02 | NC07 tests skipped locally (4 in Tests, 4 in IntegrationTests) | Execute in hosted workflow with `LATTICEDBSHARP_NATIVE_TESTS=true` |
| L-03 | V5 open path not exercised locally | Execute in hosted workflow; gated tests will run |
| L-04 | Skip manifest `g01_legacy_skip_adjudication.json` not available locally | Verify against hosted evidence |

---

## 8. Terminal Disposition

**S03/G03 implementation:** Complete. Candidate `ca3fc87` committed and pushed to `origin/cdc/v3-managed-implementation-s03`.

**Local regression evidence:** Passing (18 passed, 0 failed, 5 expected skips without native library).

**G03 qualification:** NOT established by local evidence alone. Local build and test results are preliminary evidence, not G03 qualification. Full G03 qualification requires hosted execution of `cdc-qualification.yml` against the pinned native library on all 3 platforms (linux-x64, win-x64, osx-arm64), including:

- Native library build and ABI verification
- CDC behavioral tests (20 tests) with `LATTICEDBSHARP_NATIVE_TESTS=true`
- NC07 negative controls (8 tests)
- C ABI tests
- Managed unit tests

**Independent G03 assurance:** Remains a separate commission. S04/G04 is unauthorized.

---

**Evidence:** Commit `ca3fc87` on `cdc/v3-managed-implementation-s03`, synchronized with `origin`.
