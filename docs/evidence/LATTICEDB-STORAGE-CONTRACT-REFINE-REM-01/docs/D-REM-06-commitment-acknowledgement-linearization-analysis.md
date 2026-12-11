# D-REM-06 â€” Commitment, acknowledgement and linearization analysis

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-06
**Basis:** REFINE-01 R-E5 (acknowledged flag + B3 barrier). Critical architectural
obligation per commission Â§6.4.

## 1. The nine distinguished events

Per commission Â§6.4, the following are **not necessarily equivalent**:

| # | Event | Description | Persistent? | Caller-observable? |
|---|---|---|---|---|
| 1 | Transaction logically prepared | Application logic complete, commit requested | No | No |
| 2 | WAL data written | Frame appended to WAL file (buffered) | No (not durable) | No |
| 3 | **WAL data durable (B1)** | `fsync(P-wal)` returns | **Yes** (WAL) | No |
| 4 | Evidence record written | Record appended to evidence file (buffered) | No (not durable) | No |
| 5 | **Evidence record durable (B2)** | `fsync(P-wal.evidence)` returns (provisional) | **Yes** (evidence, ack=0) | No |
| 6 | **Durable commit established** | Evidence record with `acknowledged=0` on media | **Yes** | No |
| 7 | **Acknowledgement generated** | `acknowledged` flag set to 1 in record (buffered) | No (not yet durable) | No |
| 8 | **Acknowledgement durable (B3)** | `fsync(P-wal.evidence)` returns (acknowledged=1) | **Yes** (evidence, ack=1) | No |
| 9 | **Acknowledgement delivered** | `DURABLE_SUCCESS` returned to caller | No | **Yes** |

**Key insight:** Events 6 and 8 are the **durable commitment** and **durable
acknowledgement** respectively. Events 8 and 9 are where the caller learns the
outcome. The linearization ambiguity in CE-Q2-1 is precisely the gap between
events 8 and 9.

## 2. Current R-E5 proposal analysis

### Current mechanism (from D-REF-07)

```
4. Append evidence record {acknowledged=0, ...} to P-wal.evidence
5. Update header: expected_record_count += 1; recompute header CRC
6. fsync(P-wal.evidence) â€” B2 (provisional)
7. Update same evidence record: acknowledged := 1; recompute record_crc
8. Update header CRC (count unchanged)
9. fsync(P-wal.evidence) â€” B3 (acknowledged)
10. Return DURABLE_SUCCESS to application
```

### Crash window analysis

| Crash point | Durable state | Caller receipt | Recovery boundary |
|---|---|---|---|
| Before B1 | No frame, no evidence | None | Unchanged |
| After B1, before B2 | Frame in WAL, no evidence | None | Unchanged |
| After B2, before step 7 | Frame + evidence(ack=0) | None | Unchanged (ack=0 not counted) |
| After step 7, before B3 | Frame + evidence(ack=1 **in buffer**) | None | Unchanged (ack=1 not durable) |
| After B3, before step 10 | Frame + evidence(ack=1 **durable**) | None | **Advanced** (ack=1 durable) |
| After step 10 | Same as above | **DURABLE_SUCCESS** | Advanced |

**Critical finding:** The linearization point for DURABLE_SUCCESS is **B3**
(evidence fsync with `acknowledged=1`). Between B3 and step 10, the transaction
is **durable and acknowledged** but the caller hasn't received the success yet.
If crash occurs here, recovery includes the transaction (correct per S-02:
"recovery may include a complete issued transaction whose reply was interrupted")
but the caller never received DURABLE_SUCCESS.

### Is the linearization ambiguity resolved?

**Original CE-Q2-1 ambiguity (QUAL-01):** Steps 6 and 8 had identical durable
state (no `acknowledged` flag). Crash after B2 but before return â†’ recovery
included transaction, but caller never got success.

**R-E5 resolution:** The `acknowledged` flag + B3 creates a **durable
distinction** between "evidence exists but not acknowledged" (ack=0) and
"evidence acknowledged" (ack=1). The linearization point is now **B3**, which
is durable.

**However:** The ambiguity between events 8 and 9 remains. After B3, the
transaction is durably acknowledged, but the caller may not have received the
success. This is the classic "uncertain commit" problem â€” the caller must use
query-by-token (S-01) on reopen to learn the true outcome.

### Does R-E5 satisfy O-6 (tri-state semantics)?

| Outcome | Condition | Caller learns | Recovery includes |
|---|---|---|---|
| **DURABLE_SUCCESS** | B1, B2, B3 all succeeded | Success | Yes (ack=1) |
| **KNOWN_FAILURE** | Failure before B2 (or B1 known failed) | Error | No (no evidence record) |
| **UNKNOWN** | Failure after B2, B3 outcome unknown | Exception; writer poisoned | **Maybe** (if B2 succeeded, ack=0 record exists but not counted) |

**Assessment:** The tri-state semantics are **coherent** with the `acknowledged`
flag:
- `ack=1` â†’ DURABLE_SUCCESS (caller received success)
- `ack=0` after B2 â†’ UNKNOWN (may be durable, query-by-token)
- No evidence record â†’ KNOWN_FAILURE

**However:** The UNKNOWN case includes two sub-cases:
1. Crash after B2, before step 7: evidence(ack=0) durable â†’ transaction not acknowledged
2. Crash after step 7, before B3: evidence(ack=1) in buffer only â†’ transaction not acknowledged

Both appear as `ack=0` in durable state. The caller cannot distinguish them from
durable state alone â€” but that's correct, since neither was acknowledged.

## 3. Persistence of `acknowledged` flag before B3

### Can the flag be partially persisted?

Step 7 updates the record in-place: `acknowledged := 1; recompute record_crc`.
This is an **in-place update of a 96-byte record**. On most filesystems, this
is not atomic â€” a crash during the write could leave the record partially
updated.

**Risk:** If crash during step 7, the record on media could have:
- `acknowledged=0` (old value)
- `acknowledged=1` with corrupted CRC (write torn)
- `acknowledged=1` with valid CRC (write completed)

**Mitigation:** The evidence file uses CRC32C per record. A torn write will
fail CRC validation â†’ `chain_intact` fails â†’ REFUSED -20. This is correct: a
torn record is corruption, not a valid state.

**But:** What if the write completes (CRC valid) but crash before B3 fsync?
Then the record on media has `ack=1` but the fsync didn't complete. On some
filesystems, the write may or may not be durable. The fsync at B3 is what
guarantees durability.

**Conclusion:** The `acknowledged` flag **must not be trusted** until B3
returns. The model correctly treats `ack=1` as durable only after B3.

## 4. Crash window after durable commitment but before caller acknowledgement

This is the **B3 â†’ step 10** window. Durable state has `ack=1`, caller hasn't
received DURABLE_SUCCESS.

**Recovery behavior:** Includes the transaction (ack=1). Caller reopens,
queries by token, learns transaction was committed.

**S-02 compliance:** "Recovery may include a complete issued transaction whose
reply was interrupted." This is exactly the case.

**Caller protocol:** Must use query-by-token (S-01) on reopen to resolve
UNKNOWN outcomes.

## 5. What recovery can infer vs what it cannot

| From durable state | Can infer | Cannot infer |
|---|---|---|
| `ack=1` record exists | Transaction was durably acknowledged | Whether caller received DURABLE_SUCCESS |
| `ack=0` record exists | Transaction was provisionally evidenced | Whether B3 would have succeeded |
| No evidence record | Transaction not committed | Whether transaction was in progress |
| `ack=1` but no WAL frame | Corruption / inconsistency | â€” |

**Key limitation:** Recovery **cannot** distinguish "caller received success" from
"caller didn't receive success but transaction was acknowledged." The durable
state is identical. The caller must use query-by-token.

## 6. Evaluation against alternatives

| Alternative | Mechanism | Pros | Cons |
|---|---|---|---|
| **R-E5 (selected)** | `ack` flag + B3 | Single record; durable distinction; minimal overhead | B3 adds 1 fsync; partial write risk |
| Two-record protocol | Provisional record + confirmed record | Clear separation; no in-place update | 2 records/commit; more complex |
| Uncertain-commit (no ack flag) | Ack = B2; network partition = uncertain | No extra fsync | Cannot distinguish acknowledged from provisional |
| Separate ack bitmap | WAL header bitmap | No evidence file change | Couples domains; bitmap size unbounded |
| External coordinator | 2PC / log | Strong guarantees | External dependency; FC-4 territory |

**Selection rationale:** R-E5 is the minimal change that creates a durable
linearization point. The extra fsync (B3) is the cost. The in-place update
risk is mitigated by per-record CRC.

## 7. Specification defects in R-E5

1. **In-place update atomicity not specified:** The 96-byte record update at
   step 7 is not atomic on all filesystems. The specification should require
   that the update is either:
   - Performed atomically (e.g., via `pwrite` with `O_DSYNC`), or
   - Protected by the record CRC (torn write â†’ REFUSED), or
   - Written as a new record (two-record protocol)

2. **B3 fsync scope:** Does B3 fsync the evidence file only, or also the
   directory? If the file is newly created or extended, directory fsync may be
   needed for durability of the file size increase.

3. **Batch acknowledgement:** The batching option (D-REF-07) says "one evidence
   record per batch, `acknowledged=1` written in single B3". This means all
   transactions in the batch share the same acknowledgement fate. The
   specification must state that batched transactions are **indivisible** â€”
   either all acknowledged or none.

4. **Query-by-token API not specified:** S-01 requires "query-by-token on a
   fresh authoritative inspection" but the API is not defined in the normative
   contract.

## 8. Assessment against admitted counterexamples

| Counterexample | R-E5 prevention |
|---|---|
| **CE-Q2-1** Linearization ambiguity | `ack` flag + B3 creates durable linearization point; ambiguity between events 8/9 remains but is S-02 compliant |

**Assessment:** R-E5 resolves the **durable linearization ambiguity** (CE-Q2-1)
by introducing the `acknowledged` flag and B3 barrier. The remaining gap
between B3 and caller receipt is the standard uncertain-commit problem,
handled by S-01/S-02 query-by-token.

## 9. Remaining proof obligations

| Obligation | Status |
|---|---|
| PO-3: Crash-point enumeration at B2/B3 | Design complete; needs implementation test |
| PO-4: In-place update atomicity | **Specification defect** â€” needs resolution |
| PO-5: Directory fsync requirement | Not specified |
| PO-6: Batch acknowledgement indivisibility | Specified but not mechanically enforced |
| PO-7: Query-by-token API | Not specified |