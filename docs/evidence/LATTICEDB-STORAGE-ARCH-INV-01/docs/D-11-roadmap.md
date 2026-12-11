# D-11 â€” Roadmap

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-11
**Basis:** the disposition selected in D-08 (Option A) and the gaps identified in
D-03, D-04 and D-06. Phases are ordered by dependency, not by calendar; no phase is
authorised by this commission.

## Phase 0 â€” Immediate, no format change, no native change

| # | Action | Owner decision needed | Depends on |
|---|---|---|---|
| 0.1 | Publish the baseline erratum and correct the "durable" wording (SC-005, SC-001) | yes | nothing â€” already identified in the sealed checkpoint |
| 0.2 | State in the consumer documentation that a read-only open is **not** an audit on the 0.3.0 baseline (SC-002), and that it *is* one on a v0.18.1-based build | yes | D-06 Â§2 |
| 0.3 | Consumer guidance: copy the family before any writable open after suspected damage; a successful open is not proof of a complete acknowledged history (SC-008) | yes | D-03 Â§4 |
| 0.4 | Adopt the conservative managed outcome contract (tri-state commit outcome; no rollback inferred after an unknown commit) â€” the managed part of D-09 Â§4 | yes | D-10 Â§3 |
| 0.5 | Register the R1 obligation decision: is "no silent loss after acknowledgement" binding for LatticeDB? | **yes â€” this decision selects the roadmap** | D-08 Â§7 |

Phase 0 is independent of the native work and is worth doing whatever the owner
decides about the native format.

## Phase 1 â€” Native design, upstream

| # | Action | Output | Gate |
|---|---|---|---|
| 1.1 | Specify WAL v4: generation field, commit-evidence region, advisory frame count, validated record discriminant (D-09 Â§3, D-10 Â§2.2) | a design document plus a byte-level format description | owner approval of the design |
| 1.2 | Specify the native verdict surface: `lattice_inspect_v1`, the result struct, the status enum, and the two new error codes (D-10 Â§2.1 A-1â€¦A-5) | an ABI proposal | owner approval |
| 1.3 | Prepare the upstream report package from this investigation: the source-level mechanism, the receipts (E-NEW-A plus the inherited campaigns), and the requested behaviour | an upstream issue/PR, **not** submitted | explicit authorisation to submit |
| 1.4 | Reuse the already-prepared U-1/U-2 reports (SC-003, SC-009) rather than re-deriving them | the existing reports | authorisation |

## Phase 2 â€” Native implementation in an isolated research copy

| # | Action | Note |
|---|---|---|
| 2.1 | Implement WAL v4 + the evidence region + the verdict surface in an isolated copy of the native tree | no canonical repository is touched |
| 2.2 | Implement the recovery rule of D-09 Â§3.3 and the two "unknown boundary" cases | |
| 2.3 | Implement the atomic generation switch at checkpoint retirement (B-7) | the part most likely to need iteration |
| 2.4 | Measure the commit-path cost of the extra barrier (B-3) on the intended workload | the number that decides whether batching is needed |

## Phase 3 â€” Qualification

| # | Action | Note |
|---|---|---|
| 3.1 | Re-run the E-NEW-A matrix plus the full prior matrix against the v4 build; every row of D-04 Â§3 must move to "complete history" or "typed refusal" | the closure criterion of D-04 Â§7 |
| 3.2 | Add the legitimate-state corpus: an intact log, a cleanly closed log, a crash before the acknowledgement, a checkpointed log, an old-format log, `lock=false`, an empty log, a log with a proved-unacknowledged tail | **this is the SC-012 lesson**: the historical strict candidate failed by refusing legitimate states. The corpus must be fixed **before** the implementation is judged |
| 3.3 | Device-level fault injection (power cut) on at least one bare-metal platform | never done in this estate (SC-014); without it the power-loss claim stays limited |
| 3.4 | Platform matrix: Windows and bare-metal Linux, with the same receipts | the inherited Linux receipts were WSL2 |
| 3.5 | Managed qualification: the tri-state outcome contract, the inspection result, the public API surface | |

## Phase 4 â€” Release and consumption

| # | Action |
|---|---|
| 4.1 | Upstream release; LatticeDbSharp update; managed wrapper update |
| 4.2 | Re-qualify the published package identity (the local pack is not the published pack â€” SC-004) |
| 4.3 | Consumer migration note: what changes for a consumer on the new engine (the read-only inspection becomes authoritative; the verdict becomes available) |
| 4.4 | Retain the old receipts as the "before" baseline of the comparison |

## Risks and their owners

| Risk | Effect | Mitigation |
|---|---|---|
| Upstream declines or defers | no fix on the estate's timeline | D-08 Â§7 â†’ Option B (scoped fork) if R1 becomes binding |
| The extra fsync is too expensive | throughput regression | batch the evidence; state the coarser boundary in the contract |
| The stricter recovery refuses legitimate states | availability regression (the SC-012 failure mode) | fix the legitimate-state corpus before judging (Phase 3.2) |
| The evidence region is lost with the family | the boundary is unknown | the engine reports `unknown_boundary` â€” a typed refusal, strictly better than today's silent trim |
| The evidence region is rolled back with the family | an older history is presented | out of scope by construction (F-E, SC-017); stated, not claimed |
| Device-level faults behave differently from byte-level faults | the qualification is incomplete | Phase 3.3 is a release gate, not a nice-to-have |

## Dependencies between phases

```
0.5 (R1 decision) â”€â”€â–º 1.1 â”€â”€â–º 1.3 â”€â”€â–º upstream release â”€â”€â–º 2.x â”€â”€â–º 3.x â”€â”€â–º 4.x
      â”‚                             (1.3 needs authorisation to submit)
      â””â”€â–º if R1 not binding: stop after Phase 0
Phase 0 runs in parallel with everything and is never blocked.
```
