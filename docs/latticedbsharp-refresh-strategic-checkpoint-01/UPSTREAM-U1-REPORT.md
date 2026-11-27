# UPSTREAM-U1-REPORT

**Working title:** Missing, duplicated or reordered WAL frames are accepted after checksum validation
**Upstream subject:** LatticeDB v0.18.1, commit `ce4d672ed3996931f2bd00c36238203502a7360c`
**Report status:** Prepared independently. Not submitted. No issue, pull request or public comment was created.
**Related baseline:** Patched v0.15.0 is weaker in one respect (it does not validate `prev_frame_lsn`) and stronger in another (it refuses the removed-middle v2 case). The v0.18.1 behaviour below is the current upstream contract defect.

## 1. Summary

A v3 WAL with three acknowledged commits can lose, duplicate or reorder a middle frame and still open successfully with a successful subset of rows or with structurally invalid order. The engine validates each frame's checksum and data size but does not validate:

- `frame_number == slot index`;
- `prev_frame_lsn` matches the previous frame's last LSN;
- consecutive record LSNs;
- absence of duplicate or out-of-order frames.

A removed or duplicated middle frame shifts later frames into earlier slots. Each shifted frame's own checksum still verifies, so recovery accepts it, and a later slot reads invalid and is treated as a tail. The acknowledged transaction in the missing frame disappears.

## 2. Exact artifacts

| Build | Size | SHA-256 |
|---|---:|---|
| Official v0.18.1 Windows x64 release DLL | 3,546,624 | `6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0` |
| Compiled v0.18.1 from `ce4d672` | 3,740,672 | `d1c6a636f91e20e24db7d8bb3283d7c040ba69d4aa86d05c23526a535533dff7` |
| Patched v0.15.0 Windows x64 baseline | 2,580,992 | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` |

Environment: Windows 11 Home 26200, x64, NTFS, Python 3.14.8 `ctypes`, `LATTICE_SYNC_MODE=full`, one writer process.

## 3. Minimal reproduction

1. Create a fresh file database with `lattice_open_v4` (WAL enabled, 4096-byte frames).
2. Commit three transactions, one node each, with `LATTICE_SYNC_MODE=full`. Each commit returns before the next begins. The acknowledged state is rows `[[1,1],[2,2],[3,3]]`.
3. Kill the writer at an idle boundary. The WAL is version 3, three frames, 16,384 bytes.
4. On a disposable copy, apply one mutation:
   - **remove middle:** delete frame 1 at offset `4096 + 4096` to `4096 + 2*4096`;
   - **duplicate:** overwrite frame 1 with a copy of frame 0;
   - **reorder:** swap frames 0 and 1;
   - **invalid frame number:** write `99` at frame 1's `frame_number` offset and recompute the frame checksum;
   - **invalid previous LSN:** write `999999` at frame 1's `prev_frame_lsn` offset and recompute the frame checksum.
5. Reopen the copy with the exact v0.18.1 DLL.

Mutation offsets follow the v3 frame layout: frame header is 32 bytes at offset `4096 + slot*4096`; `frame_number` is at `+0` (u64), `record_count` at `+8` (u16), `data_size` at `+10` (u16), `prev_frame_lsn` at `+16` (u64), checksum at `+24` (u32). Recompute the v3 frame checksum over bytes `[0..24]`, `[28..32]` and the record data.

## 4. Observed results

Exact v0.18.1 release DLL:

| Mutation | Open | Rows returned | Contract |
|---|---:|---|---|
| None | 0 | 1, 2, 3 | Pass |
| Removed middle frame | 0 | **1, 3** | **Fail: acknowledged row 2 omitted** |
| Duplicate frame 0 over frame 1 | 0 | **1, 3** | **Fail: acknowledged row 2 omitted** |
| Swapped frames 0 and 1 | 0 | 1, 2, 3 | **Fail: invalid order accepted** |
| Frame number changed to 99 | 0 | 1, 2, 3 | **Fail: invalid identity accepted** |
| `prev_frame_lsn` changed to 999999 | 0 | 1, 2, 3 | **Fail: broken chain accepted** |
| Final frame checksum damaged | 0 | **1, 2** | Separate final-boundary defect; see U-3. |

The compiled source build produced the same row sets. The application received `open 0` in every case; there was no corruption error and no warning.

The patched v0.15.0 baseline, tested separately with a v2 fixture:

| Mutation | Open | Rows | Note |
|---|---:|---|---|
| Removed middle frame | **-3** | none | Baseline refuses this case. |
| `prev_frame_lsn` changed | 0 | 1, 2, 3 | Baseline also does not validate the chain. |

This report is therefore against current upstream v0.18.1. The baseline's partial refusal is not a substitute for the missing upstream validation.

## 5. Source analysis

Source links at the exact revision: [`classifyFrame`](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/wal.zig#L162), [`findLogEnd`](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/wal.zig#L563), [`loadNextFrame`](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/wal.zig#L1106). The archived baseline patch is `native/patches/latticedb-v0.15.0-durable-recovery.patch` in the LatticeDbSharp repository.

### 5.1 Frame classification checks only checksum and size

`src/storage/wal.zig` at v0.18.1, `classifyFrame` (lines 162-173):

```zig
pub fn classifyFrame(frame: []const u8) FrameKind {
    if (frame.len < @sizeOf(WalFrameHeader)) return .invalid;
    const header = std.mem.bytesAsValue(WalFrameHeader, frame[0..@sizeOf(WalFrameHeader)]);
    if (header.record_count == 0 or header.data_size == 0) return .invalid;
    if (header.data_size > frame.len - @sizeOf(WalFrameHeader)) return .invalid;
    const data = frame[@sizeOf(WalFrameHeader)..][0..header.data_size];
    if (header.checksum == frameChecksum(frame[0..@sizeOf(WalFrameHeader)], data)) return .current;
    if (header.checksum == calculateChecksum(data)) return .legacy;
    return .invalid;
}
```

No `frame_number`, `prev_frame_lsn` or record-LSN continuity check occurs here.

### 5.2 `findLogEnd` reads by slot and never compares identity

`findLogEnd` (lines 563-606) calls `readFrameKind(frame_num, frame)`. That helper (lines 608-613) reads at `WAL_HEADER_SIZE + frame_num * self.frame_size` and returns `.invalid` on a short read. A shifted frame in an earlier slot is a complete, checksum-valid frame, so it is accepted. `maxLsnOf` scans its records but does not compare the frame's declared identity with the slot.

A removed middle frame leaves slots 0 and 1 populated with frames 0 and 2; slot 2 is short/invalid. The log is cut at the first bad frame, and recovery replays the surviving prefix. The missing row is not detected.

### 5.3 The iterator also ignores identity

`WalIterator.loadNextFrame` (lines 1106-1132) advances by `current_frame` and checks `data_size` and `classifyFrame`, but not `frame_header.frame_number` or `prev_frame_lsn`. Even if `findLogEnd` were tightened, the iterator would need the same validation.

## 6. Expected behaviour

A WAL with a missing, duplicated, reordered or identity-invalid middle frame must not produce a successful open with an acknowledged transaction missing. Acceptable behaviours:

1. refuse the open with a structured corruption error and preserve the file family; or
2. prove that the missing/misordered frame was never acknowledged, which the current format cannot do for a synced frame.

Silently returning a subset or accepting invalid order is not acceptable.

## 7. Suggested remediation

Before recovery:

- require `frame_number == slot index`;
- require `prev_frame_lsn == previous frame's last LSN` (with a defined rule for the first frame);
- require consecutive record LSNs within and across frames;
- reject duplicate frame numbers and out-of-order slots;
- apply the same checks in `findLogEnd` and `WalIterator.loadNextFrame`;
- add regression tests for removed, duplicated, reordered, invalid-number and invalid-prev-LSN middle frames.

No on-disk format change is required for these checks. The strict candidate's `wal.validateStrict` already implements the equivalent checks and refuses all 78 complete-frame cases in independent qualification.

## 8. Why this is an upstream contract issue

The engine advertises crash-safe committed data. A successful open after removing an acknowledged middle frame returns a shorter committed set. That is not compatible with the advertised contract. The fix is cheap, local and does not require a new format version. It is separate from the harder final-boundary question, which needs durable metadata or an explicit fail-closed policy.

## 9. Evidence and limits

- Windows x64 only; Linux behaviour was not re-executed for this report, though the same source path is platform-independent.
- The mutation is deterministic byte alteration of a disposable copy, not physical power loss.
- No upstream maintainer has reviewed, accepted or reproduced this report.
- The report does not claim the strict candidate is production-ready; it only demonstrates the missing validation and a possible fix.

Evidence files: `evidence/upstream-u1-release.json`, `evidence/upstream-u1-source-build.json`.

## 10. Submission status

**Not submitted.** No issue or pull request was opened. Publication requires separate owner authorization.
