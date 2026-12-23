# FAIQ-D13 — MGT-1 Independent Assessment

## MGT-1: Managed Adaptation Assessment

## MGT-1 Requirement

The managed adaptation must correctly adapt to the corrected native CDC contract:
- Native dependency pin updated to corrected candidate `461d4e5`
- Managed witness expectations updated to expect `Unsupported`/`-2`
- Documentation updated to reflect corrected contract
- No managed production behavior changes

## Independent Verification

| Verification Item | Method | Result |
|---|---|---|
| Native dependency pin | `Directory.Build.props` contains `461d4e5` | Verified |
| Native dependency provenance | `native/upstream.json` contains `461d4e5` | Verified |
| Managed diagnostics | `LatticeNative.PinnedCommit` returns `461d4e5` | Verified |
| Witness expectations | `CdcBehavioralTests.cs` asserts `Unsupported`/`-2` | Verified |
| Documentation | `LatticeDatabase.cs` XML doc references `Unsupported`/`-2` | Verified |
| Error mapper | `NativeCdcErrorMap.Map(-2) => Unsupported` | Verified |
| Error mapper fail-closed | `NativeCdcErrorMap.Map(_) => Protocol` | Verified |
| Public API signatures | Unchanged | Verified |
| Exception types | Unchanged | Verified |
| All tests pass | 18 unit + 69 integration + 46 ABI = 133 passed | Verified |

## MGT-1 Disposition: ESTABLISHED

The managed adaptation has been independently verified:
1. The native dependency is correctly pinned to `461d4e5`
2. The managed witness correctly asserts `Unsupported`/`-2`
3. The documentation correctly reflects the corrected contract
4. The error mapper correctly handles `-2` → `Unsupported`
5. No managed production behavior changes
6. All tests pass against the corrected native library
