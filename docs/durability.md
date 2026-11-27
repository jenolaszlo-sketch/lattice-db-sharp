# Durability and recovery

LatticeDbSharp is a binding. It inherits the recovery behavior of the pinned
LatticeDB engine and does not add a separate durability layer.

## What is qualified

The published 0.3.0 package has passed the project's established
process-interruption recovery qualification on its supported platforms. That
qualification covers close/reopen persistence, process termination during
writes, locking, repeated lifecycle use, and bounded repair-or-refusal behavior
for an interrupted WAL tail.

Ordinary crash recovery is not being reported as failed.

## Known post-acknowledgement limitation

Subsequent investigation found a narrower but material limitation in the
published engine. If the final WAL frame is truncated, removed, or hidden by a
valid header frame-count undercount **after a transaction has been acknowledged
and synchronized**, the engine can open successfully with fewer acknowledged
transactions than the client committed. A multi-frame acknowledged transaction
can be omitted entirely.

The engine cannot distinguish that state from a legitimately interrupted
unacknowledged tail using the current on-disk format. A writable open can
therefore repair the family into the shortened state and remove the remaining
evidence.

This is **post-acknowledgement persistent-storage alteration**, not ordinary
process-interruption recovery. It is documented in detail in the additive
[baseline qualification erratum](latticedbsharp-refresh-strategic-checkpoint-01/BASELINE-QUALIFICATION-ERRATUM.md).

## What is not claimed

LatticeDbSharp does **not** claim:

- comprehensive detection of storage corruption or malicious file alteration;
- physical power-loss, controller, firmware, or media qualification;
- reconstruction of data that is no longer present in persistent storage;
- that a successful open proves every previously acknowledged transaction
  survived a storage incident;
- that read-only mode is a recovery audit. The pinned engine does not replay
  pending WAL in read-only mode, so a clean read-only open can return no rows
  after an interrupted write.

## Operational guidance

If post-acknowledgement storage integrity matters for your workload:

1. Preserve the complete file family (`database`, `-wal`, `-journal`, and any
   sidecars) before any writable open after a storage incident.
2. Keep an independent backup or business ledger. The wrapper cannot recreate a
   transaction that is absent from persistent storage.
3. Treat migration, restore, and verified import as cutover operations with an
   independently accepted starting state.
4. Do not assume that an old-engine open, a missing WAL, or a clean-looking
   family establishes the newest acknowledged state.
5. If the stronger guarantee is required, use a deployment design that provides
   independent evidence of the acknowledged boundary, or wait for an
   upstream-owned native solution.

## Related documentation

- [Baseline qualification erratum](latticedbsharp-refresh-strategic-checkpoint-01/BASELINE-QUALIFICATION-ERRATUM.md)
- [Strategic checkpoint](latticedbsharp-refresh-strategic-checkpoint-01/LATTICEDBSHARP-REFRESH-STRATEGIC-CHECKPOINT-01.md)
- [Findings register](latticedbsharp-refresh-strategic-checkpoint-01/FINDINGS-REGISTER.md)
- [Native upgrade options](latticedbsharp-refresh-strategic-checkpoint-01/NATIVE-UPGRADE-STRATEGIC-OPTIONS.md)
- [Compatibility policy](compatibility.md)
