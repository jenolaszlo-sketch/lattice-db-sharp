# D-REM-08 â€” Migration and repeated recovery specification

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-08
**Basis:** REFINE-01 R-E4 (migration LEGACY_BOUNDARY record), R-E6 (recovery
idempotence). Examined against CE-Q3-2, CE-Q3-3.

## 1. Legacy WAL format (v3) characteristics

The INV-01 investigation established that v3 (upstream v0.18.1) WAL format:
- Has no separate evidence file
- Uses `frame_count` in header as scan bound (advisory, can be lowered)
- Has no positive proof of which prefix was durable at acknowledgement (AR-02)
- Has history-dependent refusal behavior (AR-04: single-frame vs multi-frame)
- Can silently lose acknowledged transactions via `count` and `absent` traces

**Conclusion:** v3 history **cannot be certified complete**. Any migration must
explicitly mark the pre-migration prefix as `UNCERTIFIED`.

## 2. Migration v3 â†’ v4 design (R-E4)

### Migration procedure

```
MIGRATE(P):
1. Open v3 family read-only (evidence_present=false)
   - Validate WAL header CRC, UUID, frame CRCs
   - Let N = wal_frame_count (advisory count of frames)
   - Let B_v3 = max valid frame â‰¤ N (best-effort boundary)
2. Create P-wal.evidence:
   a. Header: generation=1, expected_record_count=0
   b. fsync
   c. Append LEGACY_BOUNDARY record:
      { type=LEGACY_BOUNDARY, legacy_status=UNCERTIFIED,
        legacy_frames=N, generation=1, prev_digest=0 }
      fsync
   d. Append genesis v4 record:
      { type=COMMIT, acknowledged=1, generation=1,
        frame_number=0, lsn=B_v3+1, txn_id=B_v3+1, prev_digest=legacy_crc }
      fsync
   e. Header: expected_record_count=2; fsync
3. WAL header unchanged (still v3 format, but evidence now exists)
```

### Migration states and recovery verdicts

| Migration state | Evidence records | Recovery verdict | Completeness |
|---|---|---|---|
| **Before migration** | (no evidence file) | REFUSED -21 | CANNOT-CERTIFY |
| **After LEGACY_BOUNDARY, before genesis** | [LEGACY_BOUNDARY] | COMPLETE | LEGACY-UNCERTIFIED |
| **After genesis** | [LEGACY_BOUNDARY, genesis_v4] | COMPLETE | TRUE (v4 prefix) |
| **After genesis + v4 commits** | [LEGACY_BOUNDARY, genesis, v4_ack...] | COMPLETE | TRUE (v4 prefix) |

**Key property:** The `LEGACY_BOUNDARY` record **explicitly marks** the
pre-migration prefix as `UNCERTIFIED`. Recovery treats this as a special
completeness verdict, not `TRUE`. Writable open is refused until the genesis
v4 record is written.

### Migration interruption and resumption

| Interruption point | Durable state | On reopen | Resumption |
|---|---|---|---|
| Before LEGACY_BOUNDARY fsync | No evidence file | v3 admission â†’ REFUSED -21 | Restart migration |
| After LEGACY_BOUNDARY, before genesis | [LEGACY_BOUNDARY] | COMPLETE, LEGACY-UNCERTIFIED | Write genesis, continue |
| After genesis fsync | [LEGACY_BOUNDARY, genesis] | COMPLETE, TRUE (v4 prefix) | Migration complete; v4 commits allowed |

**Critical property:** A partially migrated family (only LEGACY_BOUNDARY) is
**not** treated as complete history. The `LEGACY-UNCERTIFIED` verdict prevents
writable access until genesis is written.

### Multiple migration origins prevention

**Threat:** Could an interrupted migration be resumed from a different state,
creating multiple incompatible migration origins?

**Prevention:**
- The `LEGACY_BOUNDARY` record has `prev_digest=0` (no chain from legacy)
- The genesis record's `prev_digest` = CRC of `LEGACY_BOUNDARY` record
- If migration is attempted again on a family that already has `LEGACY_BOUNDARY`:
  - Open detects existing evidence file with `LEGACY_BOUNDARY`
  - Refuses to create a second `LEGACY_BOUNDARY` (protocol violation)
  - Or: detects that `legacy_frames` doesn't match current WAL frame count

**Protocol rule:** Migration is a **one-way, one-time operation**. A family with
evidence file is v4; migration is not re-attempted.

## 3. Repeated recovery and idempotence (R-E6)

### Recovery as a pure function

The recovery function (D-REF-05 Â§4, D-REF-09) is a **pure function** of the
durable state. Given the same durable state, it always returns the same
verdict, boundary, and replayed frames. This is the foundation of idempotence.

### Repeated recovery equivalence relation

Two recovery executions are equivalent iff they produce:
- Same certified boundary B
- Same completeness verdict (TRUE, LEGACY-UNCERTIFIED, CANNOT-CERTIFY, FALSE)
- Same logical database state (replayed frames 0..B)
- Same active generation
- Same evidence continuity (chain intact, same records)

**Idempotence guarantee:** For any durable state S, `recover(S) == recover(S)`.
Repeated recovery of the same durable state converges immediately.

### Recovery after interrupted migration

| Interrupted state | First recovery | Second recovery | Converged? |
|---|---|---|---|
| Only LEGACY_BOUNDARY | COMPLETE, LEGACY-UNCERTIFIED | Same | Yes |
| LEGACY_BOUNDARY + genesis | COMPLETE, TRUE (v4 prefix) | Same | Yes |
| LEGACY_BOUNDARY + genesis + v4 commits | COMPLETE, TRUE | Same | Yes |

**Interruption during migration recovery itself:** If crash occurs during the
first recovery of a partially migrated family, the next recovery sees the same
durable state and produces the same verdict. Convergence is immediate.

### Recovery after interrupted checkpoint (R-E2 + R-E6)

| Interrupted state | First recovery | Second recovery | Converged? |
|---|---|---|---|
| New evidence + old WAL (gen mismatch) | REFUSED -21 | Same | Yes (stable refusal) |
| New evidence + new WAL header | COMPLETE (new gen) | Same | Yes |
| Partial new evidence | REFUSED -21 | Same | Yes |

**Convergence:** All interrupted states are either a stable refusal or a
consistent complete state. Repeated recovery does not oscillate.

### Recovery idempotence formal proof sketch

Let `S` be the set of all durable states. Define `recover: S â†’ V` where `V`
is the set of verdicts. `recover` is a pure function (no side effects, no
external state). For any `s âˆˆ S`, `recover(s) = v`. Then `recover(s) = v`
always. The equivalence relation on recovery outputs is equality of all
verdict fields. Since `recover` is a function, `recover(recover(s))` is not
defined (recover takes durable state, not verdict). But the **recovery
process** (open â†’ validate â†’ verdict) is idempotent: `open(path) â†’ v`,
`close()`, `open(path) â†’ v` produces the same `v` because the durable state
is unchanged by the read-only recovery.

**Critical property:** The recovery function does not mutate durable state
(INV-5 / O-3). Therefore, repeated recovery is trivially idempotent.

## 4. Migration crash-boundary matrix

| Crash boundary | Durable state | Recovery verdict | Completeness |
|---|---|---|---|
| Before LEGACY_BOUNDARY fsync | No evidence file | REFUSED -21 | CANNOT-CERTIFY |
| After LEGACY_BOUNDARY fsync, before genesis | [LEGACY_BOUNDARY] | COMPLETE | LEGACY-UNCERTIFIED |
| After genesis fsync | [LEGACY_BOUNDARY, genesis] | COMPLETE | TRUE (v4 prefix) |
| After genesis + v4 commits | [LEGACY_BOUNDARY, genesis, v4...] | COMPLETE | TRUE |

## 5. Recovery during migration (interruption during recovery itself)

If crash occurs **during** recovery of a migrating family:

- The recovery function is pure and has no side effects
- The durable state is unchanged
- Next recovery call produces identical result
- Convergence is immediate

**No special handling needed:** The pure-function design makes recovery
inherently re-entrant and idempotent.

## 6. Assessment against admitted counterexamples

| Counterexample | Migration/Recovery prevention |
|---|---|
| **CE-Q3-2** Migration incomplete = complete | `LEGACY_BOUNDARY` record with `UNCERTIFIED` verdict; genesis required for TRUE |
| **CE-Q3-3** Recovery not idempotent | Pure-function recovery; carried-forward chain ensures determinism |

**Assessment:** The `LEGACY_BOUNDARY` design correctly prevents CE-Q3-2 by
distinguishing migration states. The pure-function recovery design correctly
prevents CE-Q3-3.

## 6. Specification defects

1. **`LEGACY_BOUNDARY` record format:** The `legacy_status` field uses 0 for
   UNCERTIFIED, 1 for CERTIFIED. But the record is **always** UNCERTIFIED
   (migration never certifies legacy history). The `legacy_status` field is
   redundant and could be removed, or its meaning should be clarified: it
   indicates the migration protocol state, not the certification status of the
   legacy history.

2. **`legacy_frames` vs `wal_frame_count` consistency:** The `LEGACY_BOUNDARY`
   record carries `legacy_frames = wal_frame_count` at migration time. If the
   WAL is later truncated (shouldn't happen for v3, but possible via FC-3),
   the `legacy_frames` value may disagree with current `wal_frame_count`.
   Recovery should verify consistency: `legacy_frames >= wal_frame_count` (WAL
   may have been truncated, but not grown without evidence). If `legacy_frames
   < wal_frame_count`, the WAL has grown without evidence â†’ REFUSED -21.

3. **Multiple `LEGACY_BOUNDARY` records prevention:** The protocol says
   "migration is one-way, one-time" but the recovery function doesn't
   explicitly check for multiple `LEGACY_BOUNDARY` records. It should refuse if
   more than one `LEGACY_BOUNDARY` record exists.

4. **Genesis record `frame_number`:** The genesis record has
   `frame_number = 0`. But the legacy boundary covers frames `0..N-1`. The
   boundary determination (max `frame_number` with `ack=1`) would return 0 from
   the genesis record, ignoring the legacy frames. However, the legacy frames
   are not `acknowledged=1` in the v4 sense â€” they are `UNCERTIFIED`. So the
   v4 boundary correctly starts at 0. The legacy prefix is not counted in the
   v4 boundary.

   **Wait:** The `LEGACY_BOUNDARY` record has `acknowledged=0` (it's not a
   commit record). The genesis record has `acknowledged=1`. So the max
   `acknowledged=1` frame is 0 (from genesis). This is correct: the v4 boundary
   starts at 0. The legacy prefix is not part of the v4 certified history.

4. **Legacy WAL frame validation:** The migration procedure validates v3 frames
   but doesn't create evidence records for them. If a v3 frame is corrupted,
   migration should refuse. The procedure should explicitly state: "Validate all
   v3 frames `0..N-1`; if any fails CRC/type/size, REFUSED -20."

## 7. Assessment against admitted counterexamples

| Counterexample | Migration/Recovery prevention |
|---|---|
| **CE-Q3-2** Migration incomplete = complete | `LEGACY_BOUNDARY` with `UNCERTIFIED` verdict; genesis required for TRUE |
| **CE-Q3-3** Recovery not idempotent | Pure-function recovery; all states deterministic |

**Assessment:** The `LEGACY_BOUNDARY` and pure-function recovery designs
correctly prevent CE-Q3-2 and CE-Q3-3.

## 8. Remaining proof obligations

| Obligation | Status |
|---|---|
| PO-4: Migration interrupt test matrix | Design complete |
| PO-6: Recovery idempotence | Design complete (pure function) |
| PO-10: Legacy frame validation during migration | Not specified |
| PO-11: Multiple LEGACY_BOUNDARY prevention | Not specified |