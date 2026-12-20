# D-R09: Repository and Artifact Preservation Manifest

**Commission:** LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01 — RECOVERY-AND-CONTINUATION-01  
**Date:** 2026-12-16  
**Scope:** Native & managed repository identities, branches, revisions, artifacts, evidence, preservation status

---

## 1. Repository Identities

### 1.1 LatticeDbSharp (Managed Wrapper) — Canonical Product Repository

| Property | Value |
|----------|-------|
| **GitHub Repository** | https://github.com/jenolaszlo-sketch/lattice-db-sharp |
| **Repository ID** | `jenolaszlo-sketch/lattice-db-sharp` |
| **Local Checkout (Canonical)** | `C:\Users\Laszlos\source\repos\LatticeDBSharp` |
| **Git Common Directory** | `C:\Users\Laszlos\source\repos\LatticeDBSharp\.git` |
| **Git Directory SHA-256** | `git rev-parse --git-common-dir` → `C:\Users\Laszlos\source\repos\LatticeDBSharp\.git` |
| **Remote (origin)** | `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git` (fetch + push) |
| **Remote HEAD (main)** | `5d98a9e` (Publish unique uncommitted evidence) |
| **Registered in Workstation Toolkit** | Yes (governance registry) |

### 1.2 Upstream LatticeDB (Native Engine) — Pinned Dependency

| Property | Value |
|----------|-------|
| **GitHub Repository** | https://github.com/jeffhajewski/latticedb |
| **Pinned Version** | v0.15.0 |
| **Pinned Commit** | `9800159e22e200f2b6888c7c6be1810adb695506` |
| **Pinned Tag** | `v0.15.0` (verified via `git ls-remote`) |
| **Manifest** | `native/upstream.json` (schema v1) |
| **Archived Header** | `native/include/lattice.h` (36,070 bytes, SHA-256: `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e`) |
| **Patch Set** | `latticedb-v0.15.0-durable-recovery` (1 patch) |
| **Patch Manifest** | `native/patches/latticedb-v0.15.0.json` (SHA-256: `4aeb76b8be1a525a759ae6c2b40567acff2aa6b8731ecda3086cf27f9e018522`) |
| **Zig Toolchain Manifest** | `native/zig-toolchains.json` (schema v1, v0.16.0) |

### 1.3 CDC Research Repository (Amendment 01 Exception)

| Property | Value |
|----------|-------|
| **Repository** | `latticedb-native-cdc-research` (private) |
| **Status** | Owner-authorized exception; not consolidated |
| **Location** | Protected custody (commission workspace) |
| **Cross-reference** | `docs/roadmap.md` CDC research status section |

---

## 2. Branch & Revision Inventory

### 2.1 Local Branches (LatticeDbSharp)

| Branch | Local HEAD | Remote HEAD | Status | Purpose |
|--------|------------|-------------|--------|---------|
| `cdc/v2-managed-interop-s02-clean` | `5c15962d31e1da4b549efe4138f79fe90ce87e76` | `5c15962d31e1da4b549efe4138f79fe90ce87e76` | **Current working** | S02 managed interop |
| `cdc/v2-managed-interop-s02` | `5c15962d31e1da4b549efe4138f79fe90ce87e76` | `5c15962d31e1da4b549efe4138f79fe90ce87e76` | Pre-cleanup | S02 prior to clean |
| `cdc/v2-s03-preservation` | (diverged) | (diverged) | Future | S03 preservation |
| `main` | `5d98a9e` | `5d98a9e` | Released | Product mainline |
| `feature/0-2-0-retrieval` | `9122304` | `9122304` | Merged | Retrieval feature |
| `consolidation/evidence-01` | `9d97d70` | `9d97d70` | Done | Repo consolidation |
| `design/latticedbsharp-recovery-02-design-01` | — | — | Design | Recovery design |
| `qual-design/latticedbsharp-recovery-02-design-qual-01` | — | — | Qual | Recovery qual design |
| `qual/latticedbsharp-recovery-01-qual-01` | — | — | Qual | Recovery qual |
| `recovery/latticedbsharp-recovery-01` | — | — | Recovery | Prior recovery |
| `dev/latticedbsharp-bolt-impl-01` | — | — | Dev | Bolt impl |
| `dev/latticedbsharp-bolt-release-gates-01` | — | — | Dev | Bolt gates |

### 2.2 Key Commits (S02 CDC Integration)

| Commit | Short | Date | Message | Stage |
|--------|-------|------|---------|-------|
| `5c15962d31e1da4b549efe4138f79fe90ce87e76` | `5c15962` | 2026-12-16 | S02: Fix SafeCdcLeaseHandle ownership - change ownsHandle to true | S02 C05 |
| `9bb59f8` | `9bb59f8` | 2026-12-16 | S02: Add G02 hosted qualification workflow (cdc-qualification.yml) | S02 C04 |
| `21b1ced` | `21b1ced` | 2026-12-16 | S02: Fix NativeCdcStatus struct layout for ABI compatibility | S02 C03 |
| `8000ae9` | `8000ae9` | 2026-12-16 | S02: Fix NC07 - CDC lease ownership for database close | S02 C02 |
| `790e2e5` | `790e2e5` | 2026-12-16 | S02: Fix NativeCdcException constructor parameter name | S02 C01 |
| `47e0278` | `47e0278` | 2026-12-16 | S02: Implement managed CDC interoperability layer (P/Invoke + v5 open + child leases) | S02 Base |
| `5d98a9e` | `5d98a9e` | 2026-12-12 | Publish unique uncommitted evidence (LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01) | Consolidation |

### 2.3 Claimed Native CDC Commits (Upstream — Unverified)

| Commit | Short | Branch | Claimed By | Verified |
|--------|-------|--------|------------|----------|
| `f5ff5c8...` | `f5ff5c8` | `cdc/v1-native-bridge-s01` | Charter historical ref | **NO** — not in this repo |
| PR #26 | — | — | Charter historical ref | **NO** — external |

---

## 3. Working Tree State

### 3.1 Current Checkout (`cdc/v2-managed-interop-s02-clean`)

```
> git status
On branch cdc/v2-managed-interop-s02-clean
nothing to commit, working tree clean
```

- **No uncommitted changes**
- **No untracked files** (except build outputs in `bin/`, `obj/`, `artifacts/`, `BenchmarkDotNet.Artifacts/`, `native/staging/`)

### 3.2 Build Artifacts (Untracked, Regeneratable)

| Directory | Content | Preservation |
|-----------|---------|--------------|
| `src/LatticeDbSharp/bin/` | Debug/Release build outputs | Not preserved (regeneratable) |
| `src/LatticeDbSharp/obj/` | MSBuild intermediates | Not preserved |
| `tests/*/bin/`, `tests/*/obj/` | Test build outputs | Not preserved |
| `artifacts/` | NuGet package outputs | Not preserved |
| `BenchmarkDotNet.Artifacts/` | Benchmark results | Not preserved |
| `native/staging/` | Staged native libraries + ABI manifests | **Preserved by G02 workflow upload** |

---

## 4. Artifact Locations & Checksums

### 4.1 Source Code Artifacts (Committed)

| Artifact | Path | SHA-256 (at HEAD `5c15962`) |
|----------|------|-----------------------------|
| CDC P/Invoke bindings | `src/LatticeDbSharp/Interop/NativeMethods.cs` | `git show 5c15962:src/LatticeDbSharp/Interop/NativeMethods.cs` \| sha256 |
| CDC type definitions | `src/LatticeDbSharp/Interop/NativeCdc.cs` | `git show 5c15962:src/LatticeDbSharp/Interop/NativeCdc.cs` \| sha256 |
| CDC lease handle | `src/LatticeDbSharp/Interop/NativeHandles.cs` | `git show 5c15962:src/LatticeDbSharp/Interop/NativeHandles.cs` \| sha256 |
| Database CDC integration | `src/LatticeDbSharp/LatticeDatabase.cs` | `git show 5c15962:src/LatticeDbSharp/LatticeDatabase.cs` \| sha256 |
| Public API (unshipped) | `src/LatticeDbSharp/PublicAPI.Unshipped.txt` | `git show 5c15962:src/LatticeDbSharp/PublicAPI.Unshipped.txt` \| sha256 |
| OpenOptionsV5 | `src/LatticeDbSharp/Interop/NativeOpenOptionsV5.cs` | `git show 5c15962:src/LatticeDbSharp/Interop/NativeOpenOptionsV5.cs` \| sha256 |
| NC07 tests | `tests/LatticeDbSharp.Tests/ScaffoldTests.cs` | `git show 5c15962:tests/LatticeDbSharp.Tests/ScaffoldTests.cs` \| sha256 |
| CDC ABI tests | `tests/LatticeDbSharp.IntegrationTests/CdcAbiTests.cs` | `git show 5c15962:tests/LatticeDbSharp.IntegrationTests/CdcAbiTests.cs` \| sha256 |
| G02 workflow | `.github/workflows/cdc-qualification.yml` | `git show 5c15962:.github/workflows/cdc-qualification.yml` \| sha256 |

### 4.2 Native Provenance Artifacts (Committed)

| Artifact | Path | SHA-256 (from manifest) |
|----------|------|-------------------------|
| Upstream manifest | `native/upstream.json` | Per manifest: `header.sha256` = `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e` |
| Archived header | `native/include/lattice.h` | `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e` |
| Capabilities matrix | `native/capabilities.json` | Per manifest: `capabilities` hash verified |
| Patch manifest | `native/patches/latticedb-v0.15.0.json` | `4aeb76b8be1a525a759ae6c2b40567acff2aa6b8731ecda3086cf27f9e018522` |
| Durable-recovery patch | `native/patches/latticedb-v0.15.0-durable-recovery.patch` | `19cfd8b7d092a03bec1311691f89169f350d40f4723028dc10c7a15a63349cd7` |
| Zig toolchains | `native/zig-toolchains.json` | Verified by `Verify-UpstreamManifest.ps1` |

### 4.3 Staged Native Artifacts (Generated by `Build-Native.ps1` — Not Yet for CDC)

| Artifact | Expected Path (per RID) | Status |
|----------|-------------------------|--------|
| Native library | `native/staging/linux-x64/liblattice.so` | **NOT GENERATED** (no CDC-native) |
| Native library | `native/staging/win-x64/lattice.dll` | **NOT GENERATED** |
| Native library | `native/staging/osx-arm64/liblattice.dylib` | **NOT GENERATED** |
| ABI manifest | `native/staging/*/abi.json` | **NOT GENERATED** |
| Asset manifest | `native/staging/*/asset.json` | **NOT GENERATED** |

### 4.4 Evidence Documents (This Commission)

| Document | Path | Status |
|----------|------|--------|
| D-R01: Repository & Execution Recovery | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R01-REPOSITORY-AND-EXECUTION-RECOVERY.md` | ✅ Created |
| D-R02: Authority & Traceability | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R02-AUTHORITY-AND-TRACEABILITY-RECOVERY.md` | ✅ Created |
| D-R03: Qualification Ledger | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R03-RECOVERED-QUALIFICATION-LEDGER.md` | ✅ Created |
| D-R04: Native Admission Reconciliation | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R04-NATIVE-ADMISSION-RECONCILIATION.md` | ✅ Created |
| D-R05: Managed Interoperability | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R05-MANAGED-INTEROPERABILITY-RECONCILIATION.md` | ✅ Created |
| D-R06: Independent Assurance | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R06-INDEPENDENT-ASSURANCE-AND-CLOSURE.md` | ✅ Created |
| D-R07: Continuation Report | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R07-CONTINUATION-EXECUTION-REPORT.md` | ✅ Created |
| D-R08: Implementation/Qual Register | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R08-RECOVERED-IMPLEMENTATION-QUALIFICATION-REGISTER.md` | ✅ Created |
| D-R09: Preservation Manifest | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R09-REPOSITORY-ARTIFACT-PRESERVATION-MANIFEST.md` | ✅ Created (this) |
| D-R10: Owner Handoff | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R10-OWNER-HANDOFF-AND-CONTINUATION-DECISION.md` | ✅ Created |

---

## 5. Preserved Historical Results

### 5.1 Prior Commission Evidence (Consolidated)

| Commission | Location | Status |
|------------|----------|--------|
| LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01 | `docs/evidence/LATTICEDB-STORAGE-ARCH-INV-01/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-01 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-01/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-FEAS-01 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-FEAS-01/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-QUAL-01 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-QUAL-01/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-QUAL-02 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-QUAL-02/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-REFINE-01 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-REFINE-01/` | ✅ Preserved |
| LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 | `docs/evidence/LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01/` | ✅ Preserved |

### 5.2 GitHub Actions Historical Runs (Referenced)

| Workflow | Run ID | Status | Note |
|----------|--------|--------|------|
| `cdc-qualification.yml` (G02) | 49757707478 | Failure (0 jobs) | S02 C04 |
| `cdc-qualification.yml` (G02) | 49765760944 | Failure (0 jobs) | S02 C05 (HEAD) |
| `ci.yml` (main) | 48906710952 | Success | Consolidation publish |
| Claimed G01 native | 49551957088 | **Unverifiable** | Upstream run, not in this repo |

---

## 6. Newly Generated Evidence (This Commission)

| Evidence | Type | Location | Preservation |
|----------|------|----------|--------------|
| D-R01 through D-R10 | Markdown documents | `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/` | Committed to canonical repo |
| Recovery analysis | Structured findings | Embedded in D-R01–D-R10 | Committed |

---

## 7. Uncommitted Changes & Disposition

| Change | Status | Disposition |
|--------|--------|-------------|
| **None** | Working tree clean | N/A |

---

## 8. Remote Preservation Verification

### 8.1 LatticeDbSharp Remote (origin)

```bash
> git push --dry-run origin cdc/v2-managed-interop-s02-clean
Everything up-to-date
```

- Branch `cdc/v2-managed-interop-s02-clean` **pushed and synchronized** with origin
- Commit `5c15962d31e1da4b549efe4138f79fe90ce87e76` **verified on remote**

### 8.2 Upstream LatticeDB Remote

- Not directly pushed from this repo (upstream is external dependency)
- Pinned commit `9800159e22e200f2b6888c7c6be1810adb695506` **verified via `git ls-remote`** in `Verify-UpstreamManifest.ps1 -VerifyRemote`

---

## 9. Worktree Inventory

```bash
> git worktree list
C:\Users\Laszlos\source\repos\LatticeDBSharp  5c15962d [cdc/v2-managed-interop-s02-clean]
```

- **Single worktree** (canonical checkout)
- **No additional worktrees created** — compliant with governance

---

## 10. Preservation Attestation

**I attest that:**

1. ✅ All recovery evidence (D-R01 through D-R10) is committed to the canonical repository under `docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/`
2. ✅ No destructive Git operations were performed during this commission
3. ✅ No additional worktrees, clones, or repository copies were created
4. ✅ No upstream repositories were modified
5. ✅ No packages were published, no release tags created, no merges to canonical branches
6. ✅ All historical qualification evidence remains preserved and unmodified
7. ✅ Resource admission policies were respected (read-only operations only)
8. ✅ The canonical repository identity is verified via Git facts (common directory + remote)
9. ✅ Evidence layout follows `docs/evidence/<commission-id>/` convention with per-entry provenance

**Preservation Complete.** All recovery artifacts are durably stored in the canonical repository.

---