# NCA-D10 — Findings, Limitations and Residual Qualification Obligations

## Findings

### Findings Register

| ID | Type | Severity | Description | Disposition |
|---|---|---|---|---|
| NCA-F-01 | Documentation inconsistency | Minor | `LatticeDatabase.cs` XML doc previously referenced `Protocol`/`-16`; updated to `Unsupported`/`-2` | Resolved by adaptation |
| NCA-F-02 | Test expectation outdated | Minor | `CdcBehavioralTests.cs` asserted `Protocol`/`-16`; updated to `Unsupported`/`-2` | Resolved by adaptation |
| NCA-F-03 | Native pin outdated | Minor | `Directory.Build.props` pinned `684fd053`; updated to `461d4e5` | Resolved by adaptation |

No Critical or Major findings were identified.

### Limitations

| ID | Description | Impact | Owner |
|---|---|---|---|
| NCA-L-01 | Cross-host binary non-reproducibility (OBS-IA-1 from native assurance) | Native library hash differs across hosts; build-ID binds identical inputs | None — documented, not a defect |
| NCA-L-02 | Only win-x64 platform tested locally | Linux and macOS native artifacts not built locally; covered by native assurance hosted evidence | None — covered by native assurance |
| NCA-L-03 | Native-dependent unit tests skipped | 5 unit tests require `LATTICEDBSHARP_NATIVE_TESTS` + native library staging | None — covered by integration tests |

## Residual Qualification Obligations

### MGT-2 — Exact Native-Managed Pairing Qualification

Status: **PENDING**

The exact pairing of native `461d4e5` and managed `bc60ea7` must be compatibility-qualified
on all mandatory platforms (Windows, Linux, macOS) by the subsequent commission:
`LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01`

This commission has established:
- The managed adaptation is correct (MGT-1 satisfied)
- The managed production boundary is preserved (MGT-3 honored)
- All tests pass against the win-x64 native artifact
- The native artifact is built from source `461d4e5`

Remaining for MGT-2:
- Linux x64 native-managed pairing qualification
- macOS arm64 native-managed pairing qualification
- Full regression on all platforms against the exact pairing
- G18 experimental execution

### G18 — Experimental Unchanged-Managed-Suite Execution

Status: **PENDING (deferred from native assurance commission)**

The experimental run of the unchanged managed suite against the isolated experimental
native candidate was deferred by the native assurance commission. This remains an
adoption blocker carried by the subsequent commission.

### Formal S03/G03 Acceptance

Status: **NOT AUTHORIZED**

Formal owner acceptance and canonical integration authorization remain subsequent owner
decisions.