# D-REF-09 â€” Failure and recovery decision matrix

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-09
**Basis:** D-REF-05 Â§7â€“Â§8, D-REF-06 Â§6, D-REF-08.

## 1. Decision matrix: durable state â†’ recovery outcome

| Durable state condition | Verdict | Code | Rationale |
|---|---|---|---|
| **Valid, complete evidence** | | | |
| Evidence present, header CRC ok, generation matches, chain intact, count matches, at least one `ack=1` record | COMPLETE | â€” | Normal operation |
| Evidence present, header CRC ok, generation matches, chain intact, count matches, no `ack=1` records | COMPLETE | â€” | Empty log (no acked txns) |
| **Domain disagreement** | | | |
| WAL present, evidence missing | REFUSED | -21 | No boundary evidence (FC-3) |
| Evidence present, WAL missing | REFUSED | -21 | Orphan evidence (FC-3) |
| Generation mismatch (`ev_gen != wal_gen`) | REFUSED | -21 | Stale evidence or WAL rollback |
| Evidence header CRC bad | REFUSED | -21 | Evidence corrupted (FC-2) |
| **Evidence integrity** | | | |
| `ev_record_count` < actual valid records | REFUSED | -20 | Count violation (should not happen) |
| `ev_record_count` > actual valid records | REFUSED | -21 | Truncation detected (R-E1) |
| Chain broken (`prev_digest` mismatch) | REFUSED | -20 | Corruption or truncation (INV-4) |
| Last record generation != header generation | REFUSED | -21 | Stale evidence resurrection |
| **Frame validation** | | | |
| Frame `f â‰¤ B` missing | REFUSED | -20 | Boundary frame lost (FC-2/FC-3) |
| Frame `f â‰¤ B` CRC bad | REFUSED | -20 | Corruption (FC-2) |
| Frame `f â‰¤ B` unknown record type | REFUSED | -22 | Malformed content (AR-09) |
| Frame `f > B` damaged/missing | COMPLETE | â€” | Beyond boundary; ignorable |
| **Migration states** | | | |
| Only LEGACY_BOUNDARY record present | COMPLETE | â€” | `complete=LEGACY-UNCERTIFIED`; refuses writable |
| LEGACY_BOUNDARY + v4 genesis present | COMPLETE | â€” | `complete=TRUE` for v4 prefix |
| LEGACY_BOUNDARY present but `legacy_frames > wal_frame_count` | REFUSED | -21 | Inconsistent migration |
| **Legacy v3 (no evidence file)** | | | |
| evidence_present=false, wal_present=true | REFUSED | -21 | `complete=CANNOT-CERTIFY` (O-7) |

## 2. Commit crash matrix

| Crash point | Durable state | Recovery boundary | Caller outcome |
|---|---|---|---|
| Before B1 (WAL fsync) | No frame, no evidence | Unchanged | KNOWN_FAILURE (or no call) |
| After B1, before B2 | Frame in WAL, no evidence | Unchanged | UNKNOWN (if error after B1) |
| After B2, before B3 | Frame + evidence(ack=0) | Unchanged | UNKNOWN |
| After B3, before return | Frame + evidence(ack=1) | **Advanced** | DURABLE_SUCCESS (if return) or UNKNOWN (if crash before return) |
| After return | Frame + evidence(ack=1) | Advanced | DURABLE_SUCCESS |

## 3. Generation switch crash matrix

| Crash point | Durable state | Recovery outcome |
|---|---|---|
| Before new evidence fsync | Old gen intact | Recovers on old gen (COMPLETE) |
| After new evidence fsync, before new WAL header | Old WAL + new evidence file | Generation mismatch â†’ REFUSED -21 |
| After new WAL header, before directory fsync | Both headers updated, evidence complete | Recovers on new gen (COMPLETE, boundary=0) |
| After directory fsync | Fully switched | Recovers on new gen (COMPLETE) |

## 4. Migration crash matrix

| Crash point | Durable state | Recovery outcome |
|---|---|---|
| Before LEGACY_BOUNDARY fsync | No evidence file | v3 admission â†’ REFUSED -21 |
| After LEGACY_BOUNDARY, before genesis | LEGACY_BOUNDARY only | `complete=LEGACY-UNCERTIFIED` |
| After genesis fsync | Both records | COMPLETE for v4 prefix |

## 5. Partial external modification (FC-3) matrix

| Modification | Durable state | Recovery outcome |
|---|---|---|
| Backup/restore omits evidence file | WAL present, evidence missing | REFUSED -21 |
| Restore older evidence file (lower count) | `ev_record_count` < expected | REFUSED -21 (truncation detected) |
| Restore older WAL (lower frame_count) | WAL rollback, evidence intact | REFUSED -20 (boundary frame missing) |
| Restore both but mismatched generations | Generation mismatch | REFUSED -21 |
| Truncated copy of evidence file | `ev_record_count` > actual | REFUSED -21 |

## 6. Refusal-before-mutation verification (O-3, INV-5)

| Refusal path | Persistent mutation check |
|---|---|
| All -20/-21/-22/-24 | Recovery is pure function; reads O_RDONLY; no writes; no lock files; no mtime changes |
| Read-only open | Same; overlay in memory |
| Migration incomplete | Creates evidence file (new member) but ONLY after v3 read-only validation; if migration crashes, no v3 mutation |

**Platform note:** On POSIX use `O_RDONLY | O_NOATIME`; on Windows `FILE_READ_DATA` without `FILE_WRITE_DATA`. Directory mtime may change on some filesystems â€” this is an environmental limitation (D8).

## 7. Negative outcomes (should not occur but handled)

| Condition | Response |
|---|---|
| `ev_record_count == 0` but `wal_frame_count > 0` and no LEGACY_BOUNDARY | REFUSED -21 (inconsistent state) |
| Multiple LEGACY_BOUNDARY records | REFUSED -20 (malformed) |
| Evidence record with `acknowledged=1` but `frame_number > wal_frame_count` | REFUSED -20 (boundary beyond WAL) |
| `acknowledged=1` record followed by `acknowledged=0` record | REFUSED -20 (chain violation: ack bit must be monotonic) |

## 8. Summary of error codes by trigger

| Code | Triggered by |
|---|---|
| `-20 DAMAGED` | Frame CRC bad, missing frame â‰¤ B, chain broken, malformed evidence count, migration inconsistency |
| `-21 UNKNOWN_BOUNDARY` | Evidence missing, WAL missing, generation mismatch, count truncation, stale evidence, migration incomplete, legacy v3, FC-3 partial mod |
| `-22 INVALID_RECORD` | Unknown frame type, unknown evidence type |
| `-23 FOREIGN_MEMBER` | UUID mismatch |
| `-24 UNSUPPORTED_VERSION` | Format version not in {v2, v3, v4} |
| `-25 UNKNOWN_COMMIT` | Query about txn with UNKNOWN outcome |