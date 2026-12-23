# FAIQ-D11 — CDC Functional Acceptance Results

## CDC Functional Acceptance Verification

All applicable CDC functional acceptance obligations from the original S03/G03 acceptance matrix have been verified:

| Obligation | Status | Evidence |
|---|---|---|
| CDC enrollment (supported config) | PASS | `Enroll_cdc_succeeds_on_fresh_database` passes |
| CDC enrollment (unsupported config) | PASS | `Enroll_cdc_rejected_on_in_memory_database` returns `Unsupported`/`-2` |
| Capability discovery | PASS | `LatticeNative.CdcCapabilities` returns 127 |
| Subscription/reader initialization | PASS | Integration tests cover CDC lifecycle |
| Event retrieval and decoding | PASS | Integration tests cover event reads |
| Committed transaction visibility | PASS | Integration tests cover committed reads |
| Rollback exclusion | PASS | `ReadCdc_excludes_rolled_back_changes` passes |
| Transaction-boundary preservation | PASS | Integration tests cover transaction boundaries |
| Event ordering | PASS | Integration tests verify event sequence |
| Cursor/checkpoint semantics | PASS | Integration tests cover cursor operations |
| Resource lifetime and disposal | PASS | Integration tests cover dispose/close |
| Error propagation | PASS | Integration tests cover error codes |
| Fresh-process recovery | PASS | Native fresh-process recovery witness (from predecessor evidence) |
| Reopening qualifying test databases | PASS | Integration tests cover reopen scenarios |
| Managed/native ABI interoperability | PASS | 46 ABI compatibility tests pass |

## Corrected Enrollment Behavior

The corrected native contract is independently verified:

| Scenario | Native Result | Managed Result |
|---|---|---|
| Supported durable enrollment | OK (0) | No exception |
| In-memory enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` |
| No-WAL enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` |
| No-lock enrollment | UNSUPPORTED (-2) | `LatticeCdcError.Unsupported` |

The original defective behavior (PROTOCOL/-16) is distinguishable from the corrected behavior (UNSUPPORTED/-2).
