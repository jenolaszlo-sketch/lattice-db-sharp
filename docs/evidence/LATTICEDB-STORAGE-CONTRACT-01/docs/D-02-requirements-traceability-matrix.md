# D-02 â€” Requirements and obligation traceability matrix

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-02
**Rule:** every requirement is traced to an admitted source (D-01 Â§3). Nothing is
inferred. "Addressed by" points at the contract clause (D-06â€¦D-11) and the
qualification clause (D-13) that will carry it. No existing finding is closed by
being addressed (see D-14).

## 1. Owner-level binding requirements

| Id | Requirement | Source (admitted) | Addressed by | Qualification (D-13) |
|---|---|---|---|---|
| **R1** | No silent loss of acknowledged transactions under the declared failure model; silent omission is unacceptable even if the store stays structurally readable | Owner decision record D-15 Â§1 (INV-01); commission text Â§2 | D-06 Â§3, D-07 INV-1/INV-2, D-09 Â§2, D-10 Â§3 | Q-R1 (independent oracle + fault matrix) |
| **Disposition A** | Upstream-owned native boundary extension; no downstream fork, no substrate replacement | INV-01 D-08 Â§6, D-14 Â§4; owner decision D-15 | D-06 (whole design is native, upstream-owned); D-11 (format ownership) | Q-C1 (upstream review gate) |
| **O-1** | Authoritative committed-boundary determination from evidence inside the store, not inferred from tail shape | D-15 Â§1 (origin INV-01 D-03 P-1/P-3, D-09 Â§3; AR-01..AR-03) | D-06 Â§3 (two-domain boundary evidence), D-07 Â§4, D-08 states, D-10 Â§2 | Q-B1 boundary oracle |
| **O-2** | Explicit typed refusal when recovery cannot establish integrity; never a shorter history as success | D-15 Â§1 (AR-01, AR-04; INV-01 D-10 A-4/A-5) | D-07 Â§8 error taxonomy, D-10 Â§3 refusal rules | Q-R1, Q-N1 negative controls |
| **O-3** | Refusal before persistent mutation (no byte, membership or mtime change before the verdict) | D-15 Â§1 (AR-05; F-S64W-01 invariant preserved as requirement) | D-06 Â§5 (overlay-staged validation), D-10 Â§4 | Q-M1 refusal-before-mutation verification (bytes+mtime+membership) |
| **O-4** | Non-mutating read-only inspection that reports the recovered logical state and states completeness vs mere readability | D-15 Â§1 (AR-06; INV-01 D-06 Â§2) | D-06 Â§5, D-10 Â§5, D-07 Â§9 | Q-RO1 |
| **O-5** | Atomic or protected transition from validation to writable recovery | D-15 Â§1 (AR-10, AR-11; INV-01 D-04 Â§4) | D-06 Â§6 (generation switch + staged repairs), D-08 transition table, D-10 Â§4 | Q-CK1 crash-during-recovery matrix |
| **O-6** | Tri-state commit outcome: durable success / known failure / unknown; never inferred rollback | D-15 Â§1 (SC-020, SC-021; INV-01 D-09 Â§4, D-10 Â§3) | D-09 Â§2 acknowledgement semantics, D-07 Â§6 | Q-ACK1 |
| **O-7** | Explicit legacy-format capability limitations; unknown boundary stated, readability never presented as completeness | D-15 Â§1 (AR-02; INV-01 D-10 Â§2.3) | D-11 Â§3 legacy admission, D-10 Â§6 verdicts | Q-LEG1 legacy admission matrix |
| **O-8** | Separation of readability from historical completeness (two distinct reported verdicts) | D-15 Â§1 (AR-01, AR-04, AR-06; D-13 H1-P1 of INV-01) | D-07 Â§9 verdict model, D-10 Â§5 observable outcomes | Q-V1 verdict separation tests |

## 2. Failure-class requirements (must stay distinct)

| Id | Requirement | Source | Addressed by |
|---|---|---|---|
| **FC-1** | Crash consistency: after an acknowledgement with completed barriers, recovery yields at least the acknowledged prefix; no claim for barrierless acks | D-15 Â§2 | D-09 Â§2 (ack âŸº both domain barriers), D-10 Â§3 |
| **FC-2** | Accidental corruption: damage below the established boundary detected and refused; above it may be an ignorable tail | D-15 Â§2 | D-10 Â§3, D-07 INV-3 |
| **FC-3** | Partial external modification (backup omitting sidecar, single-member restore, truncated copy): refuse or report unknown boundary; never shorter history as success | D-15 Â§2 | D-06 Â§3 (two-domain evidence survives single-member loss), D-10 Â§3 |
| **FC-4** | Adversarial rollback: **no detection claim** for arbitrary whole-family rollback without independently trusted external evidence | D-15 Â§2.1 (SC-017) | D-03 Â§4 non-guarantees, D-14 residual R-EXT |

## 3. Draft contract S-01â€¦S-09 (admitted, owner acceptance open) mapped into this contract

| Draft | Content (abridged) | Source | Carried into |
|---|---|---|---|
| S-01 | durable success âŸº stable payload + stable publication evidence; I/O failure after possible publication â†’ unknown, writer poisoned, query-by-token on fresh inspection; checkpoint unnecessary for ack | `STORAGE-CORRECTNESS-CONTRACT.md` | D-09 Â§2, D-07 Â§6 (tri-state + no silent publication) |
| S-02 | recovery returns a serial committed prefix â‰¥ ledger frontier, each txn exactly once; may include a complete issued txn whose reply was interrupted; interrupt-and-repeat recovery | same | D-10 Â§3 (recovery invariants), D-13 Q-REP |
| S-03 | proved incomplete unpublished tail may be ignored; missing bytes / broken identity / unverifiable newest evidence / contradictory history â†’ typed refusal **before repair**; integrity error never certifies rollback; distinct oracles for recovery and detection | same | D-10 Â§3â€“Â§4, D-07 Â§8 |
| S-04 | authoritative inspection returns a pinned logical snapshot incl. committed WAL, or typed inability; checkpoint-only diagnostic has no authority; WAL-creation policy never downgrades inspection | same | D-06 Â§5, D-10 Â§5, D-07 Â§9 |
| S-05 | before authorization, preserve membership, length, content, mtime and DB-managed metadata of all family members; no creation/rename/truncation/repair/lock-file update/temp files; byte comparison alone insufficient (mtime matters) | same | D-10 Â§4 (refusal-before-mutation), D-13 Q-M1 (mtime-inclusive evidence) â€” directly motivated by AR-05 |
| S-06 | while owned, read-only access lets the consumer decide compatibility; refusal/timeout/exception/disposal release ownership without checkpoint or native write | same | D-10 Â§5, D-08 state machine |
| S-07 | authorization consumes the same live single-use ownership object that produced the view; pin family identity, namespace, publication generation; no writable recovery before approval; no lock gap or path-only reopen | same | D-07 Â§9 (ownership/pinning), D-08 admission, D-10 Â§5 |
| S-08 | no destructive reuse until a stable verified checkpoint independently covers all certified deltas, handoff durable, old readers released; failure during checkpoint/retirement keeps a recoverable authority or explicit damage | same | D-06 Â§6 (generation switch), D-10 Â§4, D-13 Q-CK1 |
| S-09 | one cooperative owner per local store, one writer, tracked reader lifetimes, exclusive promotion; configure and enforce storage mode, format version, durable flush, locking or reject | same | D-07 Â§10 admission/locking, D-11 format versioning |

## 4. Findings that constrain the design (preserved, not closed)

| Finding | Constraint it imposes on the contract | Source | Addressed by |
|---|---|---|---|
| AR-01 silent loss after post-ack alteration (P15+U18) | R1 core: boundary evidence must make every F-D case refuse or return complete history | INV-01 D-14 Â§3 | D-06 Â§3, D-10 Â§3 |
| AR-02 no positive newest-durable proof; `synced_frames` excludes its own frame | evidence must live in a unit other than the frame it vouches for | INV-01 D-14 Â§3 (`wal.zig:772`) | D-06 Â§3 |
| AR-03 declared count is the scan bound; U18 deletes surplus bytes | count must be advisory; surplus reported, never deleted | INV-01 D-14 Â§3 | D-06 Â§4, D-10 Â§3 |
| AR-04 history-dependent refusal (1-frame vs multi-frame) | verdict must not depend on how many frames happen to exist | INV-01 D-14 Â§3 | D-10 Â§3 (verdict from boundary, not tail shape) |
| AR-05 refused rw open still mutated `-journal` mtime | refusal path must not open any member writable | INV-01 D-14 Â§3 | D-06 Â§5, D-10 Â§4 |
| AR-06 read-only semantics differ across revisions | read-only must be defined once, non-mutating, overlay-based | INV-01 D-14 Â§3 | D-06 Â§5, D-10 Â§5 |
| AR-07 P15 swallows redo failures | redo failure must refuse the open, never count as applied | INV-01 D-14 Â§3 | D-10 Â§3 |
| AR-08 P15 data file can tear mid-flush | double-write journal retained | INV-01 D-14 Â§3 | D-06 Â§2 (journal entity) |
| AR-09 unknown record type kills process | discriminant validated; unknown type â†’ typed refusal | INV-01 D-14 Â§3; SC-003/U-2 | D-07 Â§8 (-22), D-10 Â§3 |
| AR-10 in-place log retirement, no atomic switch | generation switch, never in-place truncation of the active log | INV-01 D-14 Â§3 | D-06 Â§6 |
| AR-11 writable open destroys damage evidence | repairs only after verdict, explicit and logged; copy-first guidance retained | INV-01 D-14 Â§3; SC-008 | D-10 Â§4 |
| SC-009/U-1 middle-frame reorder/dup/removal accepted on U18 | cumulative checksum chain + frame identity validation | FINDINGS-REGISTER | D-06 Â§4 (chain), D-10 Â§3 |
| SC-012 strict candidate refused legitimate states | legitimate-state corpus fixed before judging; legacy admission defined | FINDINGS-REGISTER | D-11 Â§3, D-13 Q-LEG1 |
| SC-015 dual-slot in one 4 KiB unit: 21/59 silent loss | slots must be separate physical units | FINDINGS-REGISTER | D-06 Â§3 (double-buffered slots are separate 4 KiB blocks), D-05 |
| SC-016â€¦SC-019 full-image model-passed but disproportionate (~1 GiB write per 1 KiB update; 3 barriers/txn) | evaluated as alternative, rejected on cost | FINDINGS-REGISTER | D-04 alt-5, D-05, D-12 |
| SC-017 coordinated rollback needs external high-water mark | FC-4 non-guarantee; optional external anchor out of scope | FINDINGS-REGISTER | D-03 Â§4, D-14 |
| SC-014 no device-level fault injection ever run | environmental assumptions E1/E3 must be validated by device-level qualification before any power-loss claim | FINDINGS-REGISTER | D-03 Â§3, D-13 Q-DEV |
| SC-020â€¦SC-022 managed outcome ambiguity | tri-state outcome contract (O-6) | FINDINGS-REGISTER | D-09 Â§2, D-07 Â§6 |
| SC-002 read-only not an audit on baseline | read-only defined as inspection with explicit verdict | FINDINGS-REGISTER | D-10 Â§5 |
| SC-005 wording | no "durable" wording that implies post-ack integrity | FINDINGS-REGISTER | D-07 Â§12 wording rules |

## 5. Commission design objectives (Â§3 of the commission text) mapped

| Commission objective | Deliverable(s) carrying it |
|---|---|
| Acknowledgement semantics | D-09, D-07 Â§6 |
| Authoritative committed-boundary determination | D-06 Â§3, D-07 Â§4, D-10 Â§2 |
| Persistence and durability ordering | D-09, D-07 Â§5 |
| WAL and journal lifecycle | D-06 Â§2, D-08 |
| Checkpointing, truncation, compaction | D-06 Â§6, D-08, D-12 |
| Recovery completeness | D-10, D-07 Â§7 |
| Storage generation and identity | D-06 Â§3, D-07 Â§3 |
| Integrity validation and corruption detection | D-07 Â§7, D-10 Â§3 |
| Refusal-before-mutation | D-10 Â§4, D-06 Â§5 |
| Read-only vs writable admission | D-10 Â§5, D-08 |
| Legacy compatibility, migration, downgrade | D-11 |
| Concurrent readers and writers | D-07 Â§10 |
| Crash during recovery itself | D-08, D-10 Â§4, D-13 Q-CK1 |
| Readability vs consistency vs completeness | D-07 Â§9, D-10 Â§5 |
| Unconditional / environmental / out-of-model guarantees | D-03 Â§3â€“Â§4, D-07 Â§11 |
| No reliance on timestamps/lengths/checksums/metadata alone for completeness | D-03 Â§2, D-06 Â§3 (boundary is a recorded, cross-domain, monotonic fact â€” checksums protect integrity, never establish completeness) |

## 6. Open identifiers (not requirements; remain open)

F-S64W-01 (definition not found; refusal-before-mutation invariant preserved under
O-3), R1-04, H1 â€” all remain OPEN (INV-01 D-13, D-15 Â§3). This commission neither
closes nor defines them.
