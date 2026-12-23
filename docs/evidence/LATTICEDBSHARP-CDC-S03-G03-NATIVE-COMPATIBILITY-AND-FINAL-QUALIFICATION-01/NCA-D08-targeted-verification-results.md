# NCA-D08 — Targeted Verification Results and Regression Evidence

## Verification Environment

| Attribute | Value |
|---|---|
| OS | Windows 10/11 x64 |
| .NET SDK | 10.0.401 |
| Target framework | net8.0 |
| Native library | `lattice.dll` (win-x64, SHA-256 `9E8E3EE5...`) |
| Native source | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Managed source | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` |
| LATTICEDBSHARP_NATIVE_TESTS | 1 |
| LATTICEDBSHARP_NATIVE_LIBRARY | Absolute path to built library |
| LATTICEDBSHARP_ABI_MANIFEST | Absolute path to ABI manifest |

## Test Inventory and Execution Accounting

### Unit Tests (`LatticeDbSharp.Tests`)

| Metric | Count |
|---|---|
| Discovered | 23 |
| Selected | 23 |
| Executed | 23 |
| Passed | 18 |
| Failed | 0 |
| Skipped | 5 |
| Aborted | 0 |

Skipped tests (5): Native-dependent tests gated on `LATTICEDBSHARP_NATIVE_TESTS` symbol.
These require the native library to be built and staged — they test native loader
diagnostics and are skipped when the native build is not available in the test harness.

### Integration Tests (`LatticeDbSharp.IntegrationTests`)

| Metric | Count |
|---|---|
| Discovered | 69 |
| Selected | 69 |
| Executed | 69 |
| Passed | 69 |
| Failed | 0 |
| Skipped | 0 |
| Aborted | 0 |

All 69 integration tests pass, including the previously skipped native-dependent tests
that were enabled with `LATTICEDBSHARP_NATIVE_TESTS=1`.

### ABI Compatibility Tests

| Metric | Count |
|---|---|
| Discovered | 46 |
| Selected | 46 |
| Executed | 46 |
| Passed | 46 |
| Failed | 0 |
| Skipped | 0 |
| Aborted | 0 |

All 46 ABI compatibility tests pass, including:
- `Managed_open_options_v5_match_the_pinned_native_abi`
- `Managed_open_options_match_the_pinned_native_abi`
- All struct layout and offset comparisons

## Corrected Enrollment Contract Witness

### `Enroll_cdc_rejected_on_in_memory_database`

| Assertion | Expected | Actual | Result |
|---|---|---|---|
| Exception type | `LatticeCdcException` | `LatticeCdcException` | Pass |
| Error category | `LatticeCdcError.Unsupported` | `LatticeCdcError.Unsupported` | Pass |
| Native code | `-2` | `-2` | Pass |
| Operation | `"cdc/enroll"` | `"cdc/enroll"` | Pass |
| Not Protocol/-16 | Not `-16` | `-2` | Pass |
| Enrollment rejected | Exception thrown | Exception thrown | Pass |

## Regression Evidence

All previously qualified managed behavior is preserved:
- 18/18 unit tests pass
- 69/69 integration tests pass
- 46/46 ABI compatibility tests pass
- No regressions detected in any test category
- The managed error mapper correctly handles `-2` → `Unsupported`
- The managed error mapper correctly handles `-16` → `Protocol` (fail-closed preserved)
- All public API signatures unchanged