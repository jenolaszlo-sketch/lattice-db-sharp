# D-QUAL-07 â€” Commit linearization assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-07
**Basis:** D-QUAL-04 Â§4, Q02 results.

## 1. Eight meaningful interruption points

| Step | Action | Durable state change | Acknowledgement status |
|---|---|---|---|
| 1 | Frame created in memory | None | Uncommitted |
| 2 | Frame written to WAL (buffered) | None (not durable) | Uncommitted |
| 3 | **WAL fsync returns** | `wal_frame_count += 1`; header CRC | **Committed, unacknowledged** |
| 4 | Evidence record created in memory | None | Committed, unacknowledged |
| 5 | Evidence record written (buffered) | None | Committed, unacknowledged |
| 6 | **Evidence fsync returns** | `ev_records.append`; `ev_record_count += 1`; header CRC | **Boundary durable, caller not yet notified** |
| 7 | Internal commit-state transition | None | Boundary durable, caller not yet notified |
| 8 | **Return DURABLE_SUCCESS to caller** | None | **Acknowledged** |

## 2. Linearization point ambiguity

The contract (ALT-2 A2) states: "acknowledgement follows step 6". But the
experiment shows:

- If crash at step 3: boundary NOT advanced â†’ transaction not recovered â†’ correct for *committed-but-unacknowledged*.
- If crash at step 6: boundary ADVANCED in durable state, but step 8 not reached â†’ caller never received DURABLE_SUCCESS. Recovery returns COMPLETE with the new boundary. **The transaction is recovered but was never acknowledged.**
- If crash at step 8: same durable state as step 6, but caller received DURABLE_SUCCESS.

**Critical finding:** There is no durable distinction between "boundary durable, caller not notified" (step 6â€“7) and "caller acknowledged" (step 8). The durable state is identical. The only difference is volatile `writer_poisoned` state, which is lost on crash.

**Consequence:** The tri-state contract (DURABLE_SUCCESS / KNOWN_FAILURE / UNKNOWN) cannot be faithfully implemented with this barrier sequence. The linearization point for DURABLE_SUCCESS is **not durable** â€” it exists only in the caller's volatile receipt.

## 3. Required refinement

To fix this, the acknowledgement must be **part of the durable state**. Options:
- Move step 8 before step 6 (acknowledge before evidence fsync) â†’ breaks "evidence durable before ack".
- Add a third durable flag `acknowledged: Bool` in the evidence record or header â†’ new durable field.
- Use the evidence record's existence as the acknowledgement (caller gets success immediately after step 6) â†’ but then caller and recovery agree, except the caller might crash before receiving the response (network partition) â€” which is the classic "uncertain commit" problem.

**Assessment:** The current ALT-2 barrier sequence has an **unresolved linearization ambiguity** (CE-Q2-1). This must be resolved in a design refinement before implementation.

## 4. Writer poisoning behavior

After an UNKNOWN outcome (failure between steps 4â€“8 where evidence fsync outcome unknown), the writer is poisoned. On reopen:
- Fresh inspection runs the pure `Recovery` function.
- If the evidence record was actually durable: boundary includes the transaction â†’ recovery COMPLETE.
- If the evidence record was not durable: boundary excludes it â†’ recovery COMPLETE without it.
- Either way, the caller learns the true outcome by querying the authoritative inspection.

This part of the design **holds** â€” the writer poisoning + fresh inspection correctly resolves the UNKNOWN state, provided the caller can issue a query-by-token (S-01).

## 5. Distinguishing acknowledged / committed-but-unacknowledged / uncommitted

| State | Durable boundary | Caller receipt | Recovery outcome |
|---|---|---|---|
| Uncommitted | B | none | COMPLETE up to B |
| Committed (step 3), unacknowledged | B | none | COMPLETE up to B |
| Boundary durable (step 6), caller not notified | B+1 | none | **COMPLETE up to B+1** (silent ack) |
| Acknowledged (step 8) | B+1 | DURABLE_SUCCESS | COMPLETE up to B+1 |

The third row is the **critical ambiguity**: the transaction appears in recovery
but was never acknowledged. This violates the requirement that only
acknowledged transactions are guaranteed to appear.