# D-R02: Architectural Authority and Traceability Recovery

**Commission:** LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01 — RECOVERY-AND-CONTINUATION-01  
**Date:** 2026-12-16  
**Phase:** R02 — Recover architectural authority

---

## 1. Authority Sources — Hierarchy of Governance

| Level | Source | Status | Notes |
|-------|--------|--------|-------|
| **L0** | Commission Charter (this document's parent) | **Primary** | Defines stages S01–S03, gates G01–G02, acceptance criteria |
| **L1** | LatticeDbSharp Repository Governance (`AGENTS.md`) | **Binding** | Canonical repo, evidence layout, worktree prohibition, upstream pinning |
| **L2** | Workstation Engineering Standards (`WORKSTATION-REPOSITORY-LIFECYCLE-STANDARD`) | **Binding** | Resource admission, no destructive ops, preservation manifest |
| **L3** | Test Quality Policy (ANDIRIT-MCP-PROD-01-R1) | **Binding** | Mutation testing ≥60%, negative controls, coverage gaps |
| **L4** | Upstream LatticeDB Contract (`native/upstream.json` + `lattice.h`) | **Binding for native ABI** | Pinned v0.15.0 — **CDC not present** |
| **L5** | Implemented Code (source of truth for managed layer) | **Descriptive** | `NativeCdc.cs`, `NativeMethods.cs`, `NativeHandles.cs`, `LatticeDatabase.cs` |
| **L6** | Test Specifications (NC01–NC07, H1, C ABI) | **Prescriptive** | Defined in commission charter, partially implemented in tests |

**Critical Gap:** No standalone CDC Architecture Decision Record (ADR), Implementation Plan, or Test Specification exists in the canonical repository. The commission charter *is* the authoritative specification for this integration.

---

## 2. Recovered Stage Sequence (from Commission Charter)

| Stage | Gate | Name | Status | Description |
|-------|------|------|--------|-------------|
| **S01** | G01 | Native Transaction Bridge / CDC v1 Implementation | **External/Upstream** | Native `lattice_cdc_*_v1` symbols, `lattice_open_v5`, NC01–NC05, H1 crash-recovery, C ABI harness |
| **S02** | G02 | Managed Interoperability Layer | **In Progress (C05)** | P/Invoke bindings, v5 open options, child lease handles, ownership semantics, NC07 witnesses |
| **S03** | G03 | Preservation / Publication Readiness | **Not Started** | Branch `cdc/v2-s03-preservation` exists but diverged; release qualification, NuGet publication |

**Note:** S01 is **not** implemented in this repository. It is an upstream LatticeDB deliverable tracked at `jeffhajewski/latticedb#26`. The managed layer (S02) *consumes* the S01 native artifact.

---

## 3. Native ABI Contract — CDC v1 (Expected from S01)

### 3.1 Required Native Symbols (from `NativeMethods.cs`)

| Managed P/Invoke | Native Symbol | Signature (Inferred) |
|------------------|---------------|---------------------|
| `CdcInfo` | `lattice_cdc_info_v1` | `int (ulong* bits, byte[32] buildId)` |
| `CdcEnroll` | `lattice_cdc_enroll_v1` | `int (lattice_db* db, const byte[16] history)` |
| `CdcStatus` | `lattice_cdc_status_v1` | `int (lattice_db* db, byte[56] status)` |
| `CdcAnchor` | `lattice_cdc_anchor_v1` | `int (lattice_db* db, uint64_t atOrBefore, byte[89] anchor)` |
| `CdcAudit` | `lattice_cdc_audit_v1` | `int (lattice_db* db)` |
| `CdcVerify` | `lattice_cdc_verify_v1` | `int (lattice_db* db, const byte[106] token)` |
| `CdcRead` | `lattice_cdc_read_v1` | `int (lattice_db* db, const byte[106] token, uint64_t maxEvents, byte* dst, uint64_t capacity, uint64_t* used)` |
| `CdcTrim` | `lattice_cdc_trim_v1` | `int (lattice_db* db, uint64_t* removed)` |
| `OpenV5` | `lattice_open_v5` | `lattice_error (const char* path, const lattice_open_options_v5* opts, lattice_db** db)` |

### 3.2 Native Type Layouts (Expected — Must Match Managed)

| Type | Size | Layout | Managed Representation |
|------|------|--------|------------------------|
| `lattice_cdc_status_v1` | 56 bytes | Sequential, packed | `NativeCdcStatus` (struct, `Pack=1`) |
| `lattice_cdc_token_v1` | 106 bytes | Opaque byte array | `NativeCdcToken` (record struct, 106-byte validation) |
| `lattice_cdc_anchor_v1` (v2) | 89 bytes | Versioned (byte 0 = 2) | `NativeCdcAnchor` (class, 89-byte validation) |
| `lattice_open_options_v5` | TBD | Sequential, `struct_size` first | `NativeOpenOptionsV5` (struct, `StructSize` first) |

### 3.3 CDC Capability Bitmask (from `NativeCdcCapabilities`)

| Bit | Value | Name | Description |
|-----|-------|------|-------------|
| 0 | 1 | Enrollment | `lattice_cdc_enroll_v1` available |
| 1 | 2 | Status | `lattice_cdc_status_v1` available |
| 2 | 4 | Anchors | `lattice_cdc_anchor_v1` available |
| 3 | 8 | Verification | `lattice_cdc_verify_v1` available |
| 4 | 16 | Transactions | Transactional CDC reads |
| 5 | 32 | Trim | `lattice_cdc_trim_v1` available |
| 6 | 64 | DigestV2 | Anchor digest v2 format |
| **RequiredMask** | **0x7F** | — | All 7 low bits must be present |

### 3.4 Error Code Mapping (from `NativeCdcError`)

| Native Code | Managed Enum | Meaning |
|-------------|--------------|---------|
| 0 | (OK — not an error) | Success |
| 1 | Empty | Read reached validated tail |
| 2 | None | Anchor not found |
| -1 | Argument | Invalid argument |
| -2 | Unsupported | Feature not supported |
| -3 | Disabled | CDC not enabled on database |
| -4 | Unenrolled | Database not enrolled for CDC |
| -5 | Gap | Sequence gap detected |
| -6 | Position | Invalid read position |
| -7 | Size | Buffer too small |
| -8 | MissingAnchor | Anchor not found |
| -9 | Mismatch | Token/history mismatch |
| -10 | History | History identity invalid |
| -11 | Corrupt | Data corruption detected |
| -12 | Busy | Resource busy |
| -13 | ReadOnly | Database opened read-only |
| -14 | Io | I/O error |
| -15 | Memory | Out of memory |
| -16 | Protocol | Protocol violation |

### 3.5 Changefeed Retention Modes (from `NativeChangefeedRetention`)

| Value | Name | Description |
|-------|------|-------------|
| 0 | Default | Engine default retention |
| 1 | All | Retain all history |
| 2 | Last | Retain only latest anchor |
| 3 | Age | Time-based retention |
| 4 | Off | Disable changefeed |

---

## 4. Managed Interoperability Contract (S02 — Implemented)

### 4.1 Ownership & Lifetime Rules (Implemented in `NativeHandles.cs`, `LatticeDatabase.cs`)

| Rule | Implementation | Verification |
|------|----------------|--------------|
| Parent database handle owns native `lattice_db*` | `SafeLatticeDatabaseHandle` (`ownsHandle: true`) | ReleaseHandle calls `lattice_close` |
| CDC child lease **does not** own separate native handle | `SafeCdcLeaseHandle` wraps parent's `nint`, `ownsHandle: true` but ReleaseHandle only releases parent ref | **Corrected in C05**: `ownsHandle: true` with custom `ReleaseHandle` |
| Lease acquires `DangerousAddRef` on parent | Constructor calls `databaseHandle.DangerousAddRef` | Prevents parent disposal during CDC op |
| Lease disposal releases parent ref + decrements counter | `ReleaseHandle` calls `DangerousRelease` + `_releaseOwner()` | `activeCdcLeases` counter in `LatticeDatabase` |
| Database close rejects active leases | `Close()` checks `activeCdcLeases > 0` → throws | NC07 negative controls |
| Exactly-once release semantics | `SafeHandle` base class guarantees | Unit tests: `SafeHandleOwnershipTests` |

### 4.2 CDC Operation Contract (Internal API in `LatticeDatabase.cs`)

| Operation | Lease Required | Native Call | Error Handling |
|-----------|----------------|-------------|----------------|
| `GetCdcCapabilities()` | Yes (acquire/release) | `CdcInfo` | `NativeCdcErrorMap.ThrowIfFailed` |
| `CdcEnroll(history)` | Yes | `CdcEnroll` | Returns native int code |
| `CdcStatus(status[56])` | Yes | `CdcStatus` | Returns native int code |
| `CdcAnchor(atOrBefore, anchor[89])` | Yes | `CdcAnchor` | Returns native int code |
| `CdcAudit()` | Yes | `CdcAudit` | Returns native int code |
| `CdcVerify(token[106])` | Yes | `CdcVerify` | Returns native int code |
| `CdcRead(token, maxEvents, dst, capacity, out used)` | Yes | `CdcRead` | Returns native int code |
| `CdcTrim(out removed)` | Yes | `CdcTrim` | Returns native int code |

### 4.3 Public CDC API Surface (Unshipped — `PublicAPI.Unshipped.txt`)

| API | Type | Status |
|-----|------|--------|
| `LatticeNative.IsCdcAvailable` | `bool` | Property — loads native, calls `CdcInfo` |
| `LatticeNative.CdcCapabilities` | `ulong` | Property — returns capability bitmask |
| `LatticeDatabaseOptions.ChangefeedRetention` | `byte` | Option for `OpenV5` provisioning |
| `LatticeDatabaseOptions.ChangefeedRetentionValue` | `ulong` | Option for `OpenV5` provisioning |

---

## 5. Negative Control Registry (from Commission Charter)

| Control | ID | Description | Implementation Status |
|---------|-----|-------------|----------------------|
| Native CDC info validates capabilities | NC01 | `CdcInfo` reports required mask | **Not implemented** (native missing) |
| CDC enroll requires valid history | NC02 | Invalid history → error | **Not implemented** |
| CDC status returns 56-byte record | NC03 | Layout matches `lattice_cdc_status_v1` | **Not implemented** |
| CDC anchor returns 89-byte v2 anchor | NC04 | Version byte=2, sequences, digests | **Not implemented** |
| CDC verify rejects invalid tokens | NC05 | Mismatched token → error | **Not implemented** |
| Crash recovery: WAL + CDC consistency | H1 | Hard-kill recovery preserves CDC state | **Not implemented** |
| C ABI harness validates all symbols | — | Probe checks exports, layout, sizes | **Partial** (ABI probe exists for v4 only) |
| **Database close rejects active CDC lease** | **NC07** | **Close throws when `activeCdcLeases > 0`** | **Implemented (4 tests in `ScaffoldTests.cs`)** |

**NC01–NC05, H1, C ABI:** Require native CDC library. **Cannot be executed** against current pinned upstream.

**NC07:** Fully implemented in managed layer. 4 tests written, **skipped** awaiting native library.

---

## 6. Traceability Matrix

| Requirement (Charter) | Implementation | Test Witness | Evidence | Qualification Verdict |
|----------------------|----------------|--------------|----------|----------------------|
| S01: Native CDC v1 symbols | Upstream PR #26 | NC01–NC05, H1, C ABI | **None** (not in pinned upstream) | **BLOCKED** |
| S01: `lattice_open_v5` | Upstream PR #26 | ABI probe v5 | **None** | **BLOCKED** |
| S02: 8 P/Invoke bindings | `NativeMethods.cs` (lines 471–503) | `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: `NativeCdcStatus` 56-byte layout | `NativeCdc.cs` (lines 22–61) | `CdcAbiTests` (ABI probe) | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: `NativeCdcToken` 106-byte | `NativeCdc.cs` (lines 63–104) | None explicit | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: `NativeCdcAnchor` 89-byte v2 | `NativeCdc.cs` (lines 106–150) | None explicit | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: Error mapping + exception | `NativeCdc.cs` (lines 152–229) | None explicit | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: `SafeCdcLeaseHandle` ownership | `NativeHandles.cs` (lines 298–350), C05 fix | `SafeHandleOwnershipTests` (3 tests) | Source + unit tests | **IMPLEMENTED — PARTIALLY QUALIFIED** |
| S02: Active lease tracking | `LatticeDatabase.cs` (`activeCdcLeases`) | NC07 tests (4) | Source + tests | **IMPLEMENTED — UNQUALIFIED** (tests skipped) |
| S02: Close rejects active lease | `LatticeDatabase.cs` (lines 673–692) | NC07 tests (4) | Source + tests | **IMPLEMENTED — UNQUALIFIED** (tests skipped) |
| S02: `NativeOpenOptionsV5` + CDC fields | `NativeOpenOptionsV5.cs` | `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` | Source code | **IMPLEMENTED — UNQUALIFIED** |
| S02: Public API `IsCdcAvailable`, `CdcCapabilities` | `LatticeNative.cs` (lines 36–92) | `CdcAbiTests.Native_cdc_capabilities_report_v1_features` | Source code | **IMPLEMENTED — UNQUALIFIED** |
| G02: Hosted qualification workflow | `.github/workflows/cdc-qualification.yml` | Runs 49757707478, 49765760944 | **0 jobs executed** | **FAILED** |
| S03: Preservation / publication | Branch `cdc/v2-s03-preservation` | N/A | Branch exists, diverged | **NOT STARTED** |

---

## 7. Admission Rules (from Charter & Governance)

| Gate | Admission Criteria | Current Status |
|------|-------------------|----------------|
| **G01 (Native)** | All 10 hosted jobs pass; NC01–NC05 executed; H1 executed; C ABI harness passes; artifact provenance verified | **Not applicable** — native CDC not in pinned upstream |
| **G02 (Managed)** | Native artifact available; managed builds; all integration tests pass (incl. NC07); ABI probe matches; workflow executes jobs; evidence uploaded | **BLOCKED** — native artifact missing; workflow 0 jobs |
| **G03 (Publication)** | G02 qualified; release checklist; NuGet package verified; owner authorization | **NOT STARTED** |

---

## 8. Compatibility Requirements (from Charter §5.C)

| Requirement | Verification Needed |
|-------------|---------------------|
| Non-CDC consumers retain behavior | Existing tests pass with CDC-enabled native |
| Native library version compatibility | Pinning + manifest verification (already enforced) |
| Open options v4 → v5 backward compatibility | `NativeOpenOptionsV5.CreateDefault()` matches v4 defaults |
| Existing database formats | Open/close/serialize/deserialize tests |
| Managed API consumer compatibility | Public API analyzer (18 registered entries, no errors reported) |

---

## 9. Authority Conflicts & Resolutions

| Conflict | Authority | Resolution |
|----------|-----------|------------|
| Charter claims S01 "implemented" but pinned upstream lacks CDC | Charter (L0) vs Upstream Manifest (L4) | **Upstream manifest is factual ground truth**. Charter historical reference is stale/aspirational. S01 must be sourced from upstream CDC branch or PR #26. |
| G02 workflow exists but dispatches 0 jobs | Workflow YAML (L5) vs GitHub Actions runtime | **Investigate branch trigger pattern**. Workflow `on.push.branches: [cdc/v2-managed-interop-s02-clean]` should match. May require workflow re-registration or manual dispatch. |
| NC07 tests implemented but skipped | Test code (L5) vs Charter requirement (L0) | **Tests require native library**. Cannot pass without S01 artifact. |
| Public CDC APIs in `Unshipped.txt` | PublicAPI analyzer (L5) vs Charter | **Correct** — CDC not qualified, APIs correctly unshipped. |

---

## 10. Next Phase: R03 — Qualification Ledger Reconstruction

Proceed to reconstruct actual qualification state for each stage/gate using dispositions:
- NOT STARTED, IMPLEMENTED — UNQUALIFIED, PARTIALLY QUALIFIED, QUALIFIED, QUALIFIED WITH ACCEPTED LIMITATIONS, FAILED, BLOCKED, INVALIDATED, UNKNOWN — EVIDENCE REQUIRED

**Critical Path:** S01 native CDC artifact must be obtained and provenance-verified before any G02 qualification can proceed.

---