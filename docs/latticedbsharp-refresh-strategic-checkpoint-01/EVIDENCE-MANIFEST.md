# EVIDENCE-MANIFEST

**Commission:** LATTICEDBSHARP-REFRESH-STRATEGIC-CHECKPOINT-01
**Date:** 27 November 2026
**Purpose:** Record exact identities, commands and custody for the checkpoint. This manifest is additive; it does not replace historical evidence.

## 1. Environment

| Item | Value |
|---|---|
| OS | Microsoft Windows 11 Home Single Language, 10.0.26200, build 26200, 64-bit |
| Filesystem | NTFS |
| PowerShell | 5.1.26100.9818 |
| Python | 3.14.8 |
| Git | 2.55.0.windows.3 |
| Public repository | This repository |
| External research workspace | Qualification fixtures, native checkouts and the Astra research package were used from an external workspace and are not redistributed here |

## 2. Repository custody

| Item | Value |
|---|---|
| Research checkpoint branch | `feature/0-2-0-retrieval` |
| Research checkpoint HEAD | `2a63b0b63865617b4e3ebb975a4007fc9680bdb7` |
| Research checkpoint tree | `8782d1ef2a3abb1eb0a0d6ff921b20e9ac71950f` |
| Published 0.3.0 commit | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` |
| Published 0.3.0 tree | `bbbbe1281ab3b4dafdb3b6ce1775d5c6f4007c2a` |
| Difference from published tree at checkpoint | Only `docs/roadmap.md` (28 tracked lines between the feature branch and the published tree, plus the pre-existing 13-line unstaged owner edit); source files identical |
| Documentation publication base | `5747c8a7c858d0afbca3b5a0d3d022aeb00de3ce` (`main`) |
| Publication mode | Documentation-only fast-forward to canonical `main`; exact commit is recorded in Git history |
| Branches/worktrees created | None |
| Production changes | None |

The pre-existing roadmap content was preserved while the public roadmap was
refreshed. The checkpoint research workspace retains the unredacted evidence;
this public directory contains the reviewed documentation and a sanitized
evidence subset.

## 3. Published production baseline

### 3.1 Package

| Item | Value |
|---|---|
| Archive used | Archival copy of the published package in the external qualification workspace |
| Archive size | 5,974,974 bytes |
| Archive SHA-256 | `714a712fcce6694e471cf3970bc1a7fb31f62735627f19f2afb86c8bc880bef0` |
| Independent download | `https://api.nuget.org/v3-flatcontainer/latticedbsharp/0.3.0/latticedbsharp.0.3.0.nupkg`, re-downloaded 27 November 2026, same size and SHA-256; receipt in `evidence/nuget-download-receipt.txt` |
| nuspec version | 0.3.0 |
| nuspec repository commit | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` |
| Native pin recorded in package | LatticeDB v0.15.0, `9800159e22e200f2b6888c7c6be1810adb695506`, Zig 0.16.0 |
| Patch set | `latticedb-v0.15.0-durable-recovery`, manifest `4aeb76b8...`, patch `19cfd8b7...` |
| Effective patched-source SHA-256 | `55d9ad7fd417592aa95e7c72d266f8a1717579e26b8996c834136ca094b99920` |

### 3.2 Native and managed members

| Member | Size | SHA-256 |
|---|---:|---|
| `runtimes/win-x64/native/lattice.dll` | 2,580,992 | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` |
| `runtimes/linux-x64/native/liblattice.so` | 14,374,704 | `1a1d692ee3a60be9e72b0e11d25b373354a7564beb6c1d97fc41117f779f5c25` |
| `runtimes/osx-arm64/native/liblattice.dylib` | 2,173,424 | `93aaaa0baac3d26c15b3719450de8a3a4c71032bfd4eb8743d76e54d7695c267` |
| `lib/net8.0/LatticeDbSharp.dll` | 108,032 | `8b25401736c3a1d80c50fd099cf65c3ed00976c9b313a82f4fa940f7fd4e4302` |
| `lib/net8.0/LatticeDbSharp.xml` | 36,251 | `b5d060a86d866154b1465e479b820da79b98be05e755b4d69f1954058e55aba0` |

The Windows asset manifest records 84 verified exports. The published `lattice.dll` reports `0.15.0`.

### 3.3 Local historical artifact not used as production identity

| Item | Value |
|---|---|
| Path | `artifacts/packages/LatticeDbSharp.0.3.0.nupkg` (repository-relative; ignored build artifact) |
| Size | 5,035,846 bytes |
| SHA-256 | `22e8fd577a653c0bba1f2f6ec33e2438c20c6c29eedee4eec2994b8776771483` |
| Windows DLL | 2,580,992 bytes, `52536ba53a09af1e8476075ee5e265c030ed63ba64cde31d0eb506da09f9849d` |
| Verified exports | 36 |
| Status | Local historical pack; **not** the published NuGet archive. Behaviour matched in the reproduction, but it is not the production identity. |

### 3.4 Native source and patch

| Item | Value |
|---|---|
| Upstream repository | `https://github.com/jeffhajewski/latticedb` |
| Base commit | `9800159e22e200f2b6888c7c6be1810adb695506` (v0.15.0) |
| Patch file | `native/patches/latticedb-v0.15.0-durable-recovery.patch`, 6,845 bytes, SHA-256 `19cfd8b7d092a03bec1311691f89169f350d40f4723028dc10c7a15a63349cd7` |
| Patch manifest | `native/patches/latticedb-v0.15.0.json`, SHA-256 `4aeb76b8be1a525a759ae6c2b40567acff2aa6b8731ecda3086cf27f9e018522` |
| Changed paths | `src/storage/database.zig`, `src/storage/wal.zig` |
| Archived header | 36,070 bytes, SHA-256 `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e` |

## 4. Upstream v0.18.1 and recovery evidence

| Role | Identity |
|---|---|
| Upstream v0.18.1 | `ce4d672ed3996931f2bd00c36238203502a7360c` |
| Official Windows release DLL | 3,546,624 bytes, `6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0` |
| Compiled v0.18.1 source DLL | 3,740,672 bytes, `d1c6a636f91e20e24db7d8bb3283d7c040ba69d4aa86d05c23526a535533dff7` |
| Experimental strict candidate | `855de452310554ae451c2ce5302d84f17100f72c`, tree `5c48018c72dd06d786dcdb8c2642e4aa3302b02f` |
| Candidate Windows DLL | 3,743,232 bytes, `cba80b1d70f3c983caf5ac409f1d2d9b401f267152d86dc0fd0cf1b7e3b60085` |
| Candidate producer report/patch | `593d84c13c93038d1ca9be4ef991e6fb5a415be3` |
| Independent strict qualification | `d467bd604cf1ceb2e374b264f7d4b6405aa4d8a3` |
| Published refresh assessment | `5747c8a7c858d0afbca3b5a0d3d022aeb00de3ce` |
| Rejected dual-slot design | `42f3eb7da95b9b24d2a19ecdc86fc6f39e994fe7` |
| Independent design qualification | `40fc5b46e26ce040049d9b657607b9495f25a558` |

Source checkouts used for the source analysis:

- External upstream checkout at `ce4d672...`, clean, with tags `v0.15.0` and `v0.18.1`.
- External v0.18.1 source build used for the source-build observation. Its DLL hash is recorded above.

## 5. Alternative-architecture package

| Item | Value |
|---|---|
| Package | External Astra research package `latticedbsharp-refresh-recovery-alt-design-01` (not redistributed here) |
| Archive | `latticedbsharp-refresh-recovery-alt-design-01.zip` |
| Archive size | 83,537 bytes |
| Expected SHA-256 | `71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1` |
| Actual SHA-256 | `71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1` |
| Verifier | `python -B model/verify_package.py` exit 0 |
| Verifier output | `26 file hashes, 13 documents, 3726 observations, 69 historical mappings verified` |
| Files in directory | 27 (26 hashed + `SHA256SUMS`) |
| Archive/directory comparison | Extracted archive compared file-by-file with the directory: 27/27 identical by SHA-256 |

Reconciled counts are recorded in [ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md](ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md). They are protocol-model results, not native qualification.

## 6. Reproduction receipts

All receipts are under `evidence/`.

| File | Size | SHA-256 | Content |
|---|---:|---|---|
| `baseline-reproduction.json` | 9,796 | `ed40240792d7f17c15774cf4cd13b5ae2a9a017e06f7dc907813d8179b2668ad` | Published 0.3.0 Windows DLL; three-row fixture; clean/truncate/remove/undercount in read-write and read-only |
| `baseline-multiframe-reproduction.json` | 6,733 | `8306643fcd78785b69fcb6ba942fbd2fde37a2a3a053c924fe5d90471529977e` | Published 0.3.0 Windows DLL; four-row fixture with a multi-frame transaction |
| `upstream-u1-release.json` | 9,214 | `e4f5f30997f657707a2c4de264b7b2c23a754c8dba48dc618a932182beb10d7c` | v0.18.1 official release DLL; U-1/U-2 cases |
| `upstream-u1-source-build.json` | 9,213 | `175dc19ea9f43f14d7f428e18cd78f0ccb9acfb0afdf958b323dcb9c75c8c7c3` | v0.18.1 compiled source DLL; U-1/U-2 cases |
| `upstream-u2-baseline.json` | 4,889 | `eac4da61ff42584ae993eb6da2e5f0071fcd88bdccb75e75c5e386c8ab154120` | Patched v0.15.0 baseline; unknown record type and controls |
| `upstream-v0181-truncation.json` | 11,648 | `2824fede4f7835eb3993c48b97a4f26cf95bcb3e3320ee5aca7b72686164ec47` | v0.18.1 official release DLL; final-frame truncation family |
| `alt-package-verify.txt` | 81 | `ed5fa284d75f7e77dfae1b4d053fc7d44639bf73d0c7cb83e1320cb978b2d356` | Alt package verifier output |
| `nuget-download-receipt.txt` | 405 | `123bde422601c1b4a64e03d6896868ab8dd0878e7bd1beaf8546c83393f23684` | Published NuGet 0.3.0 archive re-download receipt |

Reproduction scripts:

| File | Size | SHA-256 |
|---|---:|---|
| `repro_baseline.py` | 2,350 | `387bb8181afdcea538ba0d6b2941e7bf6bfdf195998b1f11491fbb66e62dc4cb` |
| `repro_cases.py` | 2,234 | `6e2b9ffa0e3005a70426d169cf5c427cec85c70401ea2eaef09a1ef74a3edd05` |
| `repro_multiframe.py` | 1,818 | `de280fc085246ec8d3bcb987380e93ab40f550891b85d4751ba0a131c7ef9065` |

The scripts require the external independent qualification harness. Set
`LATTICE_QUALIFICATION_HARNESS` to the directory containing
`qualification_campaign.py`. The harness is not redistributed in this
repository.

They create fresh fixtures, mutate disposable copies, run each observation in an
isolated child process, and record exact rows, file-family hashes and native
exits. They do not reuse producer fixture bytes or expected outcomes.

### 6.1 Reproduction commands

Set these external paths before running. They are placeholders, not repository
paths:

```powershell
$PublishedWin = "<published-package>/runtimes/win-x64/native/lattice.dll"
$V0181Release = "<v0.18.1-release>/lattice.dll"
$V0181Source  = "<v0.18.1-source-build>/lattice.dll"
$Work         = "<scratch-directory>"
$env:LATTICE_QUALIFICATION_HARNESS = "<external-harness-directory>"
```

From the public `evidence/` directory:

```powershell
python -B repro_baseline.py $PublishedWin published-0.3.0-baseline-win-x64 "$Work/run-published-final"

python -B repro_multiframe.py $PublishedWin "$Work/run-multiframe"

python -B repro_cases.py $V0181Release v0.18.1-release-win-x64 $V0181Release "$Work/run-u1-release" `
  "clean,removed-middle,duplicate-frame,reordered,invalid-frame-number,invalid-prev-lsn,unknown-record-type,checksum-final"

python -B repro_cases.py $V0181Source v0.18.1-source-win-x64 $V0181Source "$Work/run-u2-source" `
  "clean,removed-middle,duplicate-frame,reordered,invalid-frame-number,invalid-prev-lsn,unknown-record-type,checksum-final"

python -B repro_cases.py $PublishedWin published-0.3.0-baseline-win-x64 $PublishedWin "$Work/run-u2-baseline" `
  "clean,unknown-record-type,removed-middle,invalid-prev-lsn"
```

The published package path is an archival or freshly downloaded copy of the
NuGet 0.3.0 archive. The output receipts in this directory are copies of those
runs.

## 7. Historical evidence preserved

| Evidence | Location/revision | Result |
|---|---|---|
| Recovery producer | `recovery/latticedbsharp-recovery-01` at `593d84c13c93038d1ca9be4ef991e6fb5a415be3` | Preserved |
| Independent recovery qualification | `qual/latticedbsharp-recovery-01-qual-01` at `d467bd604cf1ceb2e374b264f7d4b6405aa4d8a3` | Preserved; QF-001 blocking finding |
| Design | `design/latticedbsharp-recovery-02-design-01` at `42f3eb7da95b9b24d2a19ecdc86fc6f39e994fe7` | Preserved |
| Design qualification | `qual-design/latticedbsharp-recovery-02-design-qual-01` at `40fc5b46e26ce040049d9b657607b9495f25a558` | Preserved; 21 supported silent losses / 59 cases |
| Alternative architecture | External Astra research package (not redistributed here) | Preserved; 26 files verified, archive hash recorded above |
| Historical artifact checksums | External Astra package `evidence/input-inventory.json` | 55/55 matched committed Git bytes |
| Historical case index | External Astra package `evidence/historical-cases.json` | 69 IDs: 48 strict + 21 design |

No historical file was edited, re-dated or moved.

## 8. Source references used

All links are relative to the cited revisions.

| Topic | Source |
|---|---|
| v0.15.0 `findLogEnd` | `src/storage/wal.zig` at `v0.15.0`, lines 419-460 |
| Patched tail repair | `native/patches/latticedb-v0.15.0-durable-recovery.patch`, `src/storage/wal.zig` hunk |
| v0.18.1 frame classification | `src/storage/wal.zig` at `ce4d672`, `classifyFrame`, lines 162-173 |
| v0.18.1 log-end scan | `src/storage/wal.zig` at `ce4d672`, `findLogEnd`, lines 563-606 |
| v0.18.1 frame iterator | `src/storage/wal.zig` at `ce4d672`, `loadNextFrame`, lines 1106-1132 |
| v0.18.1 header count before sync | `src/storage/wal.zig` at `ce4d672`, `flushCurrentFrame`, lines 766-794; `sync`, lines 797-808 |
| v0.18.1 record enum and header | `src/storage/wal.zig` at `ce4d672`, `WalRecordType`, lines 179-206; `WalRecordHeader`, lines 208-226 |
| v0.18.1 recovery switch | `src/storage/recovery.zig` at `ce4d672`, analysis switch line 306; redo switch line 442 |
| v0.15.0 recovery switch | `src/storage/recovery.zig` at `v0.15.0`, line 290 |
| Managed commit/rollback | `src/LatticeDbSharp/LatticeTransaction.cs`, `Commit` and `Rollback` |
| Managed scoped transaction | `src/LatticeDbSharp/LatticeDatabase.cs`, `ExecuteTransaction` |
| Managed ownership | `src/LatticeDbSharp/Interop/NativeHandles.cs` |
| Version guard | `src/LatticeDbSharp/LatticeNative.cs`, exact version equality |

## 9. Deliverable checksums

See `SHA256SUMS` in this directory for the exact hashes of the reviewed public documents and evidence files. The manifest itself is included in that file.

## 10. Limits and non-claims

- Reproduction is Windows x64 only. Linux/macOS published artifacts were not executed in this commission; the independent qualification exercised a Linux copy of the same source recipe.
- The baseline read-only result is a separate limitation, not the primary silent-loss mechanism.
- No physical power loss, OS crash, storage-device corruption, network filesystem, antivirus or backup agent was tested.
- The protocol-model counts are not native engine qualification.
- The published NuGet 0.3.0 archive was re-downloaded read-only for identity verification; its hash matches both the archival copy and the previously recorded published package hash. No NuGet package was published.
- No commit, push, branch, worktree, issue, pull request, package publication or consumer change was made.

## 11. Required owner review

The erratum and the claim narrowing in this checkpoint require owner approval before public documentation changes. Upstream U-1/U-2 require separate submission authorization. No production change is authorized by this manifest.
