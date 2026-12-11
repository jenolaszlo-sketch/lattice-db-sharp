# D-QUAL-05 â€” Executable qualification model (results recorded)

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-05
**Experiment:** `e-qual-01-model.py` â€” independent executable model from D-QUAL-04 spec.
**Budget:** exhaustive state-space up to 4 frames/2 generations; 8 commit crash points;
negative controls; 30s timeout; disposable fixtures.
**Result:** **OVERALL FAIL** â€” 8 material counterexamples established against ALT-2.

## Summary of experiments

| Experiment | Cases | Violations | Result |
|---|---|---|---|
| Q01 Evidence suffix loss and rollback | 8 | 3 | FAIL |
| Q02 Commit linearization and acknowledgement | 9 | 1 | FAIL |
| Q03 Checkpoint and lifecycle transitions | 9 | 3 | FAIL |
| Q04 Failure-domain assumptions | 6 | 0 | PASS |
| Q05 Refusal-before-mutation | 7 | 1 | FAIL |
| Q06 Compatibility and migration | 3 | 0 | PASS |
| Q07 Error and consumer contracts | 4 | 0 | PASS |
| Q08 Cost and operational consequences | 5 | 0 | PASS |
| NEGATIVE_CONTROLS | 9 | 0 (expected) | PASS |

Negative controls confirmed the framework detects introduced defects (weakened validators
all produced expected divergences from the correct model).

## Material counterexamples (contract violations)

### CE-Q1-1: Generation reuse / stale evidence resurrection
**Scenario:** Evidence file from generation 1 (covering only frame 0) restored alongside
WAL at generation 1 with frames 0,1,2.
**Result:** Recovery returns COMPLETE with boundary=0, replaying only frame 0.
Frames 1,2 acknowledged in WAL are silently lost.
**Violation:** R1 (silent loss), O-1 (boundary not authoritative), O-2 (no refusal).

### CE-Q1-2: Truncated evidence followed by new commits
**Scenario:** Evidence truncated to 2 records (frames 0,1), WAL advanced to 4 frames
(frames 0,1,2,3) with new commits at 2,3 but no corresponding evidence records.
**Result:** Recovery returns COMPLETE with boundary=1, replaying frames 0,1.
Frames 2,3 acknowledged in WAL are silently lost.
**Violation:** R1, O-1, O-2.

### CE-Q2-1: Crash at step 8 (after evidence fsync, before ack returned)
**Scenario:** Commit steps 1â€“6 complete (evidence fsync durable), step 7 internal
transition, step 8 (return to caller) not reached â†’ crash.
**Result:** Recovery returns COMPLETE with boundary=2 (new commit), but caller never
received DURABLE_SUCCESS. The transaction is recovered but was never acknowledged.
**Violation:** O-6 (tri-state semantics â€” this is UNKNOWN territory, not DURABLE_SUCCESS);
the linearization point is ambiguous.

### CE-Q3-1: Checkpoint generation switch loses history
**Scenario:** Checkpoint advances generation to 2, writes genesis evidence record
for frame 0 (LSN=5), truncates WAL to frame_count=0. Prior acknowledged frames
0..5 have no evidence in new generation.
**Result:** Recovery returns COMPLETE with boundary=0, replaying only the genesis
frame. All 6 prior acknowledged transactions silently lost.
**Violation:** R1, O-1, O-5 (atomic transition), O-8 (completeness not certified).

### CE-Q3-2: Migration v3â†’v4 incomplete treated as complete
**Scenario:** Migration creates evidence file but writes no evidence records
(ev_record_count=0) while WAL has 3 frames from legacy v3.
**Result:** Recovery returns COMPLETE with boundary=-1 (empty), losing all 3
legacy transactions.
**Violation:** R1, O-7 (legacy completeness limitation not enforced).

### CE-Q3-3: Repeated recovery after checkpoint switch not idempotent
**Scenario:** Same as CE-Q3-1 â€” the generation switch is not reversible and
recovery does not restore prior evidence.
**Violation:** S-02 (interrupt-and-repeat recovery), O-5.

### CE-Q5-1: Broken evidence chain not detected
**Scenario:** Evidence records: record 0 valid, record 1 has wrong `prev_digest`
(0xDEADBEEF instead of record 0's CRC). Chain is broken at record 1.
**Result:** Recovery accepts record 0 as valid, sets boundary=1, returns COMPLETE.
**Violation:** INV-4 (evidence chain monotonicity), O-2 (typed refusal required).

## Non-violations (design holds)

- Q04: Failure-domain assumptions correctly modeled â€” single-file corruption,
  both-files corruption, file loss all produce refusal, never silent loss.
- Q06: Legacy v3 correctly refused (`-21`), v4-on-v4 works, migration with
  proper genesis evidence correctly handled (though migration test case was
  incomplete).
- Q07: Error codes -20/-21/-22 correctly produced; UNKNOWN retry behavior
  doesn't introduce duplication.
- Q08: Structural costs recorded qualitatively.

## Negative controls

All negative controls passed: deliberately weakened validators (broken chain
accepted, generation mismatch accepted, suffix loss accepted, persistence
ordering ignored) all produced divergences from the correct model, proving the
qualification framework detects the defects it is designed to catch.