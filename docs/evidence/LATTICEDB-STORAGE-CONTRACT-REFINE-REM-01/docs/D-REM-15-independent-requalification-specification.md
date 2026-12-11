# D-REM-15 â€” Independent requalification specification

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-15
**Basis:** D-REM-11, D-REM-13, commission Â§12.

## 1. Oracles (independent of implementation)

| Oracle | Construction | Proves |
|---|---|---|
| **O-LEDGER** | Serialized client ledger of issued transactions and returned outcomes | Acknowledged frontier |
| **O-REPLAY** | Independent replayer of frames `[0,B]` onto reference B+Tree | Final logical state across all access paths |
| **O-BOUNDARY** | Independent parser of evidence file + WAL header (separate codebase) | Expected boundary B for each trace |
| **O-MUTATION** | Whole-family snapshot before/after (bytes + membership + mtimes + metadata) | Refusal-before-mutation (O-3/INV-5) |
| **O-GENERATION** | Independent tracker of generation transitions and evidence carry-forward | Checkpoint/migration correctness |

## 2. Test classes (fixed, declared corpora)

| Id | Class | Content |
|---|---|---|
| Q-R1 | R1 fault matrix | Every E-NEW-A trace Ã— evidence states (present/absent/torn) Ã— {rw, ro} â€” expect complete history or typed refusal |
| Q-B1 | Boundary oracle | O-BOUNDARY's B equals engine's verdict boundary on every trace |
| Q-M1 | Refusal-before-mutation | O-MUTATION snapshot identical after every REFUSED open |
| Q-RO1 | Read-only admission | Read-only open never mutates; verdict fields independent |
| Q-ACK1 | Tri-state acknowledgement | Crash points between barriers â†’ DURABLE_SUCCESS / KNOWN_FAILURE / UNKNOWN |
| Q-CK1 | Crash during recovery/checkpoint | Enumerate crash points in generation switch/migration; re-entrancy |
| Q-WAL | WAL/journal corruption | Per-frame CRC, chain, unknown type (-22), torn frames, reorder/dup/removal |
| Q-FAM | Partial family replacement | Restore each member alone / all-but-one / stale gens â†’ refusal or complete |
| Q-LEG1 | Legacy admission | v2/v3: read-only + CANNOT-CERTIFY; v3 engine on v4 â†’ -24; migration LEGACY-UNCERTIFIED |
| Q-GEN1 | Generation carry-forward | Checkpoint carries full evidence chain; recovery idempotent |
| Q-DEV | Device-level fault injection | Validates E1â€“E3 (never run on this estate â€” SC-014) |
| Q-N1 | Negative controls | Deliberately broken oracles MUST make Q-R1 fail |

## 3. Evidence required for R1 independent of production recovery

R1 is demonstrated when, for the Q-R1 matrix: O-LEDGER (client-side, written
before the engine runs) is compared against O-REPLAY's output over the family
after the trace â€” using **neither** the production recovery code nor its
verdicts. The production engine's own open is a separate assertion (Q-B1) that
it agrees with the oracle.

## 4. Budget discipline

All qualification is design-stage: byte-level fault injection on copies,
bounded corpora, declared stop conditions. No implementation feasibility
testing.

## 5. Stopping conditions

- Any admitted counterexample reproduced in production â†’ STOP, design revision
- Negative control passes (fails to detect defect) â†’ STOP, framework unsound
- Q-DEV not run â†’ power-loss claims remain environmental only