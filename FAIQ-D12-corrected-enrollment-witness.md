# FAIQ-D12 — Corrected Enrollment Contract Witness

## Witness: Enroll_cdc_rejected_on_in_memory_database

### Test Execution

| Attribute | Value |
|---|---|
| Test name | `Enroll_cdc_rejected_on_in_memory_database` |
| Test class | `LatticeDbSharp.IntegrationTests.CdcBehavioralTests` |
| Native library | `lattice.dll` (SHA-256 `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A`) |
| Native source | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Environment variable | `LATTICEDBSHARP_NATIVE_LIBRARY` = absolute path to native DLL |
| Environment variable | `LATTICEDBSHARP_NATIVE_TESTS` = `1` |

### Assertions Verified

| Assertion | Expected | Observed | Result |
|---|---|---|---|
| Exception type | `LatticeCdcException` | `LatticeCdcException` | PASS |
| Error category | `LatticeCdcError.Unsupported` | `LatticeCdcError.Unsupported` | PASS |
| Native code | `-2` | `-2` | PASS |
| Operation | `"cdc/enroll"` | `"cdc/enroll"` | PASS |
| Not Protocol/-16 | Not `-16` | `-2` | PASS |
| Enrollment rejected | Exception thrown | Exception thrown | PASS |

### Sensitivity Demonstration

This witness demonstrates sensitivity to the corrected native contract:
- Against the **original native** (`684fd053`): Would FAIL (expects -2, gets -16)
- Against the **corrected native** (`461d4e5`): PASS (gets -2)
- Against a **mismatched native artifact**: Would FAIL (wrong result codes or load failure)

### Result: PASS

The corrected enrollment contract is independently verified through the managed API.
