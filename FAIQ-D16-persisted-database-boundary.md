# FAIQ-D16 — Persisted Database Compatibility Boundary

## Scope Distinction

| Compatibility Dimension | Scope | Status |
|---|---|---|
| Native C ABI compatibility | In scope | Verified — all 8 exports present, signatures unchanged |
| Managed/native API compatibility | In scope | Verified — managed API works with corrected native |
| CDC functional compatibility | In scope | Verified — all CDC operations work correctly |
| Recovery of qualification-owned test databases | In scope | Verified — test databases created and read successfully |
| Compatibility with historical database file formats | NOT ESTABLISHED | Not tested in this commission |
| Upgrade of existing Andirit graph databases | OUT OF SCOPE | Not attempted |
| Database downgrade or reverse migration | OUT OF SCOPE | Not attempted |
| Production database migration | OUT OF SCOPE | Not attempted |

## Justification

The qualification commission qualifies the API contract between the managed library and the native library. It does not qualify:
- Whether existing persisted database files created by older native versions can be read by the corrected native library
- Whether database files created by the corrected native can be read by older native versions
- Whether WAL files or other on-disk structures are compatible across native versions

These concerns are out of scope for this API qualification commission and require a separate database compatibility qualification.

## Future Work Record

| Item | Description | Priority |
|---|---|---|
| Historical database format compatibility | Verify that databases created by native 684fd053 can be read by native 461d4e5 | High |
| Old database readability | Test opening existing .ltdb files with the corrected native library | High |
| Graph and index preservation | Verify graph structure and indexes are preserved across native versions | Medium |
| WAL and recovery compatibility | Verify WAL replay works correctly with the corrected native | Medium |
| Supported migration directions | Document which native version transitions are supported | Medium |
| Downgrade feasibility | Verify that older native versions can read databases created by newer versions | Low |
| Export/import alternatives | Document export/import paths for database migration | Low |
| Backup and rollback strategies | Document backup/rollback procedures for database migration | Low |
| Independent migration correctness witnesses | Create tests that verify database migration correctness | Medium |
