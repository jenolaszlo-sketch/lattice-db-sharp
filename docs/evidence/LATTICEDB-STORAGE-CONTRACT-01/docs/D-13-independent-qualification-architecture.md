# D-13 â€” Independent qualification architecture

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-13
**Principle (commission Â§7):** the evidence for R1 MUST be produced
independently of the production recovery implementation â€” no production code
generates its own expected results.

## 1. Oracles (independent of the engine under test)

| Oracle | Construction | Proves |
|---|---|---|
| **O-LEDGER** | serialized client ledger of issued transactions and returned outcomes (admitted draft S-01/S-02); the test harness writes it before invoking the engine | the acknowledged frontier |
| **O-REPLAY** | independent replayer of frames `[0, B]` onto a reference B+Tree implementation | final logical state across all access paths |
| **O-BOUNDARY** | independent parser of `P-wal.evidence` + WAL header (separate codebase from the engine) | the expected boundary B for each trace |
| **O-MUTATION** | whole-family snapshot before/after (bytes + membership + mtimes + metadata) | refusal-before-mutation (O-3/INV-5) |

## 2. Test classes (each with a fixed, declared corpus)

| Id | Class | Content |
|---|---|---|
| Q-R1 | R1 fault matrix | every E-NEW-A trace (`intact`, `half`, `frame`, `count`, `absent`, `checksum`) Ã— {evidence present/absent/torn} Ã— {rw, ro} â€” expect complete history or typed refusal, never silent loss; assert against O-LEDGER |
| Q-B1 | boundary oracle | O-BOUNDARY's B must equal the engine's verdict boundary on every trace |
| Q-M1 | refusal-before-mutation | O-MUTATION snapshot identical after every REFUSED open (bytes, membership, mtimes, metadata â€” S-05) |
| Q-RO1 | read-only admission | read-only open never mutates; verdict fields all present and independent (O-8) |
| Q-ACK1 | tri-state acknowledgement | crash points between D-09 Â§1 steps 3/5/6 â†’ DURABLE_SUCCESS / KNOWN_FAILURE / UNKNOWN exactly as contracted; no "rolled back" claims (SC-020â€¦SC-022) |
| Q-CK1 | crash during recovery / checkpoint / compaction | enumerate crash points in D-08 T6/T7 and the generation switch; every interruption â†’ complete recovery, typed refusal, or "completeness cannot be established"; re-entrancy (interrupt-and-repeat, S-02) |
| Q-WAL | WAL/journal corruption | per-frame CRC, cumulative chain, unknown record type (must be `-22`, not a crash â€” AR-09/SC-003), torn frames, reorder/dup/removal of middle frames (SC-009/U-1), journal damage (AR-08) |
| Q-FAM | partial storage-family replacement | restore each member alone / all-but-one / stale-generation leftovers â†’ refusal or complete; never shorter-as-success (FC-3) |
| Q-LEG1 | legacy admission | v2/v3 families: read-only + `CANNOT-CERTIFY`; v3 engine on v4 â†’ `-24`; migration re-entrancy (SC-012 legitimate-state corpus fixed before judging) |
| Q-DEV | device-level fault injection (power loss, cache flush ordering) | validates E1â€“E3; **never yet run on this estate (SC-014)**; until run, all power-loss claims stay environmental |
| Q-N1 | negative controls | deliberately broken oracles (e.g., O-BOUNDARY off-by-one) MUST make Q-R1 fail â€” proving the tests can fail |
| Q-REP | recovery repetition | repeated interrupted recovery converges (S-02) |
| Q-C1 | upstream review gate | the design diff is reviewed upstream before any implementation (disposition A) |

## 3. Evidence required for R1 independent of production recovery

R1 is demonstrated when, for the Q-R1 matrix: O-LEDGER (client-side,
written before the engine runs) is compared against O-REPLAY's output over
the family after the trace â€” using **neither** the production recovery code
nor its verdicts. The production engine's own open is a separate assertion
(Q-B1) that it agrees with the oracle.

## 4. Budget discipline

All qualification here is design-stage: byte-level fault injection on copies
only, bounded corpora, declared stop conditions (see ledger L-005/L-006 for the
one analytical experiment executed under this commission, E-CTR-01). No
implementation feasibility testing was performed or is authorized.
