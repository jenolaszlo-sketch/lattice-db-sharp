# BASELINE-QUALIFICATION-ERRATUM

**Erratum ID:** LATTICEDBSHARP-ERRATUM-01
**Applies to:** Published LatticeDbSharp 0.3.0 and its packaged patched LatticeDB v0.15.0 engine
**Date:** 27 November 2026
**Status:** Additive qualification erratum. Historical evidence is preserved, not rewritten.

## 1. Summary

The published LatticeDbSharp 0.3.0 Windows x64 native engine can return successful open with fewer acknowledged rows than the client committed when a final WAL frame is truncated, removed or hidden by a valid header undercount after acknowledgement. The same defect was confirmed in the independently qualified copy of the same source-and-patch recipe. A multi-frame acknowledged transaction can disappear entirely.

This erratum records the limitation. It does not claim that ordinary process-kill recovery is broken, and it does not invalidate the accepted 0.3.0 process-kill/hard-kill qualification. It narrows the interpretation of "durable" and "recovery" for the production baseline.

## 2. Exact baseline identities

### 2.1 Published package

| Item | Identity |
|---|---|
| Package | LatticeDbSharp 0.3.0, published NuGet archive |
| Archive SHA-256 | `714a712fcce6694e471cf3970bc1a7fb31f62735627f19f2afb86c8bc880bef0` (independently re-downloaded from the NuGet flat container on 27 November 2026; matches the archival copy used for reproduction) |
| Archive size | 5,974,974 bytes |
| nuspec repository commit | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` |
| Wrapper tree | `bbbbe1281ab3b4dafdb3b6ce1775d5c6f4007c2a` |
| Managed assembly | `lib/net8.0/LatticeDbSharp.dll`, 108,032 bytes, SHA-256 `8b25401736c3a1d80c50fd099cf65c3ed00976c9b313a82f4fa940f7fd4e4302` |

Published native members:

| RID | File | Size | SHA-256 |
|---|---|---:|---|
| win-x64 | `lattice.dll` | 2,580,992 | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` |
| linux-x64 | `liblattice.so` | 14,374,704 | `1a1d692ee3a60be9e72b0e11d25b373354a7564beb6c1d97fc41117f779f5c25` |
| osx-arm64 | `liblattice.dylib` | 2,173,424 | `93aaaa0baac3d26c15b3719450de8a3a4c71032bfd4eb8743d76e54d7695c267` |

The Windows member records 84 verified exports. It reports version `0.15.0` when loaded.

### 2.2 Native source recipe

| Item | Identity |
|---|---|
| Upstream base | LatticeDB v0.15.0, commit `9800159e22e200f2b6888c7c6be1810adb695506` |
| Zig toolchain | 0.16.0 |
| Patch set | `latticedb-v0.15.0-durable-recovery` |
| Patch manifest SHA-256 | `4aeb76b8be1a525a759ae6c2b40567acff2aa6b8731ecda3086cf27f9e018522` |
| Patch file SHA-256 | `19cfd8b7d092a03bec1311691f89169f350d40f4723028dc10c7a15a63349cd7` |
| Effective patched-source SHA-256 | `55d9ad7fd417592aa95e7c72d266f8a1717579e26b8996c834136ca094b99920` |
| Changed paths | `src/storage/database.zig`, `src/storage/wal.zig` |
| Archived public header | 36,070 bytes, SHA-256 `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e` |

The independent qualification campaign's baseline copy is 2,580,992 bytes with SHA-256 `edb4493c...`, which matches the published Windows member. Its Linux baseline copy is 14,374,704 bytes with SHA-256 `1a1d692e...`, which matches the published Linux member. The same source recipe and patch identity are recorded in both places. Native builds are not byte-reproducible across all environments; identity is established by the source recipe, patch hashes, effective-source hash and per-RID asset manifests.

### 2.3 Artifact to ignore

The repository's historical local pack at `artifacts/packages/LatticeDbSharp.0.3.0.nupkg` is 5,035,846 bytes, SHA-256 `22e8fd577a653c0bba1f2f6ec33e2438c20c6c29eedee4eec2994b8776771483`. Its Windows member is `52536ba5...` and records only 36 exports. It is not the published NuGet archive and must not be used as the production identity. Its behaviour matched the published harness in the reproduction, but that does not make it the production artifact.

## 3. Reproduction conditions

### 3.1 Environment

| Item | Value |
|---|---|
| OS | Microsoft Windows 11 Home Single Language, 10.0.26200, build 26200, 64-bit |
| Filesystem | NTFS |
| Python | 3.14.8, standard library `ctypes` |
| Native library | Exact published 0.3.0 `runtimes/win-x64/native/lattice.dll`, `edb4493c...` |
| Open options | `lattice_open_v4`, create, read-write (or read-only where stated), 16 MiB cache, 4096-byte pages, WAL enabled, locking enabled |
| Sync mode | `LATTICE_SYNC_MODE=full` for fixture creation |
| Fixture process | Fresh database; one transaction per row; each commit returned before the next; process killed at an idle boundary after the worker printed its receipt |
| Mutation | Applied only to a disposable copy after the receipt |
| Interface | Packaged native DLL called directly through its C ABI; the managed 0.3.0 wrapper opens the same native engine and does not add a recovery layer |

The fixture writer acknowledged rows `[[1,1],[2,2],[3,3]]` in three WAL v2 frames of 4,096 bytes each (16,384-byte WAL). A second fixture acknowledged `[[1,1],[2,2],[3,3],[4,4]]`; row 4 used a 12,000-byte payload and its transaction spanned multiple frames (12 frames total, 53,248 bytes).

### 3.2 Observed results

Three single-frame transactions:

| Case | Mode | Open | Rows | Input WAL SHA-256 | Output WAL SHA-256 |
|---|---|---|---:|---|---|
| Clean | read-write | 0 | 1, 2, 3 | `84ff66b8...` | `4d18c94f...` |
| Final frame cut in half | read-write | 0 | 1, 2 | `c94facc2...` | `4d18c94f...` |
| Final frame removed | read-write | 0 | 1, 2 | `dd96452c...` | `4d18c94f...` |
| Truncated at frame boundary | read-write | 0 | 1, 2 | `dd96452c...` | `4d18c94f...` |
| Header count lowered to 2 | read-write | 0 | 1, 2 | `e29c9c7e...` | `4d18c94f...` |
| Clean | read-only | 0 | none | `84ff66b8...` | `84ff66b8...` |
| Any damaged variant | read-only | 0 | none | unchanged | unchanged |

The damaged read-write WAL output hash is identical to the clean read-write output hash. The recovery path converged the damaged family to the same shortened state produced by a normal clean open. The evidence of the acknowledged final frame is gone from the file family.

Multi-frame acknowledged transaction:

| Case | Open | Rows returned |
|---|---:|---|
| Clean | 0 | 1, 2, 3, 4 |
| Final frame cut in half | 0 | 1, 2, 3 |
| Final frame removed | 0 | 1, 2, 3 |
| Header count lowered to 2 | 0 | 1, 2 |

Row 4 was acknowledged before mutation. Cutting or removing the final commit frame omitted the whole transaction. Lowering the header count omitted rows 3 and 4.

### 3.3 Controls

- An unmutated copy returned all acknowledged rows.
- The independent qualification copy with the same source recipe returned the same shortened sets.
- The local historical pack with a different build identity returned the same shortened sets.
- Read-only opens did not replay the WAL at all. A clean read-only open also returned no rows. This is a separate baseline behaviour, not the primary silent-loss mechanism, and it is recorded in the findings register.

## 4. Source analysis

The patch changes `findLogEnd` in `src/storage/wal.zig`. In the patched logic, a short read is accepted only for the final declared frame:

```zig
const n = self.file.read(offset, frame) catch return WalError.IoError;
if (n != self.frame_size) {
    if (frame_num + 1 != self.header.frame_count) {
        return WalError.CorruptedFrame;
    }

    // A hard kill can leave only the physically incomplete final
    // declared frame on disk. Remove it before publishing the
    // repaired frame count so appends cannot retain a hole.
    self.file.truncate(offset) catch return WalError.IoError;
    self.header.frame_count = frame_num;
    self.writeHeader() catch return WalError.IoError;
    self.file.sync() catch return WalError.IoError;
    break;
}
```

A physically short or absent final declared frame is therefore treated as a torn unacknowledged tail and removed. The same bytes are produced by removing or truncating a frame after its transaction was acknowledged and synced. The format has no persistent post-sync statement that distinguishes the two histories.

The header-undercount case is simpler. `findLogEnd` loops only while `frame_num < self.header.frame_count`. A valid header that claims two frames stops validation at frame 2. Extra complete frames are outside the claimed boundary and are discarded as stale. The header checksum proves the header agrees with itself, not that the claimed count reflects the newest durable transaction.

The patch does validate `header.frame_number == frame_num` and rejects complete-frame checksum failures and malformed record extents. It does not validate `prev_frame_lsn` and does not establish a positive newest-durable boundary. These are separate defects recorded under U-1 and the durable-boundary analysis.

## 5. Existing qualification scope

The accepted 0.3.0 qualification covered:

- close/reopen persistence;
- process kill and hard-kill recovery, including a bounded repair-or-refusal tail case;
- locking and single-writer behaviour;
- repeated create/query/dispose lifecycles;
- ownership and cleanup;
- retrieval and hash embeddings.

It explicitly did **not** qualify:

- physical power loss or OS crash;
- storage-device corruption, external truncation, filesystem recovery, backup agents or antivirus interference;
- post-acknowledgement persistent-storage alteration;
- a positive newest-durable-boundary proof.

The recovery contract that states R1 ("no silent loss of an acknowledged durable transaction") was proposed for LatticeDbSharp 1.0.0. It was not an accepted 0.3.0 release guarantee.

## 6. Guarantee assessment

| Claim | Assessment |
|---|---|
| 0.3.0 process-kill/hard-kill recovery | **Not contradicted.** The reproduced fault removes or alters already-persisted bytes after acknowledgement; it is not a process kill with intact storage. |
| 0.3.0 close/reopen persistence | **Not contradicted** for an intact file family. |
| 0.3.0 "committed data survives restart" as a general statement | **Overstated if read without a storage-damage exclusion.** A restart after post-ack storage alteration can return success with fewer rows. |
| Proposed R1 no-silent-loss contract | **Contradicted** by the production baseline under this failure model. |
| "Durable" / "durable first preview" / "durable-recovery patch" wording | **Needs qualification.** Accurate for process-kill intent; not a proof of post-acknowledgement storage integrity. |
| Complete-frame corruption refusal (v2) | **Retained.** Complete final/middle checksum, invalid frame number and malformed record cases are refused with `-3`. |
| Unrelated retrieval, ownership, locking, ABI and packaging results | **Not invalidated.** They were not tested under this fault and are not contradicted by it. |

This is a material finding because a consumer could treat a successful open as proof that every acknowledged transaction survived. That inference is unsafe for the production baseline when the storage family may have been altered.

## 7. Ordinary crash recovery versus post-acknowledgement storage corruption

| Scenario | What survives | Does the baseline lose acknowledged data? |
|---|---|---|
| Process killed during an uncommitted write | OS keeps written bytes; final frame may be short or absent; no commit acknowledgement for that transaction | No acknowledged transaction is lost. The patch trims the unacknowledged tail. |
| Process killed after a commit returns with `sync=full` | Commit record and frame should survive process death | No loss in the qualified process-kill model. |
| External truncation/removal of a synced final frame | Same short/absent physical signature as a torn tail | **Yes. Successful open with the acknowledged transaction absent.** |
| Valid header rewritten with a lower frame count | Complete acknowledged frames remain but are outside the claimed count | **Yes. Rows above the count are discarded.** |
| Complete final frame with damaged checksum | Frame bytes are present but invalid | Refused with `-3` for the v2 baseline. |
| Storage device returns stale or missing sectors without a crash | Unknown; not qualified | Not established. Must not be assumed safe. |

The patch's repair rule is appropriate for the first row in the table. It is unsound for the third and fourth rows because the physical evidence is indistinguishable. A fail-closed policy could refuse those states but would also reject legitimate torn tails; the current format cannot provide both safety and availability without new durable-boundary metadata.

## 8. Implications for consumers

1. A successful open of a 0.3.0 database after a storage incident is not proof that the complete acknowledged history survived.
2. Preserve the entire file family (database, `-wal`, `-journal`, sidecars) before any writable open. A writable open mutates the family and can destroy the only evidence of the missing transaction.
3. Maintain an independent backup or business ledger if post-acknowledgement storage integrity matters. The wrapper cannot reconstruct a transaction that is no longer present.
4. Do not use the local `artifacts/packages` archive as the production identity. Use the published NuGet archive hash and member hashes in this erratum.
5. Read-only mode is not a recovery audit path in the production baseline: it does not replay pending WAL and can return no rows after a clean crash. Plan any inspection around the exact documented behaviour, not an assumed read-only recovery.
6. Migration, restore and verified import need an independent cutoff or accepted starting state. An old-engine open or a clean-looking family does not establish the high-water mark.
7. If the stronger R1 contract is required, the current baseline is not sufficient. Choose an explicit strategic option and obtain owner approval before changing the contract.

## 9. What this erratum does not claim

- It does not claim physical power-loss or OS-crash qualification.
- It does not claim the published Linux or macOS artifacts were executed in this reproduction. The Linux qualification copy and the shared source rule showed the same defect; macOS remains unexecuted.
- It does not claim the native engine can reconstruct data removed from persistent storage.
- It does not claim every 0.3.0 consumer has lost data. It establishes a failure mode that a consumer must consider.
- It does not modify or re-date any historical qualification record.

## 10. Additive actions

| Action | Status |
|---|---|
| Record this erratum | Complete (this document). |
| Preserve original qualification and evidence | Complete; no historical file changed. |
| Add a reproduction test that documents the limitation | Recommended in the managed roadmap; not implemented. |
| Correct public wording about durability and recovery scope | Recommended; requires a separate documentation change. |
| Replace native artifacts or republish 0.3.0 | Not authorized and not performed. |
| Change the release contract | Requires explicit owner approval. |

## 11. Reproduction receipt

Files under `evidence/`:

- `baseline-reproduction.json` - three-row fixture, read-write and read-only.
- `baseline-multiframe-reproduction.json` - four-row multi-frame transaction.
- `repro_baseline.py`, `repro_multiframe.py` - scripts used.

The scripts use an external independent qualification harness for fixture creation, mutation and isolated observation. The harness is not redistributed in this repository; set `LATTICE_QUALIFICATION_HARNESS` to its directory. The exact subject hash is checked in the receipt. Hashes and commands are recorded in [EVIDENCE-MANIFEST.md](EVIDENCE-MANIFEST.md).
