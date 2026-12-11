# D-F12 Â· Checkpoint, migration and repeated recovery

An acknowledged transaction must remain attributable to an authoritative history when its WAL is retired. A fresh, readable checkpoint can contain a valid yet obsolete image. The question for a new opener is which image and suffix the current decision names. The question for an already pinned reader is whether its view remains accessible until the reader drains. S-02 and S-08 apply separately at these two observation points. Their original text is in INV-01, STORAGE-CORRECTNESS-CONTRACT.md.

### Conditional handoff

The experiment starts with acknowledged application writes A and B. The old image contains A and the WAL contains B. A current root names the generation and a digest over the full ordered application history. The digest includes the request identities. All comparisons use complete logical inputs in a collision-free abstraction. One cooperative writer holds exclusive publication rights. The evaluator reads just the root, image and WAL. The separate client success ledger supplies the expected result.

In the conditional design, root publication atomically replaces one durable root only after the referenced state is stable. A root protected against restoring an older value can come from an external service. For intact-crash-only experiments it can instead come from local storage with an assumed atomic durable publish primitive. Ordinary file replacement has no such assumed protection under FC-3. Atomic root publication is an input to this experiment. Implementing it across a specific filesystem and device remains a separate proof obligation.

| Persisted cut | Current authority | Quiescence and response to interruption |
|---|---|---|
| Initial image and WAL | Old root authenticates A+B | Both must survive. |
| New compacted image written | Old | A crash can strand a complete new image. Reopen still reads A+B from the old members. |
| New empty WAL written | Old | Complete prepared data alone cannot activate the generation. |
| Durable conditional root switch | New root authenticates A+B | The old holder keeps its old handle. A fresh open uses the new image and its empty WAL. |
| Old WAL retired | New | Retirement requires the old pin to have drained. |
| Old image retired | New | A restart can discover previously completed retirement. |

E-F11 exercises every cut with and without a reader pin. Separate runs restore an old WAL, remove a prepared or active new image by restoring its earlier absent state, replace the root alone, or replace root and WAL together. Externally restoring a member while a handle is open needs its own OS-level semantics. The reader predicate checks the engine's own reclamation obligation before external replacement. If a promised external root is itself restored, the conditional guarantee has been breached.

A minimal loss trace starts at the initial checkpoint state. The caller has observed B. Restore the root and old WAL to their mutually consistent A-only snapshot. The old image already equals the snapshot. Recovery certifies A. This is a joint loss of effective freshness authorities. Its admission must be judged from the actual failure assumptions and possible sequential repairs. The control demonstrates what breaks if an operator can replace both independently without first detecting or repairing the first replacement. It supplies no claim that every simultaneous multi-member rollback belongs to FC-3. The sample also distinguishes missing data from stale data that validates against a stale root. A root mismatch or missing required payload permits refusal under admitted damage. A confirmed fresh root containing a digest cannot reconstruct missing bytes on its own.

E-F11's reader control activates the new generation, leaves an old reader in flight, then retires the old WAL after an administrative timeout. The reader loses B although a fresh opener still obtains the correct history. Draining all in-flight accesses and preventing newly acquired obsolete handles are prerequisites for reclamation. Waiting can leave disk space tied up indefinitely. Finite space and safe reader cancellation need a product policy.

### Writable recovery

E-F12 performs physical-state transformations in the abstract model. The first restart begins at a cut through preparation, publication or retirement. A second interruption occurs after zero to five additional operations. Re-entry recomputes the next action from the surviving state. The written checkpoint is keyed to the same generation and token map. The model compares the post-recovery history to the external ledger, checks the selected root, and compares two settled executions. A refusal must preserve the state with which recovery began. These tests cover ordinary crashes, old-WAL restoration and loss of the prepared image. Safe GC with live pins is checked separately from corruption-induced refusal.

There are six initial cuts Ã— six restart cuts Ã— two pin states Ã— three fault modes. These 216 schedules intentionally include repeated states when a pin or refusal prevents progress. A bounded run with idempotent materialization and a protected publisher supports a conditional construction. It cannot establish an immutable selector, a portable atomic primitive, or an indefinitely available reader drain. Pending data/namespace writes becoming durable independently of their API returns are a further native interleaving obligation. The commit model addresses the distinction between persistence and return.

### Migration and retries

E-F14 gives the same visible legacy prefix to two historical oracles. In one original history A is the last operation. In another A+B originally existed and the valid tail is already gone. Validation of the visible v3 data, pinning its digest, and creating a v4 genesis cannot recover this missing information. The modeled migrator records one origin digest and preserves legacy scope as uncertified. It activates the new scope only after origin and genesis are stable. It may add a new, independently committed v4 token C after activation. New certification therefore refers to C and its own successors. The result gives no certification of the original legacy frontier. Stable application identity across the migration, decoder validation and a trustworthy cutover authority remain conditions.

Fixtures interrupt before or after origin creation, genesis, activation and the first new transaction. They also vary legacy validity, replacement by a different origin, and resumption. A changed origin after pinning refuses. Before pinning, a different valid legacy image can be pinned as a new uncertified input. Repeated migration against an existing origin does not grant another origin entry. Controls explicitly mark a validated truncated legacy prefix complete and admit two origins. Both contradict the external oracle. This migration construction models origin and cutover metadata as atomic fields; torn or independently rolled-back metadata require validation under the chosen authority profile.

E-F13 binds a request key to the operation, persists the token outcome with published state, and exercises unknown outcomes, suppressed replies, delivered responses, fresh lookups, conflicting token reuse, checkpoint copying and expiry. A stale writer after uncertainty is poisoned. A fresh authority can return the prior decision. A fresh lookup of an absent key supports new work only under a retention rule that distinguishes never-issued from no-longer-resolved. The modeled expiry alternative retains an expired-key tombstone and denies an automatic retry. Tombstones themselves cost storage. The defective compactor forgets the key while preserving the original graph effect. Retrying then appends the same logical operation twice or performs an incompatible second operation. No finite expiry or client responsibility is silently assigned to S-01.

Complete fixtures and actual decisions are in the E-F11 through E-F14 rows of lifecycle.json. The file records both histories where an authority precondition is violated and histories where the conditional construction succeeds.

