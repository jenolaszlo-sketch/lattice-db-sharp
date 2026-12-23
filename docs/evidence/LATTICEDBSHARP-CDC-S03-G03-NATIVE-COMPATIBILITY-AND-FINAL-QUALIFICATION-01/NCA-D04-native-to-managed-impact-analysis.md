# NCA-D04 — Native-to-Managed Impact Analysis and AD-2 Reconciliation

## Impact Analysis Scope

This analysis examines every location where the revised native enrollment behavior
(`UNSUPPORTED` / `-2` instead of `PROTOCOL` / `-16` for unsupported durable-storage
configurations) could affect the managed consumer.

## Search Results: Symbolic and Numeric References

### Native Error Code References in Managed Codebase

| Location | Reference | Context | Affected by Change? |
|---|---|---|---|
| `NativeCdc.cs:159` | `Unsupported = -2` | Managed error enum | No — already exists |
| `NativeCdc.cs:173` | `Protocol = -16` | Managed error enum | No — already exists |
| `NativeCdc.cs:187` | `-2 => NativeCdcError.Unsupported` | Mapper | No — already handles -2 |
| `NativeCdc.cs:201` | `-16 => NativeCdcError.Protocol` | Mapper | No — unchanged |
| `NativeCdc.cs:202` | `_ => NativeCdcError.Protocol` | Mapper fail-closed | No — unchanged |
| `LatticeCdcTypes.cs:207` | `Unsupported = -2` | Public error enum | No — already exists |
| `LatticeCdcTypes.cs:235` | `Protocol = -16` | Public error enum | No — already exists |
| `PublicAPI.Unshipped.txt:176` | `LatticeCdcError.Protocol = -16` | Public API surface | No — unchanged |
| `PublicAPI.Unshipped.txt:180` | `LatticeCdcError.Unsupported = -2` | Public API surface | No — unchanged |

### Enrollment-Related References

| Location | Reference | Context | Affected by Change? |
|---|---|---|---|
| `CdcBehavioralTests.cs:459-469` | `Enroll_cdc_rejected_on_in_memory_database` | Managed witness | **YES** — expects Protocol/-16, must become Unsupported/-2 |
| `LatticeDatabase.cs:876-884` | `EnrollCdc` XML remarks | Documentation | **YES** — references Protocol/-16 |
| `CdcBehavioralTests.cs:12-14` | CDC enrollment doc comment | Documentation | No — describes file-backed requirement only |

### Native Dependency Resolution

| Location | Reference | Context | Affected by Change? |
|---|---|---|---|
| `Directory.Build.props:17-18` | `LatticeDbNativeCommit=684fd053` | Native pin | **YES** — must become 461d4e5 |
| `native/upstream.json:4-5` | `commit=684fd053` | Native provenance | **YES** — must become 461d4e5 |

## Impact Analysis Results

### Does the corrected native require:

| Question | Answer | Evidence |
|---|---|---|
| New managed exception hierarchy? | **No** | `LatticeCdcException` already exists |
| Changes to managed public API signatures? | **No** | All signatures unchanged |
| Changes to managed transaction semantics? | **No** | Transaction handling unchanged |
| Changes to native interop ABI? | **No** | C ABI unchanged (verified) |
| Changes to CDC acknowledgment/cursor behavior? | **No** | Unrelated to enrollment error code |
| Changes to dependency lifecycle outside pin? | **No** | Only the commit pin changes |
| Unrelated production refactoring? | **No** | Only docs + test + pin changes |

### Managed Error Mapper Verification

The managed error mapper already correctly handles the corrected native code:

```csharp
// NativeCdc.cs:187
-2 => NativeCdcError.Unsupported,
// NativeCdc.cs:201  
-16 => NativeCdcError.Protocol,
// NativeCdc.cs:202
_ => NativeCdcError.Protocol,  // fail-closed
```

The mapper:
- Recognizes `-2` → `Unsupported` ✅
- Recognizes `-16` → `Protocol` ✅  
- Fails closed to `Protocol` for unknown codes ✅

No mapper change is required.

## AD-2 Reconciliation

The predecessor established **AD-2 — Managed Adaptation Required**. This commission
independently confirms:

| AD-2 Criterion | Status | Evidence |
|---|---|---|
| One managed witness expects Protocol/-16 | **Confirmed** | `CdcBehavioralTests.cs:466-467` |
| One doc surface references Protocol/-16 | **Confirmed** | `LatticeDatabase.cs:876-884` |
| One native pin references baseline | **Confirmed** | `Directory.Build.props:18` |
| No production behavior change required | **Confirmed** | Mapper already handles -2 |
| Adaptation is test/doc/pin only | **Confirmed** | 5 files, docs+tests+pin |

**AD-2 is independently confirmed.** The managed adaptation consists of:
1. Test witness assertion update (Protocol/-16 → Unsupported/-2)
2. Documentation comment update (Protocol/-16 → Unsupported/-2)
3. Native dependency pin update (684fd053 → 461d4e5)

## MGT-3 Boundary Verification

MGT-3 requires that the currently qualified managed/native combination
(native `684fd053` + managed corrected `e68fcf7`, terminal `4a27c29`) remains
intact and undisturbed until MGT-1/MGT-2 complete.

| MGT-3 Element | Status | Evidence |
|---|---|---|
| Baseline `684fd053` untouched | **Honored** | `git ls-remote` shows unchanged |
| Managed terminal `4a27c29` untouched | **Honored** | `git ls-remote` shows unchanged |
| No canonical branch modifications | **Honored** | Work on isolation branch only |
| No upstream modifications | **Honored** | No upstream ref activity |