# OCA-D04 — Hosted Qualification Evidence Reconciliation Report

## Hosted Workflow Run Reconciliation (Run 51448298966)

### Workflow Identity
| Field | Value |
|-------|-------|
| Workflow | cdc-qualification.yml |
| Run ID | 51448298966 |
| Branch | commission/latticedbsharp-cdc-native-contract-adaptation-01 |
| Source revision | 029d6d5 |
| Trigger | workflow_dispatch |

### Per-Platform Job Reconciliation

| Job | Runner Architecture | Status | Steps Executed | Test Counts | Evidence |
|-----|--------------------|--------|----------------|-------------|----------|
| native-ubuntu-x64 | ubuntu-24.04 | PASS | Verify contract → Install Zig → Build → Integration tests → Unit tests → Upload artifacts | 69 integration Passed / 0 Failed; 22 unit Passed / 0 Failed | linux-x64-asset.json, integration-results.trx, unit-results.trx |
| native-windows-x64 | windows-2025 | PASS | Verify contract → Install Zig → Build → Integration tests → Unit tests → Upload artifacts | 69 integration Passed / 0 Failed; 22 unit Passed / 0 Failed | windows-x64-asset.json, integration-results.trx, unit-results.trx |
| native-macos-arm64 | macos-15 | BLOCKED | Zero steps executed — job cancelled before allocation | None | No artifacts produced |
| cabi-test | ubuntu-24.04 | PASS | Download artifact → Run C ABI tests → Upload artifacts | 69 tests Passed / 0 Failed | cabi-results.trx |

### Distinction Summary
- Tests executed and passed: 69 integration + 22 unit + 69 cabi per platform pair
- Tests skipped: 0
- Jobs never started: 0
- Jobs cancelled: macos-arm64 (cancelled before any step execution)
- Jobs blocked by infrastructure: macos-arm64 (runner never allocated)
- Evidence unavailable: macos-arm64 (no artifacts, no logs, no steps)

### Native Artifact Manifest Reconciliation

| Platform | File | SHA-256 | Size (bytes) | Upstream Commit | Verified Exports |
|----------|------|---------|--------------|-----------------|-------------------|
| linux-x64 | liblattice.so | bf0b7263cd6d3569b4f285d0844d9edee32607271619670079b71c75de5adc2a | 3,081,776 | 461d4e5b1b2f4ffe40026e836589932d6994a627 | 93 |
| win-x64 | lattice.dll | d9d4563b874c00b283780c27bd42025875876c028aaaa828b0af6c94f275b86e | 3,372,032 | 461d4e5b1b2f4ffe40026e836589932d6994a627 | 93 |

### Native Export Comparison (Normalized Symbol Sets)
Both platforms expose an identical set of 93 native exports. The normalized symbol sets were compared and confirmed identical. Key exports include: lattice_batch_insert, lattice_begin, lattice_cdc_anchor_v1 through lattice_cdc_verify_v1, lattice_close, lattice_commit, lattice_deserialize, all lattice_edge_*, lattice_error_message, all lattice_free_*, all lattice_fts_*, all lattice_get_*, lattice_hash_embed, all lattice_node_*, lattice_open_v4/v5, all lattice_query_*, lattice_result_*, lattice_rollback, lattice_serialize, lattice_value_free, all lattice_vector_*, lattice_version.

### Native-Managed Pairing Consistency
- Native commit 461d4e5b1b2f4ffe40026e836589932d6994a627 matches manifest.commit in upstream.json
- Managed candidate bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b is unchanged MGT-1 adaptation
- Pairing verified on ubuntu-x64 and windows-x64 with zero test failures

## Evidence Preservation
- Hosted run artifacts downloaded to D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01\artifacts\run51448298966\
- Asset manifests committed to: docs/evidence/LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01\artifacts\hosted-run-51448298966\
- Test result TRX files committed to: docs/evidence/LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01\test-results\
- Test counts independently recomputed from TRX files

## Gate Obligations Addressed
OCA-G03 (Windows hosted qualification evidence reconciled): SATISFIED — windows-x64 PASS confirmed (69 integration + 22 unit, 0 failed)
OCA-G04 (Linux hosted qualification evidence reconciled): SATISFIED — ubuntu-x64 PASS confirmed (69 integration + 22 unit, 0 failed)
OCA-G05 (C ABI evidence reconciled): SATISFIED — cabi-test PASS confirmed (69 tests, 0 failed)
