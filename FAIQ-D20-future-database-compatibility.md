# FAIQ-D20 — Future Database Compatibility and Migration Work

## Scope Distinction

This commission qualifies the API contract between the managed library and the native library. It does **not** qualify compatibility with existing persisted database files.

## Future Work Record

| Item | Description | Priority | Rationale |
|---|---|---|---|
| Historical database format compatibility | Verify databases created by native 684fd053 can be read by native 461d4e5 | High | Existing Andirit databases may use the older native format |
| Old database readability | Test opening existing .ltdb files with corrected native | High | Customers may have existing databases |
| Graph and index preservation | Verify graph structure and indexes preserved across versions | Medium | Graph data must survive native upgrades |
| WAL and recovery compatibility | Verify WAL replay works correctly | Medium | Write-ahead log format may differ |
| Supported migration directions | Document supported native version transitions | Medium | Customers need to know upgrade paths |
| Downgrade feasibility | Verify older native reads newer databases | Low | Emergency rollback scenarios |
| Export/import alternatives | Document export/import paths | Low | Fallback migration mechanism |
| Backup and rollback strategies | Document backup/rollback procedures | Medium | Operational safety |
| Independent migration correctness witnesses | Create tests for migration correctness | Medium | Automated verification |

## Commission Boundary

This work is **out of scope** for this commission:
- Do not open or modify real Andirit databases
- Do not infer persisted database compatibility from successful API tests
- Do not implement migration code during this commission

This future work should be addressed in a separate database compatibility qualification commission.
