# D-11 â€” Storage compatibility and migration contract

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-11
**Basis:** WAL format v2 (empty) / v3 (current, upstream v0.18.1 `wal.zig`),
v4 (this design, D-06); O-7, SC-012, AR-02; S-09.

## 1. Format versions

| Version | Meaning | Evidence domain | Admission |
|---|---|---|---|
| v2 | empty log marker | none | read-only; trivially complete (no transactions) |
| v3 | current WAL frames, no separate evidence | single-domain only | read-only with verdict `complete = CANNOT-CERTIFY` (AR-02); writable open MUST warn that acknowledgement history cannot be certified (O-7) |
| v4 | v3 frames + `P-wal.evidence` two-domain boundary | two-domain | full contract D-07; writable |

The data-file format version is unchanged by this design (D-06 Â§8); only the
log gains v4.

## 2. Compatibility guarantees

- A v4 engine MUST read v2/v3 families (read-only) and MUST report
  `complete=CANNOT-CERTIFY` for v3 (legacy limitation stated explicitly, O-7).
- A v4 engine MUST read v4 families fully (verdict complete=true when domains
  agree).
- A v3 engine opening a v4 family MUST refuse with `UNSUPPORTED_VERSION`
  (-24) â€” it MUST NOT silently ignore `P-wal.evidence` and serve a
  boundary-less history. Downgrade protection.
- Unknown future versions: `-24` refusal, never a crash (F-G).

## 3. Migration (v3 â†’ v4)

- Migration is **explicit, one-way, and checkpoint-bounded**: open read-only,
  establish the best-effort legacy boundary (advisory), checkpoint the data
  file, then write a v4 header (generation 0) plus a **genesis evidence
  record** naming frame 0; fsync both; fsync directory.
- The genesis record MUST mark that prior history is legacy: verdict for the
  migrated prefix is `complete=LEGACY-UNCERTIFIED` until the first v4 commit
  advances B; this MUST be reported, not hidden.
- Migration MUST be re-entrant under crash (same generation-switch rules,
  D-08 Â§4); a half-migrated family opens as v3-with-extra-member â†’ v3 engine
  refuses (safe), v4 engine refuses `UNKNOWN_BOUNDARY` until migration
  completes or is rolled back to the pre-migration checkpoint.
- Migration MUST NOT delete or truncate any v3 bytes; old files are retired
  by generation switch only (AR-10, S-08).

## 4. Downgrade behavior

- v4 â†’ v3 downgrade is **not supported** for writable use: a v4 store with
  acknowledged v4 commits MUST NOT be opened writable by a v3 engine
  (`-24`). Read-only downgrade inspection is permitted with
  `complete=CANNOT-CERTIFY`.
- The wrapper/managed layer MUST surface the version and the completeness
  verdict on every open (SC-002/SC-005 wording).

## 5. Operational compatibility

- Backups/copies MUST include **all four members** of the family; a copy
  missing `P-wal.evidence` is an FC-3 partial modification â†’ the restored
  store refuses `-21` rather than silently losing acknowledged history
  (this is the designed behaviour, CE-2).
- Locking, modes, fsync policy: configured and enforced, or the open is
  rejected (S-09).
