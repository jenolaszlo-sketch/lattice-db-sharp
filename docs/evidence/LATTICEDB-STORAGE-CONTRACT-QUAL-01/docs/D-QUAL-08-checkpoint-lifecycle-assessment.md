# D-QUAL-08 â€” Checkpoint and lifecycle assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-08
**Basis:** Q03 results, D-QUAL-04 Â§6â€“Â§8.

## 1. Generation switch (checkpoint) protocol as specified

ALT-2 A9 / D-06 Â§6: retirement is a switch, not in-place truncation:
1. Checkpoint writes new data-file image covering all commits â‰¤ B.
2. fsync data file + directory.
3. Write new WAL header: `generation+1`, `frame_count=0`, new header CRC; fsync.
4. Publish switch by atomic rename / evidence record with `generation+1`.
5. Old frames retired after new generation durable + old readers released (S-08).

## 2. Counterexample CE-Q3-1: Generation switch loses history

**Scenario:** Checkpoint at boundary B=5 (6 acknowledged transactions). New
generation 2 created with `frame_count=0`. Evidence file gets **one genesis
record** for frame 0 (LSN=5). Prior evidence records (frames 0..5) are **not
carried forward**.

**Recovery on new generation:** sees evidence record count=1, last record
frame_number=0 â†’ boundary=0. **All 6 prior acknowledged transactions silently
lost.**

**Why this happens:** The design assumed "the checkpoint covers all commits â‰¤ B"
means the data file has the state, so the log can be truncated. But the
**evidence** is the authoritative boundary â€” if it's truncated, the boundary
reverts to 0.

## 3. Counterexample CE-Q3-3: Repeated recovery not idempotent

After the generation switch, if recovery is interrupted and repeated, it cannot
restore the prior generation's evidence. The protocol is not re-entrant for the
evidence domain â€” it only moves forward.

## 4. Required refinement for checkpoint

The evidence file **must** carry forward the full evidence chain across
generation switches, or the generation switch must be refused until the old
generation's evidence is verifiably incorporated. Options:

- **Carry-forward:** New generation's evidence file starts with a copy of all
  prior evidence records (or a compacted summary with monotonic chain), then
  genesis record. The chain remains unbroken.
- **Two-phase switch:** Old generation's evidence is frozen; new generation's
  evidence references the old generation's final evidence digest. Recovery
  walks both generations.
- **Refuse switch if evidence cannot be preserved:** The checkpoint operation
  itself must be atomic with evidence preservation.

**Current ALT-2 design does not specify any of these.** The checkpoint
lifecycle is incomplete.

## 5. Migration v3â†’v4 (CE-Q3-2)

Migration creates evidence file but writes 0 records while WAL has 3 legacy
frames. Recovery returns COMPLETE with boundary=-1, losing all 3 transactions.

**Required:** Migration must either:
- Write a complete evidence chain for the legacy frames (if their
  acknowledgement can be established), or
- Write a special "legacy boundary" evidence record that marks the
  pre-migration prefix as `CANNOT-CERTIFY` (O-7), then refuse rather than
  silently accept empty boundary.

The current design (D-11) says "legacy prefix marked LEGACY-UNCERTIFIED until
first v4 commit" but the recovery algorithm (D-10) returns COMPLETE for empty
evidence. **Contradiction between migration spec and recovery algorithm.**

## 6. Other lifecycle transitions

| Transition | Assessment |
|---|---|
| Database creation | Empty state correctly handled (boundary=-1, COMPLETE) |
| File replacement (evidence restored older) | Correctly detected as generation mismatch or evidence rollback â†’ REFUSED |
| Directory rename not fsynced | Generation mismatch â†’ REFUSED |
| Evidence compaction | Not specified; if it truncates chain, same as checkpoint issue |
| Crash during recovery | Pure function â†’ idempotent (holds for recovery, not for checkpoint) |

## 7. Summary

The checkpoint and lifecycle design has **material gaps**:
- Evidence not preserved across generation switches (CE-Q3-1)
- Migration incompleteness not refused (CE-Q3-2)
- Repeated recovery not idempotent after switch (CE-Q3-3)
- Compaction/truncation of evidence file not specified

These are not "implementation details" â€” they are **architectural requirements**
for R1 to hold across the complete storage lifecycle.