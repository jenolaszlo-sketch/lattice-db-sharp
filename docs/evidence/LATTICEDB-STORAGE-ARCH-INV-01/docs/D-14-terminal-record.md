# D-14 â€” Sealed terminal record

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01
**Subject:** source-level investigation of LatticeDB native storage architecture,
durability and recovery, and a defensible architectural direction for LatticeDB
persistence.
**Terminal disposition:** **A** (defined in Â§4).
**Status:** investigation closed; awaiting owner review. Nothing in this record
authorises an implementation, an upgrade, a format change, a publication or a
submission.

## 1. What this commission did

| # | Activity | Result |
|---|---|---|
| 1 | Recovered and verified all prior evidence in the investigation directory | the harness, the fixtures, the logs, the oracle and the draft S-01â€¦S-09 contract are intact and were read, not assumed (D-05 Â§2) |
| 2 | Re-verified every authoritative identity by SHA-256 from the bytes on disk | no re-download was needed; the identities in D-02 Â§1 are confirmed (ledger L-002) |
| 3 | Reconstructed the native storage architecture of the published baseline and of upstream v0.18.1 from source, with file:line citations | D-01 |
| 4 | Established the applicability of every finding to a revision pair | D-02 |
| 5 | Stated a failure model and a testable durability contract, and showed which propositions hold | D-03 |
| 6 | Built a WAL/checkpoint crash-point matrix over the engine's own write sequence | D-04 |
| 7 | Ran one bounded confirmation experiment (E-NEW-A) on the published artifacts | 48 trials, 9.0 s, no timeouts (D-05 Â§3) |
| 8 | Assessed read-only, atomicity and side-effect behaviour, including a refusal path that is not side-effect free | D-06 |
| 9 | Compared the reference designs at the level each design answers the boundary question | D-07 |
| 10 | Decided between the alternatives and recorded the conditions that would change the decision | D-08 |
| 11 | Designed the recommended direction at the level of a reviewable proposal | D-09 |
| 12 | Assessed the API/ABI and managed-surface impact | D-10 |
| 13 | Sequenced the work into phases with gates | D-11 |
| 14 | Registered the challenges to its own conclusions, with responses and residual risk | D-12 |
| 15 | Disposed of F-S64W-01, R1-04 and H1 | D-13 |
| 16 | Maintained an append-only execution ledger with declared budgets and stop conditions | `LEDGER.md`, `machine-readable/ledger.jsonl` |

## 2. What this commission deliberately did not do

| Not done | Why |
|---|---|
| No implementation, no native source change, no prototype | investigation-only commission |
| No change to any canonical repository | the canonical repo, the research worktree and the upstream checkouts were read only |
| No format change, no upgrade, no package publication | not authorised |
| No upstream submission, no issue, no PR | not authorised; the report package is prepared but unsent |
| No Andirit remediation, no Andirit code or fixture change | downstream remediation is out of scope; D-13 supplies constraints only |
| No wrapper-side WAL parsing or repair | expressly out of scope, and it would be wrong anyway (D-10 Â§5) |
| No destructive manipulation of any real user database | all fixtures were disposable copies under a scratch root |
| No device-level power-loss testing | no facility in this estate; the claim is bounded accordingly (SC-014, D-12 CH-09) |
| No closure of F-S64W-01 | the identifier's definition is not in this estate (D-13 Â§1) |

## 3. Commission findings

New identifiers, prefixed `AR` (architecture/recovery), to avoid collision with the
sealed checkpoint's `SC-*` series.

| Id | Severity | Finding | Proved on | Evidence |
|---|---|---|---|---|
| **AR-01** | High | An acknowledged transaction can be silently absent after the store's files are altered, in both the published 0.3.0 baseline and upstream v0.18.1, in read-write and (on v0.18.1) in read-only opens. The open succeeds. | P15, U18 | D-04 Â§3; E-NEW-A `single half/frame/count/absent rw` |
| **AR-02** | High | Neither revision records a positive proof of which prefix of the log was durable when an acknowledgement was made. v0.18.1's `synced_frames` is a lower bound that by construction excludes the frame carrying it. | P15, U18 | D-01 Â§6.3; `wal.zig:772,580-583,591-601` |
| **AR-03** | High | The declared frame count is the scan bound, so a valid but lowered count hides complete frames; on v0.18.1 the surplus bytes are additionally **deleted** on open. | P15, U18 | `wal.zig:423` (B15), `wal.zig:571,528-531` (U18); E-NEW-A `count` |
| **AR-04** | High | The refusal is **history-dependent**: on v0.18.1 the same bit flip is fatal in a multi-frame log (`-3`) and silent in a one-frame log. Detection improved in the mid-log case and regressed in the single-frame case relative to the patched baseline. | P15, U18 | E-NEW-A `multi checksum` vs `single checksum` |
| **AR-05** | Medium | A refused **writable** open on v0.18.1 still touches the family: the `-journal` member's modification time advances while its content is unchanged. A byte comparison alone would have called this "unchanged". | U18 | D-06 Â§3; `page_manager.zig:164-177`, `journal.zig:202-203`; E-NEW-A `multi checksum rw` |
| **AR-06** | Medium | A read-only open means two different things across the two revisions: on the 0.3.0 baseline it never replays the log; on v0.18.1 it replays committed WAL in memory over an overlay. The same call on the same family answers differently. | P15, U18 | D-06 Â§2; `database.zig:997` vs `database.zig:1319-1380` |
| **AR-07** | Medium | The baseline's recovery swallows logical-redo failures (`catch {}`) and still counts them as applied; v0.18.1 refuses the open instead. | P15, U18 | `recovery.zig:396,403,410` vs `recovery.zig:445,481` |
| **AR-08** | High | A multi-page flush can tear the database file on the baseline (no journal); v0.18.1's double-write journal makes the file always a whole image. | P15, U18 | `journal.zig:1-16`; no `-journal` path exists in P15 |
| **AR-09** | Medium | Neither revision validates the record-type discriminant; an unknown type terminates the process rather than refusing. | P15, U18 | `wal.zig:774-777`, `wal.zig:1116-1119`; SC-003/U-2 |
| **AR-10** | High | Checkpoint retires the log by an in-place truncation with no generation and no atomic switch; the switch-over is not atomic in either revision. | P15, U18 | `wal.zig:652-667`, `wal.zig:845-861` |
| **AR-11** | Medium | A writable open destroys the evidence of the damage it repairs, on both revisions; the recommended workflow must copy the family first. | P15, U18 | SC-008; D-04 Â§5 |
| **AR-12** | Info | The source-derived model predicted all ten decisive rows of the inherited campaign before the campaign was re-run, and every row of E-NEW-A agreed with the inherited receipts. The architecture reconstruction and the behavioural evidence are mutually consistent. | P15, U18 | D-04 Â§5 and ledger L-007 (source model cross-check); D-05 Â§3 (E-NEW-A) |

**Disposition of AR-01â€¦AR-12:** AR-01, AR-02, AR-03 and AR-10 are the material
architecture gap; AR-04, AR-05 and AR-09 are detection and robustness gaps; AR-06,
AR-07, AR-08 and AR-11 are revision differences and operational hazards; AR-12 is
the consistency statement. They are consequences of the mechanism in AR-02, and the
recommended direction addresses them at their common cause.

## 4. Terminal disposition

The commission was required to record one terminal disposition from A/B/C/D. The
labels are defined here so that the record is self-contained; they are **this
document's** labels, and the prior checkpoint's "Option C" corresponds to **A**
below.

| Label | Meaning |
|---|---|
| **A** | **Upstream-owned native boundary extension.** A WAL-format design carrying a positive durable-boundary proof is proposed upstream; the downstream wrapper holds a conservative outcome contract until an upstream release is qualified. No fork, no substrate replacement. |
| **B** | Downstream fork of the native engine with a downstream format. |
| **C** | Replacement of the persistence substrate with another embedded engine. |
| **D** | Deferral: keep the published baseline, carry the contract as a documented limitation, manage risk in the wrapper. |

### **TERMINAL DISPOSITION: A**

Reasoning, in one paragraph: the defect is in the native engine's log-open path and
in the log format, not in the managed wrapper (AR-01, AR-02, D-01 Â§6.3); no wrapper
measure can create a fact the format does not carry, and wrapper-side WAL parsing is
forbidden and would be untrustworthy (D-10 Â§5); the prior commission's rejected
designs are already disqualified on cost or on physical grounds (SC-015, SC-018);
the reference designs show that the missing property is a *boundary* property, not a
volume property, and that it is cheap to state and expensive to retrofit (D-07 Â§3);
and the estate is already positioned to upstream a precise, implementation-ready
proposal with receipts, which costs the qualification once instead of once per fork
(D-11).

**What A does not mean.** It does not authorise an implementation, an upstream
submission, a fork, a release or a consumer migration. It records the direction and
hands the decision to the owner, with the conditions that would change it (D-08 Â§7)
and the open questions that the owner must answer (D-12 Q-1â€¦Q-5).

## 5. Owner decisions requested

| # | Decision | Consequence |
|---|---|---|
| 1 | Is the R1 no-silent-loss obligation binding for LatticeDB? | selects between A and D (D-08 Â§7) |
| 2 | Approve the WAL v4 design direction of D-09 Â§3 for specification | opens Phase 1 of D-11 |
| 3 | Approve the ABI additions of D-10 Â§2.1 (A-1â€¦A-7), including the two new error codes | opens Phase 1.2 |
| 4 | Authorise, or decline, an upstream report package (the design plus the receipts) | opens or closes Phase 1.3 |
| 5 | Approve the conservative managed outcome contract (tri-state commit outcome) | opens Phase 0.4 |
| 6 | Note the storage-side constraints for Andirit's H1 execution (H1-C1â€¦C5, H1-P1â€¦P5) | informs the Andirit work packages; no action is requested here |
| 7 | Provide the source document defining F-S64W-01, or confirm that the identifier is out of estate | refines D-13 Â§1 |
| 8 | Decide whether the estate can perform device-level fault injection | sets the strength of the future power-loss claim (D-11 Phase 3.3) |

## 6. Evidence manifest

The machine-readable manifest of this commission's outputs â€” file paths, byte
lengths and SHA-256 hashes of every deliverable, receipt and ledger file â€” is at
`machine-readable/evidence-manifest.json`. The append-only execution record is
`LEDGER.md` with its machine-readable twin `machine-readable/ledger.jsonl`.

## 7. Closure statement

The investigation is complete against the commissioned scope. The remaining work is
either an owner decision (D-11, Â§5 above) or execution work that requires
authorisation this commission does not have (implementation, submission, release,
consumer remediation). **This commission stops here and awaits owner review.**
