# UPSTREAM-U2-REPORT

**Working title:** Unknown WAL record type terminates the native process
**Upstream subject:** LatticeDB v0.18.1, commit `ce4d672ed3996931f2bd00c36238203502a7360c`
**Also observed in:** Patched LatticeDB v0.15.0 base `9800159e22e200f2b6888c7c6be1810adb695506` with the LatticeDbSharp durable-recovery patch
**Report status:** Prepared independently. Not submitted. No issue, pull request or public comment was created.

## 1. Summary

A WAL record whose `record_type` byte is set to `0xFF` and whose frame checksum is recomputed is accepted by frame classification, then reaches an exhaustive Zig enum switch during recovery. The invalid enum value is not validated first. In `ReleaseFast` the invalid switch leads to a native process termination instead of a structured corruption error.

This is a native hardening defect. A malformed log must not terminate the host process. It affects both the current upstream release and the production baseline, so it is not only a v0.18.1 regression.

## 2. Exact artifacts

| Build | Size | SHA-256 | Observed result |
|---|---:|---|---|
| Official v0.18.1 Windows x64 release DLL | 3,546,624 | `6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0` | Process exit `0xc000001d` |
| Compiled v0.18.1 from `ce4d672` | 3,740,672 | `d1c6a636f91e20e24db7d8bb3283d7c040ba69d4aa86d05c23526a535533dff7` | Process exit `0xc0000005` |
| Patched v0.15.0 Windows x64 baseline, v2 WAL | 2,580,992 | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` | Process exit `0xc0000005` |

Environment: Windows 11 Home 26200, x64, NTFS, Python 3.14.8 `ctypes`, `LATTICE_SYNC_MODE=full`. Each open ran in an isolated child process so the crash could be captured without losing the harness.

## 3. Minimal reproduction

1. Create a fresh database with three acknowledged transactions and a WAL. For v0.18.1 use any WAL v3 fixture; for the baseline use the v2 fixture.
2. On a disposable copy, locate the first record header in the final frame. The frame header is 32 bytes at `WAL_HEADER_SIZE + (frame_count - 1) * frame_size`; the first record starts 32 bytes later. Set its `record_type` byte (`record + 0`) to `0xFF`.
3. Recompute the frame checksum so the frame still verifies:
   - v3: CRC32C over frame header bytes `[0..24]`, `[28..32]` and the record data;
   - v2: CRC32C over the record data only.
4. Reopen the copy in a child process with the native DLL.

A minimal v3 pseudo-recipe:

```python
last = 4096 + (frame_count - 1) * frame_size
wal[last + 32] = 0xFF          # first record's record_type
frame_checksum(wal, last, version=3, frame_size=4096)
```

The frame checksum now matches the modified bytes. `classifyFrame` returns `.current`; recovery then switches on the invalid enum.

## 4. Observed results

| Build | Result |
|---|---|
| v0.18.1 official release | Child process exit `0xc000001d`; no rows, no file mutation, no diagnostic |
| v0.18.1 source build | Child process exit `0xc0000005` |
| Patched v0.15.0 baseline | Child process exit `0xc0000005` |
| Clean control on each build | Open 0; expected rows; no crash |

The file family was byte-preserved in the crash cases because the process died before recovery could mutate it. That preservation is incidental, not a designed refusal.

## 5. Source analysis

Source links at the exact revision: [`WalRecordType`](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/wal.zig#L179), [`classifyFrame`](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/wal.zig#L162), [recovery analysis switch](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/recovery.zig#L306), [recovery redo switch](https://github.com/jeffhajewski/latticedb/blob/ce4d672ed3996931f2bd00c36238203502a7360c/src/storage/recovery.zig#L442). The baseline patch and v0.15.0 recovery switch are in the LatticeDbSharp repository and LatticeDB v0.15.0 source respectively.

### 5.1 Record type is an enum cast from untrusted bytes

`src/storage/wal.zig` at v0.18.1 defines:

```zig
pub const WalRecordType = enum(u8) {
    txn_begin = 0x01,
    txn_commit = 0x02,
    txn_abort = 0x03,
    insert = 0x10,
    update = 0x11,
    delete = 0x12,
    page_write = 0x20,
    checkpoint_begin = 0x30,
    checkpoint_end = 0x31,
    savepoint = 0x40,
    savepoint_rollback = 0x41,
    clr = 0x50,
    large_fragment = 0x60,
};
```

`WalRecordHeader.record_type` is that enum. `std.mem.bytesAsValue` reinterprets frame bytes as the header without validating the enum. `0xFF` is not a member.

### 5.2 Frame classification does not inspect record types

`classifyFrame` (lines 162-173) checks `record_count`, `data_size` and the checksum. It does not iterate records or validate their types. A frame with an invalid record type and a correct checksum is `.current`.

### 5.3 Recovery switches on the invalid enum

`src/storage/recovery.zig` at v0.18.1, analysis switch at line 306:

```zig
switch (record.header.record_type) {
    .txn_begin => { ... },
    .txn_commit => { ... },
    .txn_abort => { ... },
    .insert, .update, .delete, .page_write => { ... },
    .checkpoint_begin, .checkpoint_end => { ... },
    .savepoint, .savepoint_rollback => { ... },
    ...
}
```

The redo switch at line 442 also assumes a valid enum. Zig enum switches are exhaustive over declared values; an invalid value is undefined behaviour. In `ReleaseFast` the generated jump table can send control to an invalid target, producing the observed access violations. The patched v0.15.0 recovery switch at line 290 has the same structure.

This is not a normal error path. It is malformed input reaching an unchecked enum.

## 6. Expected behaviour

A WAL record with an unknown type must produce a structured corruption error that identifies the frame and record position, and must not terminate the host process. The file family should be preserved unless a deliberate, documented repair is authorized. A crash is not an acceptable corruption report.

## 7. Suggested remediation

Before any switch on `record_type`:

1. validate the raw byte with `std.enums.fromInt(WalRecordType, raw)` or an explicit range/set check;
2. reject `large_fragment` when it appears as a logical record type in a context that does not expect it;
3. return `RecoveryError.InvalidRecord` (or a dedicated corruption error) with frame number, record offset and raw type;
4. apply the same validation in every recovery/iterator path that parses records;
5. add a unit test and a fuzz seed with a valid checksum and an invalid record type.

The strict candidate's validator already refuses this case with native `-3` and preserves the file family, but the production fix belongs upstream.

## 8. Scope and limits

- Windows x64 only; the source path is platform-independent, but Linux/macOS execution was not repeated for this report.
- The reproducer is deterministic byte mutation, not physical media corruption.
- The report does not claim the malformed record could arise from a legitimate crash; it is a hardening defect against malformed persistent input.
- No upstream maintainer has reviewed or accepted the report.

Evidence files: `evidence/upstream-u2-baseline.json`, plus the U-1 receipts for the v0.18.1 release/source crash rows.

## 9. Submission status

**Not submitted.** No issue or pull request was opened. Publication requires separate owner authorization.
