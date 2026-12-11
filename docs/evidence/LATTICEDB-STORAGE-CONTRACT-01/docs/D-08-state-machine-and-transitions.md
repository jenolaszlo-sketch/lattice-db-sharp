# D-08 â€” State machine and transition definitions

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-08
**Basis:** D-06 Â§3, D-07 Â§3; crash points from INV-01 D-04.

## 1. States

| State | Meaning | Mutates family? |
|---|---|---|
| `CLOSED` | no handle | no |
| `OPENING` | validating members via read-only overlay | no |
| `INSPECTING` | read-only open; pinned snapshot + verdict available | no |
| `RECOVERING` | writable recovery authorized; repairs/checkpoint in progress | yes (only here) |
| `OPEN_READONLY` | serving reads from the pinned snapshot | no |
| `OPEN_WRITABLE` | serving reads/writes; commits append per D-09 | yes (append+evidence only) |
| `REFUSED(code)` | terminal typed refusal; family byte-identical (INV-5) | no |
| `POISONED` | writer poisoned after UNKNOWN commit; only fresh inspection allowed | no |

## 2. Transition table

| # | From | Event / condition | To | Guard (MUST hold) |
|---|---|---|---|---|
| T1 | CLOSED | open(path, mode) | OPENING | lock acquired per mode (shared/exclusive) |
| T2 | OPENING | all members valid, boundary B established | INSPECTING | two-domain agreement (D-07 Â§4) |
| T3 | OPENING | any member invalid / domains disagree / foreign UUID / unsupported version | REFUSED(-20â€¦-24) | **no member opened writable; no lock-file/mtime change** (O-3, INV-5) |
| T4 | INSPECTING | authorize(writable, same ownership object) | RECOVERING | verdict complete==true; authorization consumes the live single-use view (S-07) |
| T5 | INSPECTING | release | OPEN_READONLY | â€” |
| T6 | RECOVERING | repairs+checkpoint done, generation switch durable | OPEN_WRITABLE | new generation durable; old readers released (S-08) |
| T7 | RECOVERING | crash | CLOSED (next open re-enters OPENING) | crash-during-recovery MUST be re-entrant (see Â§4) |
| T8 | OPEN_WRITABLE | commit | OPEN_WRITABLE (boundary advances) | D-09 barrier sequence |
| T9 | OPEN_WRITABLE | commit barrier outcome unknown | POISONED | report UNKNOWN (-25) |
| T10 | POISONED | fresh authoritative inspection | INSPECTING | writer stays poisoned until then |
| T11 | OPEN_READONLY / OPEN_WRITABLE | close | CLOSED | release lock, tracked lifetime ends |
| T12 | any OPENING-era state | process crash | CLOSED | no persistent effect (INV-5) |

Illegal transitions (MUST NOT occur): any transition into RECOVERING/OPEN_WRITABLE
without a preceding complete verdict (T3â†’T4 skipped); any mutation of a member
while in OPENING/INSPECTING/REFUSED; T9â†’OPEN_WRITABLE without T10.

## 3. Concrete failure traces (intended behaviour)

Trace semantics reuse E-NEW-A damage cases on a v4 family.

| Trace | Family state | Expected transition & outcome |
|---|---|---|
| `intact` | all members valid, domains agree | T1â†’T2â†’(T4)â†’T6â†’OPEN_WRITABLE; verdict complete=true; all acknowledged txns present |
| `half` | final frame cut mid-frame, frame > B | T2; frame beyond B ignored; verdict complete=true (the cut frame was never acknowledged) |
| `half` at frame â‰¤ B | frame inside acknowledged range incomplete | T3 â†’ REFUSED(-20 DAMAGED); family byte-identical |
| `frame` | final frame removed, its frame_number â‰¤ B | T3 â†’ REFUSED(-20): the named boundary frame is missing (INV-3) |
| `frame` beyond B | removed frame > B | T2; ignored; complete=true |
| `count` | header count lowered, CRC recomputed | T2; count advisory; scan to B.frame_number; acknowledged txns returned; surplus reported, not deleted (INV-2) |
| `absent` (WAL removed) | evidence present, header missing | T3 â†’ REFUSED(-21 UNKNOWN_BOUNDARY) |
| `absent` (evidence removed) | WAL present, evidence missing | T3 â†’ REFUSED(-21) |
| `checksum` bit flip in frame 0 | frame â‰¤ B damaged | T3 â†’ REFUSED(-20); multi- and single-frame logs behave **identically** (AR-04 fixed) |
| unknown record type in a frame | discriminant invalid | T3 â†’ REFUSED(-22 INVALID_RECORD); process MUST NOT crash (AR-09) |
| torn evidence header | evidence unreadable, WAL fine | T3 â†’ REFUSED(-21) |
| evidence record with broken chain | prev_digest mismatch | T3 â†’ REFUSED(-20/-21) per severity; never a guess |
| crash before evidence fsync | frame present, no evidence record | T2; frame beyond B ignored; commit outcome was never returned â‡’ not acknowledged â‡’ correct to ignore |
| crash after evidence fsync, before reply | evidence present | T2/T6; transaction recovered; client saw no ack but recovery MAY include it (S-02: complete issued txn whose reply was interrupted) |
| crash during generation switch | old+new generation files both present | next open: generation mismatch between stale files â†’ pick durable new generation or REFUSED(-21); never both |
| crash during checkpoint | data image torn | journal double-write (AR-08) or REFUSED(-20); never silently shorter |

## 4. Crash-during-recovery (O-5, Q-CK1)

Recovery MUST be **re-entrant**: every persistent step is idempotent or
generation-tagged, so a crash at any point of T6 leaves the family in a state
that the next open either completes or refuses â€” never silently mutates. The
observable outcome after any number of interruptions is one of: complete
recovery, typed refusal, or "completeness cannot be established" (D-10 Â§5).
