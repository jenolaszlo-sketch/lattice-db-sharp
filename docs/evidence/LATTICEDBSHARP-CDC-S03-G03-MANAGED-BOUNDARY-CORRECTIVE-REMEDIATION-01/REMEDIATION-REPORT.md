# Corrective Remediation Report — LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-CORRECTIVE-REMEDIATION-01

**Terminal candidate:** `e68fcf7ba21226bb241489d447d01447b3c16aa5`
**Branch:** `commission/latticedbsharp-cdc-s03-g03-managed-boundary-corrective-remediation-01`
**Date:** 2026-12-21
**Hosted qualification run:** `50860938197` (all 4 jobs success)

---

## D01 — Commission admission and governing revision manifest

| Baseline | Full SHA | Status |
|---|---|---|
| Native S01/G01 | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | Immutable; untouched |
| Managed S02/G02 | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | Immutable; untouched |
| Terminal S03/G03 candidate | `a6c05af7b7220398dea3398492adad975658f904` | Preserved on `cdc/v3-managed-implementation-s03` |
| Root-cause investigation | `47ab79bc5303eaf5c3efaa67ac83f6792789701f` | Investigation branch; not imported |
| Corrective terminal | `e68fcf7ba21226bb241489d447d01447b3c16aa5` | This commission |

## D02 — Baseline integrity and ancestry verification

Ancestry: `e68fcf7 → 0faddc9 → a6c05af → b974a25 → ... → 9425c53`.
All baselines verified untouched via `git rev-parse` on remote refs. Working tree clean at terminal commit. No worktrees created. No force pushes to canonical branches.

## D03 — Investigation evidence admission and root-cause confirmation

The investigation (run `50706661225`, branch `commission/...-root-cause-investigation-01`) established:
- Native `enrollChangefeedCdc` (database.zig:6186) refuses in-memory databases (`vfs == .memory or wal == null or !holds_lock`) → `DatabaseError.InvalidArgument`
- `mapDatabaseErrorCdc` folds `InvalidArgument` into `PROTOCOL (-16)` (unmapped fallthrough)
- File-backed CDC enrollment succeeds on all 3 platforms (C ABI witness W1, managed witness M1)
- The 18 historical failures: 17 in-memory enrollment + 1 missing-Create open

This commission confirms and acts on that evidence without reopening the conclusion.

## D04 — Historical 18-failure inventory and remediation traceability

| # | Test | Cause | Correction |
|---|---|---|---|
| 1-17 | All CdcBehavioralTests enrollment tests | In-memory fixture | Converted to file-backed (OpenFileBackedCdc helper) |
| 18 | Cdc_survives_database_close_and_reopen | Create=false on fresh path | Create=true on initial creation; Create=false on reopen |

All 18 traced to specific code changes in `CdcBehavioralTests.cs`.

## D05 — Managed CDC fixture design and isolation analysis

- `OpenFileBackedCdc(retention, retentionValue)` helper creates unique temp paths (`lattice-cdc-{Guid:N}.ltdb`)
- `IDisposable` implementation cleans up `path`, `path-wal`, `path-journal` after each test
- xUnit creates a fresh class instance per test → no cross-test path interference
- Concurrent fixtures use distinct GUIDs → no shared-path collision

## D06 — Fixture correction implementation report

17 in-memory `OpenMemory()` calls replaced with `OpenFileBackedCdc()`. Retention changed from `Last(2)/100` to `All(1)` (simpler, investigation-confirmed). All original assertions preserved. Two tests intentionally remain on `OpenMemory()`: `GetCdcStatus_reports_unenrolled_state_for_fresh_database` (V4 open, no enrollment) and `Nc07_database_close_succeeds_without_active_lease` (no CDC).

## D07 — Database creation and reopen semantics verification

`Cdc_survives_database_close_and_reopen`:
- Initial open: `Create = true` (file does not exist)
- Reopen: `Create` not set (defaults to false) — verifies genuine persistence, not silent recreation
- Asserts `status.TrackingEnrolled == true` and `status.History == history` after reopen

## D08 — Public exception-contract inventory

All 8 CDC operations (`EnrollCdc`, `GetCdcStatus`, `GetCdcAnchor`, `AuditCdc`, `VerifyCdcToken`, `ReadCdc`, `TrimCdc`, `GetCdcCapabilities`) route errors through `NativeCdcErrorMap.ThrowIfFailed`. XML docs declare `<exception cref="LatticeCdcException">`. Before F-02 fix: `ThrowIfFailed` threw internal `NativeCdcException`. After: throws public `LatticeCdcException`.

## D09 — F-02 root-cause and corrective implementation report

**Root cause:** `NativeCdcErrorMap.ThrowIfFailed` constructed the internal `NativeCdcException` type, which escapes through the public API boundary. Consumers cannot catch CDC failures by the documented `LatticeCdcException` type.

**Correction:** Changed `ThrowIfFailed` to construct `LatticeCdcException` with `(LatticeCdcError)Map(code)` (identical numeric values). Removed the now-unused `NativeCdcException` class. Native error code, operation identity, and diagnostic context preserved. No ABI or native behavior changes.

## D10 — Public exception-contract witness results

`Enroll_cdc_rejected_on_in_memory_database` (W02/W03/W04):
- Catches `LatticeCdcException` (public type) ✓
- Asserts `ex.Error == LatticeCdcError.Protocol` ✓
- Asserts `ex.NativeCode == -16` ✓
- Asserts `ex.Operation == "cdc/enroll"` ✓
- Passes on all 3 platforms ✓

## D11 — Managed CDC documentation and contract reconciliation

The test class XML doc now states: "CDC enrollment requires file-backed storage (the native CDC bridge refuses in-memory databases because durable history identity requires WAL-backed persistence)." The `Enroll_cdc_rejected_on_in_memory_database` witness documents the PROTOCOL(-16) behavior as the current native error-mapping limitation (F-03 residual).

## D12 — Regression witness catalogue and requirement traceability

| Witness | Test | Status |
|---|---|---|
| W01 | Enroll_cdc_succeeds_on_fresh_database | Pass (3 platforms) |
| W02 | Enroll_cdc_rejected_on_in_memory_database | Pass |
| W03 | (same as W02 — public type catchable) | Pass |
| W04 | (same as W02 — native code preserved) | Pass |
| W05 | Open_nonexistent_database_without_create_is_rejected | Pass |
| W06 | Enroll_cdc_succeeds_on_fresh_database + Open_with_cdc_options_exercises_v5_open_path | Pass |
| W07 | Cdc_survives_database_close_and_reopen | Pass |
| W08 | Cdc_survives_database_close_and_reopen | Pass |
| W09 | ReadCdc_returns_committed_change_after_node_create | Pass |
| W10 | Independent_cdc_fixtures_do_not_interfere | Pass |
| W11 | IDisposable cleanup (all tests) | Pass |
| W12 | NC07 tests + existing assertions | Pass |
| W13 | Enroll_cdc_rejected_on_in_memory_database (no internal leak) | Pass |
| W14 | All 69 IntegrationTests + CdcAbiTests | Pass |

## D13 — Negative-control discrimination evidence

- Historical in-memory fixture → `LatticeCdcException(Protocol, -16)` (reproduces failure)
- Corrected file-backed fixture → enrollment succeeds (W01)
- Pre-remediation exception path → internal type not catchable as public (F-02)
- Corrected exception path → `LatticeCdcException` catchable (W03)
- Reopen with Create=false → genuine persistence verified (W07)

## D14 — Durable CDC state and persistence evidence

`Cdc_survives_database_close_and_reopen`: enrolls, commits a node, closes, reopens with Create=false, verifies `TrackingEnrolled == true` and `History` matches. Passes on all 3 platforms.

## D15 — Fixture concurrency, isolation, and cleanup evidence

- `Independent_cdc_fixtures_do_not_interfere` (W10): two concurrent file-backed DBs with distinct histories; writes to one don't appear in the other
- `IDisposable` cleanup: all temp paths (`.ltdb`, `-wal`, `-journal`) removed after each test
- No leaked handles (deterministic disposal via `using`)

## D16 — Local resource admission and execution receipt

Local builds and tests executed without workstation resource conflicts. No parallel build/test storms. Zig toolchain SHA-256 verified against pinned manifest before native build.

## D17 — Local build and regression results

| Project | Configuration | Passed | Failed | Skipped |
|---|---|---|---|---|
| LatticeDbSharp.Tests | Release (no native) | 18 | 0 | 5 |
| LatticeDbSharp.Tests | Release + native | 22 | 0 | 1 |
| LatticeDbSharp.IntegrationTests | Release (no native) | 0 | 0 | 69 |
| LatticeDbSharp.IntegrationTests | Release + native | 69 | 0 | 0 |

## D18 — Hosted qualification configuration and candidate provenance

- Workflow: `cdc-qualification.yml`
- Run: `50860938197`
- Candidate: `e68fcf7ba21226bb241489d447d01447b3c16aa5`
- Native: `684fd053c11a349ed283dcec2f459540e1c9cfb7` (built per-job, ABI verified)
- `LATTICEDBSHARP_NATIVE_TESTS=true` propagated via `-p:DefineConstants`
- `LATTICEDBSHARP_NATIVE_LIBRARY` and `LATTICEDBSHARP_ABI_MANIFEST` set per platform

## D19 — Cross-platform hosted execution evidence

| Platform | IntegrationTests | Tests | C ABI |
|---|---|---|---|
| linux-x64 | 69/69 pass | 22 pass, 1 skip | success |
| win-x64 | 69/69 pass | 22 pass, 1 skip | success |
| osx-arm64 | 69/69 pass | 22 pass, 1 skip | success |

All CDC behavioral tests (69) executed with native library — zero skips in IntegrationTests.

## D20 — Findings closure and residual native contract register

| Finding | Status |
|---|---|
| F-01 (18 historical failures) | **Closed** — all 69 IntegrationTests pass |
| F-02 (internal exception leak) | **Closed** — public LatticeCdcException |
| F-03 (native header undocumented preconditions + PROTOCOL masking) | **Residual** — separately authorized native contract reconciliation required |
| Native C ABI CDC coverage gap | **Residual** — no native test exercises lattice_cdc_*_v1 |

## D21 — G03 acceptance-gate matrix and implementer qualification assessment

| Gate | Condition | Status |
|---|---|---|
| G01 | Baselines verified | ✓ |
| G02 | 18 failures traced | ✓ |
| G03 | 17 fixtures corrected | ✓ |
| G04 | Creation/reopen distinguished | ✓ |
| G05 | F-02 closed | ✓ |
| G06 | Error codes preserved | ✓ |
| G07 | Contract documented | ✓ |
| G08 | Regression witnesses pass | ✓ |
| G09 | Durable CDC verified | ✓ |
| G10 | Fixture isolation | ✓ |
| G11 | Existing regression satisfied | ✓ (1 justified skip) |
| G12 | linux-x64 hosted | ✓ |
| G13 | win-x64 hosted | ✓ |
| G14 | osx-arm64 hosted | ✓ |
| G15 | S03/G03 obligations reconciled | ✓ |
| G16 | Baselines preserved | ✓ |
| G17 | Evidence sealed | ✓ |

## D22 — Final owner report

**Disposition: A — Corrective remediation complete; implementer qualification established.**

All 18 historical failures corrected. F-02 closed. All 69 IntegrationTests pass on all 3 platforms. The managed CDC implementation correctly exposes the supported native contract, rejects unsupported configurations predictably, and preserves durable CDC semantics.

**Residual findings:** F-03 (native header documentation + error mapping) and native C ABI coverage gap remain as separately authorized work.

**Recommended next commission:** `LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-INDEPENDENT-ASSURANCE-01`
