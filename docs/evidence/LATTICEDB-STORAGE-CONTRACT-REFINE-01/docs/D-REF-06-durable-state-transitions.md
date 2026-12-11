# D-REF-06 â€” Durable-state transition specification

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-06
**Basis:** D-REF-05 Â§4, Â§5, Â§7; D-REF-03 remediations.
**Principle:** durable state separate from volatile; every transition explicitly
defines the authoritative durable state before and after.

## 1. Durable state representation

```
DurableState := {
  -- Family membership
  wal_present       : Bool
  evidence_present  : Bool
  data_present      : Bool
  journal_present   : Bool

  -- WAL header (durable after B1)
  wal_gen           : U32
  wal_frame_count   : U32   -- advisory
  wal_header_crc_ok : Bool

  -- Evidence header (durable after B2/B3)
  ev_gen            : U32
  ev_record_count   : U32   -- monotonic (INV-6)
  ev_header_crc_ok  : Bool

  -- Evidence records (each durable after its fsync)
  ev_records        : Seq<EvidenceRecord>  -- ordered, chain-verified

  -- Data file (durable after data fsync + journal)
  data_page_count   : U32
  data_crc_ok       : Bool

  -- Actual frames present
  frames_present    : Seq<Bool>
  frame_crc_ok      : Seq<Bool>
  frame_type_ok     : Seq<Bool>
}
```

A durable state is **valid** iff:
- If `evidence_present`: `ev_header_crc_ok` and `chain_intact(ev_records)`
  and `ev_gen == wal_gen` (generation agreement)
- If `wal_present`: `wal_header_crc_ok`
- `ev_record_count == len(ev_records)` (header count matches actual records)
- `ev_record_count` is monotonically increasing across durable states
- If `ev_records` non-empty: last record's `generation == ev_gen`

## 2. Committed boundary B (pure function of durable state)

```
B(DurableState) :=
  if not evidence_present or not ev_header_crc_ok or ev_gen != wal_gen:
      return UNKNOWN_BOUNDARY
  let acknowledged_records = [r for r in ev_records if r.acknowledged == 1]
  if acknowledged_records empty:
      return -1
  let last = acknowledged_records[-1]
  if last.generation != wal_gen:
      return UNKNOWN_BOUNDARY
  return last.frame_number
```

## 3. State machine states

| State | Meaning | Mutates durable state? |
|---|---|---|
| `CLOSED` | No handle | No |
| `OPENING` | Validating via read-only overlay | No |
| `INSPECTING` | Read-only open; pinned snapshot + verdict | No |
| `RECOVERING` | Writable recovery authorized | Yes (repairs, checkpoint) |
| `OPEN_READONLY` | Serving reads from pinned snapshot | No |
| `OPEN_WRITABLE` | Serving reads/writes; commits advance boundary | Yes (append + evidence) |
| `REFUSED(code)` | Terminal typed refusal | No (family byte-identical) |
| `POISONED` | Writer poisoned after UNKNOWN | No |

## 4. Transition table

| # | From | Event | To | Guard (MUST hold) |
|---|---|---|---|---|
| T1 | CLOSED | open(path, mode) | OPENING | Lock acquired per mode |
| T2 | OPENING | All members valid, boundary B known | INSPECTING | Two-domain agreement; chain intact; monotonic count |
| T3 | OPENING | Any member invalid / domains disagree / count violation / stale evidence / migration incomplete | REFUSED(-20/-21/-22/-24) | **No member opened writable; no lock-file/mtime change** (INV-5) |
| T4 | INSPECTING | authorize(writable, same ownership token) | RECOVERING | Verdict complete==TRUE; token consumed (S-07) |
| T5 | INSPECTING | release | OPEN_READONLY | â€” |
| T6 | RECOVERING | Repairs+checkpoint done, generation switch durable | OPEN_WRITABLE | New generation durable; old readers released (S-08) |
| T7 | RECOVERING | Crash | CLOSED | Crash during recovery re-entrant (next open re-enters OPENING) |
| T8 | OPEN_WRITABLE | Commit (steps 1â€“7) | OPEN_WRITABLE | B advances; steps 1â€“7 atomic per commit |
| T9 | OPEN_WRITABLE | Commit barrier B3 outcome unknown | POISONED | Report UNKNOWN (-25) |
| T10 | POISONED | Fresh authoritative inspection | INSPECTING | Writer stays poisoned until fresh inspection |
| T11 | OPEN_READONLY / OPEN_WRITABLE | close | CLOSED | Release lock; tracked lifetime ends |
| T12 | Any OPENING-era | Process crash | CLOSED | No persistent effect (INV-5) |

Illegal: any mutation in OPENING/INSPECTING/REFUSED; transition to
RECOVERING/OPEN_WRITABLE without complete verdict.

## 5. Lifecycle transitions (explicit durable state changes)

### 5.1 Commit (steps 1â€“7, per transaction)

| Step | Action | Durable state change | Volatile |
|---|---|---|---|
| 1 | Frame created in memory | None | `pending_frame` set |
| 2 | Frame written to WAL (buffered) | None | `pending_frame` cleared |
| 3 | **WAL fsync (B1)** | `wal_frame_count += 1`; header CRC updated | `commit_b1 = true` |
| 4 | Evidence record `{acknowledged=0, ...}` created | None | `pending_evidence` set |
| 5 | Evidence record written (buffered) | None | `pending_evidence` cleared |
| 6 | **Evidence fsync (B2)** | `ev_records.append(ack=0)`; `ev_record_count += 1`; header CRC | `commit_b2 = true` |
| 7 | Update same record to `{acknowledged=1, ...}` (in-place) | None (buffered) | â€” |
| 8 | **Evidence fsync (B3)** | `ev_records[-1].acknowledged = 1`; header CRC | â€” |
| 9 | Return DURABLE_SUCCESS | None | â€” |

If crash at step 3: boundary not advanced (correct).
If crash at step 6: record `ack=0` durable; boundary NOT advanced (correct â€” not acknowledged).
If crash at step 8: record `ack=1` durable; boundary advanced; caller received DURABLE_SUCCESS (correct).

### 5.2 Generation switch (checkpoint)

Precondition: current state has boundary B, all frames `[0,B]` valid.

```
1. Write new data image covering [0,B] to P (or new P'); fsync P + directory
2. Prepare new evidence file P-wal.evidence':
   - Copy ALL current ev_records to new file (chain intact)
   - Append genesis record {ack=1, generation=wal_gen+1, frame_number=0, lsn=B+1, txn_id=B+1, prev_digest=last_record_crc}
   - Header: ev_gen = wal_gen+1; ev_record_count = old_count + 1
   - fsync P-wal.evidence'
3. Write new WAL header: wal_gen += 1; wal_frame_count = 0; fsync P-wal
4. Atomic publication: rename P-wal.evidence' â†’ P-wal.evidence (or directory fsync)
```

Postcondition: new generation with complete evidence chain; boundary = 0 (genesis).

### 5.3 Migration v3 â†’ v4

```
1. Open v3 family read-only (evidence_present=false)
2. Create P-wal.evidence:
   - Header: ev_gen = 1; ev_record_count = 0; fsync
   - Append LEGACY_BOUNDARY record: {legacy_status=UNCERTIFIED, legacy_frames=wal_frame_count, prev_digest=0}; fsync
   - Append genesis v4 record: {ack=1, generation=1, frame_number=0, lsn=wal_frame_count, txn_id=wal_frame_count, prev_digest=legacy_crc}; fsync
   - Header: ev_record_count = 2; fsync
3. WAL header unchanged (still v3 format, but evidence now exists)
```

Recovery on migrated family:
- If only LEGACY_BOUNDARY present: verdict `complete=LEGACY-UNCERTIFIED`, refuses writable
- If v4 records follow: `complete=TRUE` for v4 prefix

### 5.4 Evidence compaction (optional)

MAY compact evidence file by writing new file with suffix of recent records +
verified summary, but MUST preserve:
- Monotonic `ev_record_count` in header (cannot decrease)
- Chain continuity (new first record's `prev_digest` = 0 or hash of retained prefix)
- All `acknowledged=1` records for current generation

## 6. Crash points and re-entrancy

Every lifecycle transition is a sequence of fsynced durable state changes.
Interruption at any point leaves a durable state that the next open either:
- Completes the transition (if all fsyncs for a step succeeded), or
- Rolls back to prior consistent state (if a step's fsync didn't complete), or
- Refuses (if domains disagree).

Repeated recovery (interrupt-and-repeat) converges because each step is
idempotent or generation-tagged.