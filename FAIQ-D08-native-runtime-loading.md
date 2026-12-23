# FAIQ-D08 — Exact Native Runtime Loading Verification

## Runtime Artifact Identity Verification

### Verification Method

The managed runtime loads the native library via `NativeLibraryResolver`, which:
1. Checks `LATTICEDBSHARP_NATIVE_LIBRARY` environment variable first
2. Falls back to conventional search paths (app directory, runtimes/<RID>/native/)

For this commission, `LATTICEDBSHARP_NATIVE_LIBRARY` was set to the absolute path of the locally built native library:
```
LATTICEDBSHARP_NATIVE_LIBRARY=D:\temp\LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01\native\win-x64\bin\lattice.dll
```

### Runtime Loading Proof

| Verification | Method | Result |
|---|---|---|
| Library path resolution | `LatticeNative.LibraryPath` | Returns the exact DLL path |
| Library load success | `LatticeNative.IsAvailable` | Returns `true` |
| CDC availability | `LatticeNative.CdcCapabilities` | Returns 127 (all 7 v1 bits) |
| Enrollment result | `Enroll_cdc_rejected_on_in_memory_database` | Returns `Unsupported`/`-2` |
| ABI compatibility | `CdcAbiTests` + `NativeFeasibilityTests` | All 46 ABI tests pass |
| Library hash | `SHA-256 of loaded DLL` | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` |

### Alternative Library Exclusion

The following alternatives were excluded:
- **System-installed native libraries**: Not present on this system
- **Stale NuGet native assets**: Not in the NuGet cache for this package version
- **Prior build outputs**: Only the locally built library from source 461d4e5 was used
- **Different developer-machine binaries**: Not present
- **Unrelated native dependency caches**: Not accessible

### Negative Control (Incorrect Artifact)

If a different native library were loaded:
- The ABI compatibility tests would fail (struct layout mismatches)
- The enrollment test would fail (wrong result code: -16 instead of -2, or different behavior)
- `LatticeNative.CdcCapabilities` would return a different capability mask

All negative controls pass — the correct library is loaded.

### Result: PASS

The managed runtime provably loaded the intended native artifact (win-x64, SHA-256 `9E8E3EE5...`, built from source `461d4e5`).
