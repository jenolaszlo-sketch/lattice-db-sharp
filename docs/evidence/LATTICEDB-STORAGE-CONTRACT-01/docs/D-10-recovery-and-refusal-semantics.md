# D-10 â€” Recovery and refusal semantics

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-10
**Basis:** D-06 Â§3/Â§5, D-07 Â§4/Â§8/Â§9, D-08, S-02â€¦S-07, AR-01â€¦AR-11, E-NEW-A traces.

## 1. Recovery algorithm (normative)

```
open members read-only (overlay, D-06 Â§5)
validate UUID on every member                          else REFUSED(-23)
validate format versions                               else REFUSED(-24) w/ D-11 guidance
read WAL header: magic, version, UUID, header CRC      else REFUSED(-20)
read P-wal.evidence header: magic, v4, UUID, CRC      else REFUSED(-21)
B := newest evidence record with generation == header.generation and intact chain
      if none, or domains disagree                      â†’ REFUSED(-21 UNKNOWN_BOUNDARY)
for frame f in [0 .. B.frame_number]:                  else REFUSED(-20/-22)
      validate size, discriminant, per-frame CRC, cumulative chain
replay frames [0 .. B] onto the data-file image (redo)
      redo failure â‡’ REFUSED(-20); MUST NOT count as applied (AR-07)
verdict := { readable=true, consistent=true, complete=true }
frames beyond B: report as unacknowledged surplus; MUST NOT delete silently (INV-2)
```

Recovery returns a **serial committed prefix at least as new as the client
ledger frontier**, each transaction exactly once; it MAY additionally include a
complete issued transaction whose reply was interrupted (S-02).

## 2. Authoritative committed-boundary determination

B is determined **only** by the two-domain evidence (D-07 Â§4). For every
acknowledged transaction, the contract specifies:

- if B covers it (frame_number â‰¤ B.frame_number and replay succeeds):
  recovery MUST preserve its effects;
- if any member needed for B or for `[0, B]` is damaged/missing:
  recovery MUST refuse (typed) â€” never return a shorter history as success;
- if the two domains disagree: recovery MUST report that **completeness cannot
  be established** (`UNKNOWN_BOUNDARY`) and refuse.

## 3. Refusal-before-mutation (O-3, AR-05, S-05)

A refusal (any `-2x` code) MUST occur **before any persistent mutation**: no
byte change, no membership change, no mtime change, no lock-file update, no
temp file, no truncation, no repair. The validation path MUST NOT open any
member writable. Evidence of non-mutation is collected over **bytes +
membership + mtimes + DB-managed metadata** (byte comparison alone is
insufficient â€” S-05). Repairs, if ever performed, happen only in RECOVERING
after a complete verdict, are explicit, logged, and never in place on the live
log (AR-11); the recommended operator workflow remains copy-the-family-first.

## 4. Crash interruption during recovery (O-5)

Recovery is re-entrant (D-08 Â§4): interruption at any point leaves either a
completable state or a refusal on the next open; the family is never silently
mutated. Repetition of recovery (interrupt-and-repeat, S-02) MUST be supported.

## 5. Read-only vs writable admission; observable outcomes

| Mode | Lock | Mutation | Output |
|---|---|---|---|
| read-only / inspect | shared | none | pinned snapshot + {readable, consistent, complete} verdict; on U18-overlay-style builds this is the preferred inspection path; on legacy builds the wrapper MUST state there is no audit path (SC-002) |
| writable recovery | exclusive | only after complete verdict + authorization | new generation, replayed state, verdict; destructive-path warning issued if opened rw on a damaged family (evidence destruction, AR-11) |

A **successful open MUST NOT implicitly certify historical completeness**
(commission Â§5): the open response MUST carry the completeness verdict
separately from readability (O-8, H1).

## 6. Legacy admission (summary; full matrix D-11)

Legacy v2 (empty) / v3 families open read-only with verdict
`complete=UNKNOWN-FOR-LEGACY`: readability yes, consistency yes, historical
completeness **cannot be certified** for legacy formats because they lack
two-domain evidence (AR-02) â€” this limitation is stated, not hidden (O-7).
Migration to v4 is an explicit, one-way, checkpoint-bounded operation (D-11).

## 7. Error taxonomy

See D-07 Â§8 (`-20â€¦-25`). All are API returns; the process MUST NOT terminate on
storage-content faults (AR-09/SC-003: unknown record type is `-22`, not
`0xc000001d`).
