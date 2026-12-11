# D-REF-08 â€” Evidence lifecycle specification

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-08
**Basis:** D-REF-03 (R-E1..R-E6), D-REF-06 Â§5.2â€“Â§5.4.

## 1. Evidence file format (v4)

**Header** (4096-byte block, same size as WAL header for alignment):

| Offset | Field | Size | Meaning |
|---|---|---|---|
| 0 | magic | 4 | `0x45564944` ("EVID") |
| 4 | format_version | 2 | `4` |
| 6 | record_type_size | 2 | `96` (bytes per record) |
| 8 | store_uuid | 16 | Must match WAL and data file |
| 24 | generation | 4 | Current evidence generation |
| 28 | expected_record_count | 4 | **Monotonic** (INV-6); total records ever written in this generation |
| 32 | header_crc32c | 4 | CRC32C over bytes 0..31 |
| 36 | reserved | 4060 | Zero-filled |

**Records** (96 bytes each, append-only):

| Type | record_type | acknowledged | Fields |
|---|---|---|---|
| Commit | `0x00` | 0/1 | generation, frame_number, lsn, txn_id, prev_digest, record_crc |
| Legacy boundary | `0x01` | N/A (always 0) | generation, legacy_frames, legacy_status, prev_digest=0, record_crc |

All records have CRC32C over preceding fields. Chain via `prev_digest`.

## 2. Initialization

**New database creation:**
1. Create P, P-wal, P-journal with generation=1
2. Create P-wal.evidence with header: generation=1, expected_record_count=0
3. fsync all

**Database open (any mode):**
- Read evidence header; if missing â†’ v3 or corrupted
- If `expected_record_count > 0` but file shorter â†’ corruption (FC-2)

## 3. Append path (per commit)

```
1. Build evidence record R = {acknowledged=0, ...}
2. Append R to file
3. Update header: expected_record_count += 1; recompute header CRC
4. fsync (B2) â†’ R durable with acknowledged=0
5. In-place update R: acknowledged := 1; recompute record_crc
6. Update header CRC (count unchanged)
7. fsync (B3) â†’ R durable with acknowledged=1
```

The in-place update at step 5 is within the same 96-byte slot â€” no file
truncation or rewrite of other records.

## 4. Generation switch (checkpoint)

**Precondition:** Boundary B established; all frames `[0,B]` valid.

```
1. Write new data image (P') covering frames [0,B]; fsync P' + directory
2. Create new evidence file P-wal.evidence':
   - Header: generation = wal_gen + 1; expected_record_count = old_count + 1
   - Records: COPY all old ev_records (chain intact)
   - Append genesis: {ack=1, generation=new_gen, frame=0, lsn=B+1, txn=B+1,
     prev_digest=old_last_crc}
   - fsync P-wal.evidence'
3. Write new WAL header: generation = new_gen; frame_count = 0; fsync P-wal
4. Atomic publication: directory fsync (or rename if on same filesystem)
```

**Key invariant:** The new generation's evidence file contains the **complete
unbroken chain** from generation 1 through the genesis record of the new
generation. `prev_digest` links across generations.

## 5. Stale evidence detection (R-E3)

On open, after reading evidence header:

```
expected = header.expected_record_count
actual   = count of valid records in file (chain-verified)

if actual < expected:
    REFUSED(-21)  -- evidence truncated or corrupted
if not chain_intact(ev_records):
    REFUSED(-20)  -- chain broken
if ev_records[-1].generation != header.generation:
    REFUSED(-21)  -- generation mismatch (stale evidence)
```

This detects:
- Evidence file restored from older backup (actual < expected)
- Evidence file truncated (actual < expected)
- Evidence file from different generation (generation mismatch)

## 5. Legacy migration (R-E4)

**Migration procedure (v3 â†’ v4):**

```
1. Open v3 family read-only (evidence_present=false)
2. Create P-wal.evidence:
   - Header: generation=1, expected_record_count=0
   - fsync
   - Append LEGACY_BOUNDARY:
     {type=LEGACY_BOUNDARY, legacy_status=UNCERTIFIED,
      legacy_frames=wal_frame_count, generation=1, prev_digest=0}
   - fsync
   - Append genesis v4:
     {ack=1, generation=1, frame=0, lsn=wal_frame_count, txn=wal_frame_count,
      prev_digest=legacy_crc}
   - fsync
   - Header: expected_record_count=2; fsync
```

**Recovery on migrated family:**

```
if ev_records == [LEGACY_BOUNDARY] only:
    verdict: complete=LEGACY-UNCERTIFIED, refuses writable
elif ev_records == [LEGACY_BOUNDARY, v4_genesis, ...]:
    verdict: complete=TRUE for v4 prefix (records after LEGACY_BOUNDARY)
    legacy prefix: NOT certified
```

**Interruption handling:**
- If migration crashes after LEGACY_BOUNDARY but before genesis: family has
  evidence file with 1 record â†’ recovery sees `ev_record_count=1` but
  `wal_frame_count > 0` and no `ack=1` records â†’ REFUSED(-21) (migration incomplete)
- If migration crashes after genesis: family has both records â†’ recovery
  works correctly

## 6. Evidence compaction (optional, MAY)

**Goal:** Limit evidence file growth over very long runs.

**Constraints (MUST):**
- `expected_record_count` in header MUST NOT decrease
- Chain continuity MUST be preserved:
  - New file's first record has `prev_digest=0` (new chain) OR
  - New file's first record's `prev_digest` = hash of retained prefix
- All `acknowledged=1` records for current generation MUST be retained
- `LEGACY_BOUNDARY` record MUST be retained if present

**Procedure:**
1. Write new evidence file P-wal.evidence' with:
   - Header: same generation; expected_record_count = original count
   - Records: verified summary of retired prefix + all unretired records
   - fsync
2. Atomic rename/replace
3. Old file retained until no readers (S-08)

**Note:** Compaction does not remove acknowledged records â€” it only adds a
verified summary prefix. The monotonic count ensures truncation is detectable.

## 7. Garbage collection (data file / WAL)

Old WAL frames and data pages are retired only after:
1. Generation switch durable (new gen evidence + WAL header)
2. All readers of old generation released (tracked lifetimes)
3. Old WAL file may be deleted (evidence chain preserves history)

The evidence file is the **authoritative history** â€” WAL truncation does not
lose acknowledged transactions because evidence carries the boundary.

## 8. Recovery idempotence (R-E6)

All lifecycle transitions are sequences of fsynced durable state changes.
Interruption at any fsync boundary leaves a state that the next open either:
- Completes (if all fsyncs for a step succeeded), or
- Rolls back to prior consistent state (if step's fsync incomplete), or
- Refuses (if domains disagree).

Repeated recovery converges because:
- Commit: idempotent after B3 (record ack=1 already durable)
- Generation switch: new gen evidence written completely before WAL header
- Migration: LEGACY_BOUNDARY written first; genesis second; both fsynced
- Compaction: new file written completely before atomic replace

No lifecycle transition requires "repair" that mutates the live log in place.