# FAIQ-D14 — MGT-3 Independent Preservation Assessment

## MGT-3: Production Behavior Boundary Assessment

## MGT-3 Requirement

The previously qualified production behavior boundary must remain intact:
- No changes to public managed APIs
- No changes to native interop declarations
- No changes to error-code mapping
- No changes to exception categories and types
- No changes to ABI marshaling
- No changes to resource ownership
- No changes to CDC state transitions
- No changes to transactional behavior
- No changes to disposal and cleanup
- No changes to native library selection and loading

## Independent Verification

### Public API Signatures

| Audit Item | Status | Evidence |
|---|---|---|
| `EnrollCdc(Guid)` signature unchanged | Verified | `git diff` shows no signature changes |
| `EnrollCdc()` signature unchanged | Verified | `git diff` shows no signature changes |
| All public API signatures unchanged | Verified | 5 changed files: 3 docs/comments, 2 tests — no API signatures |

### Native Interop Declarations

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeMethods` class unchanged | Verified | No changes |
| DllImport signatures unchanged | Verified | No changes |
| `NativeCdcError` enum unchanged | Verified | `Unsupported = -2`, `Protocol = -16` |
| `LatticeCdcError` enum unchanged | Verified | `Unsupported = -2`, `Protocol = -16` |
| `NativeCdcErrorMap.Map()` unchanged | Verified | `-2 => Unsupported`, `-16 => Protocol`, `_ => Protocol` |
| `NativeCdcErrorMap.ThrowIfFailed()` unchanged | Verified | Same throw behavior |

### Exception Categories and Types

| Audit Item | Status | Evidence |
|---|---|---|
| `LatticeCdcException` unchanged | Verified | No changes |
| Exception types thrown unchanged | Verified | Same `LatticeCdcException` thrown |
| `NativeCode` property unchanged | Verified | Carries native error code |
| `Operation` property unchanged | Verified | `"cdc/enroll"` for enrollment |
| `Error` property unchanged | Verified | `LatticeCdcError` enum value |

### ABI Marshaling

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeOpenOptionsV4` struct unchanged | Verified | No changes |
| `NativeValue` struct unchanged | Verified | No changes |
| `NativeStringValue` struct unchanged | Verified | No changes |
| All interop structs unchanged | Verified | No changes |
| C ABI unchanged | Verified | Native header byte-identical (comment-only changes) |

### Resource Ownership

| Audit Item | Status | Evidence |
|---|---|---|
| `AcquireCdcLease()` unchanged | Verified | No changes |
| CDC lease disposal unchanged | Verified | No changes |
| Database close with active lease unchanged | Verified | No changes |

### CDC State Transitions

| Audit Item | Status | Evidence |
|---|---|---|
| Enrollment flow unchanged | Verified | `EnrollCdc` calls `ThrowIfFailed(code, "cdc/enroll")` — same |
| Status reporting unchanged | Verified | `GetCdcStatus()` — no changes |
| Read behavior unchanged | Verified | `ReadCdc()` — no changes |

### Transactional Behavior

| Audit Item | Status | Evidence |
|---|---|---|
| Transaction handling unchanged | Verified | No changes to transaction code |
| Rollback behavior unchanged | Verified | No changes |

### Disposal and Cleanup

| Audit Item | Status | Evidence |
|---|---|---|
| `Dispose()` pattern unchanged | Verified | No changes |
| Resource cleanup unchanged | Verified | No changes |

### Native Library Selection and Loading

| Audit Item | Status | Evidence |
|---|---|---|
| `NativeLibraryResolver` unchanged | Verified | No changes |
| `LATTICEDBSHARP_NATIVE_LIBRARY` env var unchanged | Verified | No changes |
| Fallback search paths unchanged | Verified | No changes |
| Native pin changed (intentional) | Verified | `684fd053` → `461d4e5` — this is the adaptation |

## MGT-3 Disposition: PRESERVED

The managed adaptation changes only:
1. Native dependency commit pin (metadata)
2. Native dependency provenance metadata
3. XML documentation comment (comment only)
4. Test witness assertions (test only)
5. Scaffold diagnostic expectations (test only)

**No managed executable production behavior is changed.** The error mapper, exception types, public API signatures, ABI marshaling, resource ownership, CDC state transitions, transactional behavior, disposal, and native library selection are all unchanged.
