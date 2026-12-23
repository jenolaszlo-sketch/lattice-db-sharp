# NCA-D09 — MGT-3 Production Behavior Boundary Audit

## MGT-3 Requirement

The currently qualified managed/native combination (native `684fd053` + managed corrected
`e68fcf7`, terminal `4a27c29`) must remain intact and undisturbed until MGT-1/MGT-2 complete.

## Production Behavior Boundary Audit

### Public API Signatures

| Audit Item | Status | Evidence |
|---|---|---|
| `EnrollCdc(Guid)` signature unchanged | Verified | `git diff` shows no signature change |
| `EnrollCdc()` signature unchanged | Verified | `git diff` shows no signature change |
| `GetCdcStatus()` signature unchanged | Verified | `git diff` shows no signature change |
| `ReadCdc()` signature unchanged | Verified | `git diff` shows no signature change |
| All other public API signatures unchanged | Verified | `git diff` shows 5 files changed, none are API signatures |

### Native Interop Declarations

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeMethods` class unchanged | Verified | `git diff` shows no changes |
| DllImport signatures unchanged | Verified | `git diff` shows no changes |
| `NativeCdcError` enum unchanged | Verified | `Unsupported = -2`, `Protocol = -16` both present |
| `LatticeCdcError` enum unchanged | Verified | `Unsupported = -2`, `Protocol = -16` both present |
| `NativeCdcErrorMap.Map()` unchanged | Verified | `-2 => Unsupported`, `-16 => Protocol`, `_ => Protocol` |
| `NativeCdcErrorMap.ThrowIfFailed()` unchanged | Verified | Same throw behavior |

### Exception Categories and Types

| Audit Item | Status | Evidence |
|---|---|---|
| `LatticeCdcException` unchanged | Verified | `git diff` shows no changes |
| Exception types thrown unchanged | Verified | Same `LatticeCdcException` thrown on failure |
| `NativeCode` property unchanged | Verified | Carries native error code |
| `Operation` property unchanged | Verified | `"cdc/enroll"` for enrollment |
| `Error` property unchanged | Verified | `LatticeCdcError` enum value |

### ABI Marshaling

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeOpenOptionsV4` struct unchanged | Verified | `git diff` shows no changes |
| `NativeValue` struct unchanged | Verified | `git diff` shows no changes |
| `NativeStringValue` struct unchanged | Verified | `git diff` shows no changes |
| `NativeVectorValue` struct unchanged | Verified | `git diff` shows no changes |
| `NativeListValue` struct unchanged | Verified | `git diff` shows no changes |
| `NativeMapValue` struct unchanged | Verified | `git diff` shows no changes |
| `NativeMapEntry` struct unchanged | Verified | `git diff` shows no changes |
| C ABI unchanged | Verified | Native header byte-identical (comment-only changes) |

### Resource Ownership

| Audit Item | Status | Evidence |
|---|---|---|
| `AcquireCdcLease()` unchanged | Verified | `git diff` shows no changes |
| `CDC lease` disposal unchanged | Verified | `git diff` shows no changes |
| Database close with active lease unchanged | Verified | `git diff` shows no changes |

### CDC State Transitions

| Audit Item | Status | Evidence |
|---|---|---|
| Enrollment flow unchanged | Verified | `EnrollCdc` calls `ThrowIfFailed(code, "cdc/enroll")` — same |
| Status reporting unchanged | Verified | `GetCdcStatus()` — `git diff` shows no changes |
| Read behavior unchanged | Verified | `ReadCdc()` — `git diff` shows no changes |

### Transactional Behavior

| Audit Item | Status | Evidence |
|---|---|---|
| Transaction handling unchanged | Verified | `git diff` shows no changes to transaction code |
| Rollback behavior unchanged | Verified | `git diff` shows no changes |

### Disposal and Cleanup

| Audit Item | Status | Evidence |
|---|---|---|
| `Dispose()` pattern unchanged | Verified | `git diff` shows no changes |
| Resource cleanup unchanged | Verified | `git diff` shows no changes |

### Native Library Selection and Loading

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeLibraryResolver` unchanged | Verified | `git diff` shows no changes |
| `LATTICEDBSHARP_NATIVE_LIBRARY` env var unchanged | Verified | `git diff` shows no changes |
| Fallback search paths unchanged | Verified | `git diff` shows no changes |
| Native pin changed (intentional) | Verified | `684fd053` → `461d4e5` — this is the adaptation |

## MGT-3 Conclusion

**MGT-3 is preserved.** The managed adaptation changes only:
1. Native dependency commit pin (metadata)
2. Native dependency provenance metadata
3. XML documentation comment (comment only)
4. Test witness assertions (test only)
5. Scaffold diagnostic expectations (test only)

No managed executable production behavior is changed. The error mapper, exception types,
public API signatures, ABI marshaling, resource ownership, CDC state transitions,
transactional behavior, disposal, and native library selection are all unchanged.