# D-QUAL-04 â€” Independent state-machine specification

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-04
**Principle:** constructed from INV-01 obligations and failure model, **not** from
CONTRACT-01's state machine. Represents durable state separately from volatile
state. Distinguishes persistent commitment from caller-observed acknowledgement.

## 1. Durable state (persisted across crashes)

```
DurableState := {
  -- Family membership (which files exist)
  wal_present       : Bool
  evidence_present  : Bool
  data_present      : Bool
  journal_present   : Bool

  -- WAL header (durable after WAL fsync)
  wal_gen           : U32
  wal_frame_count   : U32   -- advisory
  wal_header_crc_ok : Bool

  -- Evidence header (durable after evidence fsync)
  ev_gen            : U32
  ev_record_count   : U32
  ev_header_crc_ok  : Bool

  -- Evidence records (each durable after its own evidence fsync)
  ev_records        : Seq<EvidenceRecord>  -- ordered, chain-verified

  -- Data file (durable after data fsync + journal)
  data_page_count   : U32
  data_crc_ok       : Bool
}

EvidenceRecord := {
  record_type   : U8   -- 0xEV_COMMIT
  generation    : U32  -- must == wal_gen at commit time
  frame_number  : U32  -- the frame carrying the newest durable commit
  lsn           : U64
  txn_id        : U64
  prev_digest   : U32  -- CRC32C of previous record (chain)
  record_crc    : U32  -- CRC32C over all preceding fields
}
```

A durable state is **valid** iff:
- If `evidence_present`: `ev_header_crc_ok` and chain from genesis intact and `ev_gen == wal_gen`
- If `wal_present`: `wal_header_crc_ok`
- If both present: `ev_gen == wal_gen` (generation agreement)
- `ev_records` non-empty â‡’ last record defines the committed boundary B

## 2. Volatile state (process-local, lost on crash)

```
VolatileState := {
  -- Writer state
  pending_frame       : Option<Frame>      -- being built
  pending_evidence    : Option<EvidenceRecord>  -- being built
  commit_barrier_1    : Bool               -- WAL fsync completed
  commit_barrier_2    : Bool               -- evidence fsync completed
  writer_poisoned     : Bool               -- after UNKNOWN outcome
  held_locks          : Set<Lock>

  -- Reader state
  inspection_view     : Option<InspectionView>  -- read-only overlay snapshot
  authorization_token : Option<Token>      -- live single-use ownership (S-07)
}
```

## 3. Committed boundary B (derivation from durable state only)

```
B(DurableState) :=
  if not evidence_present or not ev_header_crc_ok or ev_gen != wal_gen:
      UNKNOWN_BOUNDARY
  else if ev_records empty:
      -1  -- no acknowledged commits
  else:
      let last = ev_records[-1]
      if last.generation != wal_gen:
          UNKNOWN_BOUNDARY
      else:
          last.frame_number
```

The boundary is a **pure function of durable state**. No volatile state
influences it. No tail-shape inference.

## 4. Commit linearization points (Q02 scope)

The physical commit has 8 meaningful interruption points (from commission Â§3 Q02):

| Step | Action | Durable state change | Volatile state change | Acknowledgement |
|---|---|---|---|---|
| 1 | Frame created in memory | none | `pending_frame` set | no |
| 2 | Frame written to WAL file (buffered) | none | `pending_frame` cleared | no |
| 3 | **WAL fsync returns** | `wal_frame_count += 1`; header CRC updated | `commit_barrier_1 = true` | no |
| 4 | Evidence record created in memory | none | `pending_evidence` set | no |
| 5 | Evidence record written to evidence file (buffered) | none | `pending_evidence` cleared | no |
| 6 | **Evidence fsync returns** | `ev_records.append(...)`; `ev_record_count += 1`; header CRC updated | `commit_barrier_2 = true` | no |
| 7 | Internal commit-state transition (writer no longer poisoned) | none | `writer_poisoned = false` | no |
| 8 | **Return DURABLE_SUCCESS to caller** | none | none | **yes** |

**Linearization point for DURABLE_SUCCESS:** step 8. A transaction is
acknowledged exactly at step 8. Steps 3 and 6 are the durability barriers.
Between steps 3â€“6 the transaction is *committed in the WAL* but *not
acknowledged* (D-QUAL-02 distinction). Between steps 6â€“8 the boundary is
durable but caller has not yet received success.

**UNKNOWN outcome:** any failure/error between step 4 and step 8 where
`commit_barrier_2` outcome is unknown â†’ writer poisoned, caller receives
`UNKNOWN`, must query-by-token on fresh inspection.

**KNOWN_FAILURE:** failure before step 4 â†’ boundary not advanced, transaction
must not appear in recovery.

## 5. Recovery as a pure function (no volatile state)

Recovery input: `DurableState` (what the filesystem presents after crash).
Recovery output: either `Refusal(code)` or `Verdict(verdict, replayed_frames)`.

```
Recovery(DurableState) :=
  -- 1. Family membership
  if not wal_present and not evidence_present:
      return Refusal(-21)  -- no boundary evidence
  if not evidence_present:
      return Refusal(-21)  -- domain disagreement (evidence missing, WAL present)
  if not wal_present:
      return Refusal(-21)  -- domain disagreement (WAL missing, evidence present)

  -- 2. Header validity
  if not wal_header_crc_ok:
      return Refusal(-20)
  if not ev_header_crc_ok:
      return Refusal(-21)

  -- 3. Generation agreement
  if ev_gen != wal_gen:
      return Refusal(-21)

  -- 4. Evidence chain integrity
  if ev_records empty:
      return Verdict({readable:true, consistent:true, complete:true}, [])
  if not chain_intact(ev_records):
      return Refusal(-20)

  -- 5. Boundary determination
  B := ev_records[-1].frame_number
  if B >= wal_frame_count:  -- advisory check; surplus reported not deleted
      -- frame beyond declared count â†’ still scan to B
      pass

  -- 6. Frame validation for [0, B]
  for f in 0..B:
      if f >= actual_frames_present:
          return Refusal(-20)  -- boundary frame missing
      if not frame_valid(f):
          return Refusal(-20)  -- or -22 for unknown type

  -- 7. Success
  return Verdict(
    {readable:true, consistent:true, complete:true},
    frames[0..B]
  )
```

## 6. Read-only inspection (non-mutating by construction)

Inspection reads all members O_RDONLY, constructs `InspectionView` = the
`Verdict` plus the pinned logical snapshot (data file + frames `[0, B]`). No
member is opened writable. No lock-file, mtime, or metadata change. The view
and its verdict are identical to `Recovery` on the same durable state.

## 7. Writable recovery (requires authorization)

Authorization consumes the live `InspectionView`'s `authorization_token` (S-07):
the same single-use ownership object that produced the view. No lock gap, no
path-only reopen. After authorization, the engine MAY perform repairs,
checkpoint, generation switch â€” but only **after** the verdict is complete and
only with explicit, logged actions (AR-11, O-5).

## 8. State transitions (summary; crash = loss of all volatile state)

```
CLOSED --open_ro--> INSPECTING --release--> OPEN_READONLY
INSPECTING --authorize(token)--> RECOVERING --checkpoint_done--> OPEN_WRITABLE
OPEN_WRITABLE --commit--> (steps 1..8) --> OPEN_WRITABLE (B advances)
OPEN_WRITABLE --close--> CLOSED
Any state --crash--> CLOSED (volatile lost; durable preserved)
```

All transitions from `CLOSED` go through `INSPECTING` with the pure
`Recovery` function. `REFUSED` is terminal for that open and leaves durable
state unchanged (INV-5 / O-3).

## 9. Negative states (for negative controls)

The model deliberately allows these invalid durable states to be constructed
and fed to `Recovery` â€” they must be detected:

- `ev_gen != wal_gen` (generation mismatch)
- `evidence_present` but `ev_header_crc_ok = false` (torn evidence)
- `ev_records` chain broken (prev_digest mismatch)
- `ev_records[-1].generation != wal_gen` (stale evidence resurrection)
- `wal_present = false, evidence_present = true` (evidence without WAL)
- `evidence_present = false, wal_present = true` (WAL without evidence)
- `B >= actual_frames_present` (boundary names missing frame)
- Frame in `[0,B]` with unknown record type (`-22`)
- Frame in `[0,B]` with invalid CRC (`-20`)