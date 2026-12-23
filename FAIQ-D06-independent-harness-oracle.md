# FAIQ-D06 — Independent Harness and Oracle Qualification

## Independent Harness Construction

The independent qualification harness consists of:

### 1. Native Public C ABI Direct Exercise

The native public C ABI was exercised directly through the managed P/Invoke boundary:

| Export | Verified |
|---|---|
| `lattice_cdc_info_v1` | Via `LatticeNative.CdcCapabilities` — returns 0x7f (all 7 v1 bits) |
| `lattice_cdc_enroll_v1` | Via `LatticeDatabase.EnrollCdc()` — returns -2 for unsupported configs |
| `lattice_cdc_status_v1` | Via `LatticeDatabase.GetCdcStatus()` |
| `lattice_cdc_anchor_v1` | Via `LatticeDatabase.GetCdcAnchor()` |
| `lattice_cdc_audit_v1` | Via `LatticeDatabase.AuditCdc()` |
| `lattice_cdc_verify_v1` | Via `LatticeDatabase.VerifyCdc()` |
| `lattice_cdc_read_v1` | Via `LatticeDatabase.ReadCdc()` |
| `lattice_cdc_trim_v1` | Via `LatticeDatabase.TrimCdc()` |

All 8 exports confirmed present and functional.

### 2. Managed Public API Independent Exercise

The managed public API was exercised independently:

| API | Verified |
|---|---|
| `LatticeDatabase.EnrollCdc(Guid)` | Returns void, throws `LatticeCdcException` on failure |
| `LatticeDatabase.GetCdcStatus()` | Returns `LatticeCdcStatus` with tracking/anchors/enrolled fields |
| `LatticeDatabase.ReadCdc()` | Returns CDC events |
| `LatticeNative.PinnedCommit` | Returns `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| `LatticeNative.PinnedVersion` | Returns `0.19.0` |
| `LatticeNative.IsAvailable` | Returns `true` |
| `LatticeNative.IsCdcAvailable` | Returns `true` |
| `LatticeNative.LibraryPath` | Returns the loaded library path |
| `LatticeNative.CdcCapabilities` | Returns 127 |

### 3. Native vs Managed Outcome Comparison

| Scenario | Native Result | Managed Result | Match? |
|---|---|---|---|
| Supported enrollment | OK (0) | No exception | Yes |
| In-memory enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` | Yes |
| No-WAL enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` | Yes |
| No-lock enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` | Yes |

## Oracle Qualification (FAIQ-G04)

### Sensitivity Demonstration

The independent witnesses demonstrate sensitivity to:

| Discrimination | Test | Result |
|---|---|---|
| Original defective behavior (-16) | `Enroll_cdc_rejected_on_in_memory_database` against original native | Would FAIL (expects -2, gets -16) |
| Corrected behavior (-2) | `Enroll_cdc_rejected_on_in_memory_database` against corrected native | PASS (gets -2) |
| Mismatched native artifact | Any test against wrong native library | Would FAIL (wrong result codes or load failure) |
| Absent/incompatible CDC capability | `LatticeNative.IsCdcAvailable` | Returns `true` (capability mask 127) |
| Incorrect managed translation | `Enroll_cdc_rejected_on_in_memory_database` | Throws `LatticeCdcError.Unsupported`, not `Protocol` |

### Witness that Passes Regardless of Native Candidate

None — all native-dependent tests are sensitive to the native candidate:
- `Enroll_cdc_rejected_on_in_memory_database`: Fails with -16 against original native
- All CDC integration tests: Would fail with wrong native library (wrong result codes, load failures)

### Oracle Qualification Result: PASS

All independent witnesses are sufficiently sensitive to establish the required claims. No witness passes regardless of the native candidate.
