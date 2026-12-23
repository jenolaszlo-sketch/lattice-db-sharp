# NCA-D06 — Approved Change Inventory and Adaptation Implementation Report

## Approved Change Surface

Before editing, the expected change surface was established:

| # | File | Change Type | Purpose | Affects Executable Production Behavior? |
|---|---|---|---|---|
| 1 | `Directory.Build.props` | Native dependency adaptation | Pin corrected native candidate `461d4e5` | No — metadata only |
| 2 | `native/upstream.json` | Native dependency adaptation | Update native reference and commit provenance | No — metadata only |
| 3 | `src/LatticeDbSharp/LatticeDatabase.cs` | Documentation adaptation | Correct XML doc to UNSUPPORTED (-2) | No — comment only |
| 4 | `tests/LatticeDbSharp.IntegrationTests/CdcBehavioralTests.cs` | Test adaptation | Update witness to expect Unsupported/-2 | No — test only |
| 5 | `tests/LatticeDbSharp.Tests/ScaffoldTests.cs` | Test adaptation | Update expected native commit in diagnostics | No — test only |

## Change Detail

### Change 1: Directory.Build.props

```diff
-    <LatticeDbNativeCommit>684fd053c11a349ed283dcec2f459540e1c9cfb7</LatticeDbNativeCommit>
+    <LatticeDbNativeCommit>461d4e5b1b2f4ffe40026e836589932d6994a627</LatticeDbNativeCommit>
```

Purpose: Pin the managed assembly to the corrected native candidate revision.
Executable impact: None — this is assembly metadata consumed by `LatticeNative.PinnedCommit`.

### Change 2: native/upstream.json

```diff
-  "reference": "cdc/v1-native-bridge-g01-hosted-optimization-01",
-  "commit": "684fd053c11a349ed283dcec2f459540e1c9cfb7",
+  "reference": "commission/latticedb-cdc-native-contract-reconciliation-01",
+  "commit": "461d4e5b1b2f4ffe40026e836589932d6994a627",
```

Purpose: Update native dependency provenance to point to the corrected candidate branch.
Executable impact: None — this is packaged metadata.

### Change 3: src/LatticeDbSharp/LatticeDatabase.cs

```diff
-    /// ...surfaces as <see cref="LatticeCdcError.Protocol"/> (native code -16), which is
-    /// subject to upstream reconciliation.
+    /// ...reports this as <see cref="LatticeCdcError.Unsupported"/> (native code -2).
```

Purpose: Document the corrected native contract in the public XML documentation.
Executable impact: None — XML documentation comment only, does not affect IL or runtime behavior.

### Change 4: tests/LatticeDbSharp.IntegrationTests/CdcBehavioralTests.cs

```diff
-    /// ...PROTOCOL (-16) error preserved...
+    /// ...UNSUPPORTED (-2) error, reflecting the corrected native contract...
-    Assert.Equal(LatticeCdcError.Protocol, ex.Error);
-    Assert.Equal(-16, ex.NativeCode);
+    Assert.Equal(LatticeCdcError.Unsupported, ex.Error);
+    Assert.Equal(-2, ex.NativeCode);
```

Purpose: Adapt the managed witness to assert the corrected native contract.
Executable impact: Test-only change, verifies the corrected behavior.

### Change 5: tests/LatticeDbSharp.Tests/ScaffoldTests.cs

```diff
-        Assert.Equal("684fd053c11a349ed283dcec2f459540e1c9cfb7", metadata["LatticeDB.NativeCommit"]);
-        Assert.Equal("684fd053c11a349ed283dcec2f459540e1c9cfb7", LatticeNative.PinnedCommit);
+        Assert.Equal("461d4e5b1b2f4ffe40026e836589932d6994a627", metadata["LatticeDB.NativeCommit"]);
+        Assert.Equal("461d4e5b1b2f4ffe40026e836589932d6994a627", LatticeNative.PinnedCommit);
```

Purpose: Update scaffold diagnostics to reflect the new native pin.
Executable impact: Test-only change, verifies the native pin.

## Rationale and Anticipated Effect

Each change is necessary and sufficient for MGT-1:
- The native pin update ensures the managed assembly references the corrected candidate
- The documentation update reflects the corrected contract
- The test witness update validates the corrected behavior at the managed boundary
- The scaffold diagnostic update keeps diagnostics consistent with the pin

No changes affect managed executable production behavior — MGT-3 is preserved.

## Implementation Verification

| Verification | Result |
|---|---|
| `Directory.Build.props` contains `461d4e5` | Verified |
| `native/upstream.json` contains `461d4e5` | Verified |
| `LatticeDatabase.cs` XML doc references `Unsupported` | Verified |
| `CdcBehavioralTests.cs` asserts `Unsupported`/`-2` | Verified |
| `ScaffoldTests.cs` expects `461d4e5` | Verified |
| Managed library build | Passed |
| Integration test assembly build | Passed |
| Unit test suite | 18 passed, 5 skipped |
| Integration test suite | 69 passed, 0 skipped |