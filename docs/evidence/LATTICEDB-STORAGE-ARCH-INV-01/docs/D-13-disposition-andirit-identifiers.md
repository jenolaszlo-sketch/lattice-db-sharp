# D-13 â€” Disposition of F-S64W-01, R1-04 and H1

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-13
**Purpose:** state, for each of the three identifiers the commission was asked to
dispose of, what it is, what this investigation can say about it, and what remains
open. No identifier is closed here that the evidence does not close.

## 1. F-S64W-01

### 1.1 Authoritative definition

**Not located.** Searches performed in this commission (ledger L-004):

| Search | Result |
|---|---|
| All local Andirit checkouts and work directories (`.delta-s64-work\source`, `ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01`, `andirit-consolidation-readme-01`, `andirit-s63-run`) | no occurrence of `F-S64W` |
| Upstream repository trees: `main` (`99b04c0eâ€¦`), `decisions/s64-entry-01-r1` (`1776ea8câ€¦`), `codex/andirit-s64-entry-01` (`870b600aâ€¦`) | no document defining the identifier; the S6.4 documents define `F-S64E-01â€¦05`, `F-S64R-01â€¦02` and `R1-01â€¦R1-06`, and no `F-S64W-*` |
| The web | no usable result |

The nearest local artefacts are the **test cases** `W-01â€¦W-10` of the Andirit
S6.4 OCC-ID delta investigation (`ANDIRIT-CI1A-S2.6-WP-S64-OCC-ID-DELTA-INV-01/harness/EXPECTATIONS.md`,
`harness/wal.py:75`), which exercise the WAL behaviour of the local store. The
identifier `F-S64W-01` may denote a finding raised from those cases, but **no
document in this estate says so**, and this investigation does not assert it.

### 1.2 Disposition

**Disposition: OPEN â€” identifier unresolved; mechanism class assessed conditionally.**

This investigation does not close F-S64W-01 and does not claim to know what it
says. What it can state is bounded and useful:

> If F-S64W-01 denotes the class of defect characterised in D-03 and D-04 â€” a
> silently lost acknowledged transaction after a post-acknowledgement alteration of
> the store's files, or a read-only open that does not represent the acknowledged
> history â€” then this investigation **confirms the mechanism** on both native
> revisions in scope (P15 and U18), with source citations and fresh receipts
> (E-NEW-A), and **proposes** the closure direction (D-09).

The three specific facts a finding in that class would rest on, each proved:

| Fact | Evidence |
|---|---|
| An acknowledged transaction can be silently absent after the store's files are altered, in both the published 0.3.0 baseline and upstream v0.18.1 | D-04 Â§3 rows F-D1â€¦F-D4; E-NEW-A receipts `single half/frame/count/absent rw` |
| A read-only open on the published 0.3.0 baseline does not represent the acknowledged history, while a read-only open on v0.18.1 does | D-06 Â§2; E-NEW-A `single intact ro` on both artifacts |
| The cause is in the native engine's log-open path, not in the managed wrapper | D-01 Â§6.3 (`wal.zig:423`/`571` scan bound, `wal.zig:591-601` trim rule, patch lines 30-43) |

### 1.3 What is required to close it properly

1. The source document that defines F-S64W-01 (an Andirit branch, review record or
   owner decision that is not in this estate).
2. If the definition turns out to be narrower than the class above â€” for example,
   a specific WAL case such as `W-01`â€¦`W-10` â€” the narrow reading must be tested
   directly; the mechanism analysis in D-01/D-04 then becomes supporting material
   rather than the finding itself.
3. Closure, when it comes, must state whether the finding is closed by the native
   design (D-09), by a consumer-side control, or by an accepted limitation.

### 1.4 Explicitly not claimed

This commission does **not** claim that F-S64W-01 is about LatticeDB storage
durability, does not claim to have reproduced it, and does not use it as evidence
for any conclusion. The architectural conclusions stand on their own citations and
receipts (D-12 CH-12).

## 2. R1-04

### 2.1 Authoritative definition

`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-R1.md` Â§6 "Findings and gates",
branch `decisions/s64-entry-01-r1`, commit `1776ea8ca12ba54dc85e817484711663480569a2`
(fetched and read in this commission):

> | R1-04 | H1 stores not exercised in re-entry |

Context from the same document: the S6.4 re-entry is "supported with outstanding
requirements"; `DF-1`/`F-S64E-03` remain open; `F-S64E-04` is partially discharged
with "C4 occurrence ledger and H1 execution outstanding"; the remaining
implementation is the proposed `ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01`, which includes
"H1 historical copy checks".

### 2.2 What it is

R1-04 is an **open re-entry gate item in Andirit's S6.4 work package**: the H1
store set was not exercised during the S6.4 re-entry. It is an evidence-completeness
item, not a storage defect and not a LatticeDB requirement.

### 2.3 Disposition

**Disposition: OPEN â€” not closable by this commission; applicability constraints supplied.**

This commission cannot close R1-04: closing it requires *executing* the H1 stores
in Andirit's D3 campaign, which is Andirit's scope and which the commission is
forbidden from entering (no downstream remediation). What this investigation can
and does contribute is the storage-side applicability constraint that an H1
execution must satisfy, so that the H1 run is not qualified against an engine
behaviour nobody wrote down:

| # | Constraint for the H1 execution | Source |
|---|---|---|
| H1-C1 | Each H1 case must name **which frame position** it damages and **which verdict** it expects. Today the distinction is decisive and undocumented: damage to an early frame is refused (`-3`), damage to the newest frame is silently trimmed and the acknowledged history is lost. | D-04 Â§3 rows F-D1 vs F-D5/F-D6; E-NEW-A `single checksum` vs `multi checksum` on v0.18.1 |
| H1-C2 | A refusal must be expected to be side-effect free. On the v0.18.1 lineage the refused **writable** path still advances the `-journal` member's modification time. An H1 control that asserts "the family is unchanged after a refusal" must use the read-only path (or accept the journal touch). | D-06 Â§3; E-NEW-A `multi checksum rw` |
| H1-C3 | A read-only inspection of an H1 store is authoritative only on a build with the overlay replay path. On the published 0.3.0 lineage a read-only open never replays the log, so an H1 pre-REM readability check that relies on read-only access would be reading the checkpoint, not the store. | D-06 Â§2; D-01 Â§7 |
| H1-C4 | The store used by H1 must be copied before any writable open: a writable open trims, truncates, checkpoints and rewrites the family, and on v0.18.1 it also deletes bytes past a lowered count. | D-01 Â§6.3; SC-008 |
| H1-C5 | An H1 verdict must be derived from the engine's own classification. The wrapper must not parse the WAL; where the engine cannot distinguish "complete" from "unknown boundary" (every pre-v4 log), the correct outcome is a reported unknown, not a pass. | D-10 Â§5; D-09 Â§3.3 |

H1-C5 is the substantive one: it says that an H1 run against any current engine
must record an **honest verdict**, and that a pre-v4 store cannot produce a
"history complete" verdict at all. If Andirit's H1 expectations assume such a
verdict, that expectation needs revision or the engine needs the v4 boundary
first.

### 2.4 What would close R1-04

Andirit's `ANDIRIT-CI1A-S2.6-WP-S64-IMPL-01` executing the H1 stores with the
constraints above, followed by its independent qualification. Nothing in this
commission substitutes for that execution.

## 3. H1

### 3.1 Authoritative definition

`docs/reviews/ANDIRIT-CI1A-S2.6-WP-S64-ENTRY-01-traceability-matrix.md` line 29
(local copy: `.delta-s64-work\source\docs\reviews\â€¦`):

> **H1 Â· SQ-04 authenticated prior-writer sets** â€” Historical graph-only schema-2
> readability and pre-REM refusal controls. Use the manifest-bound graph-only DB and
> pre-REM DB/WAL only as disposable copies, following the exact provenance
> instructions. Retain the prior codec exclusions. H1 is neither a source-project
> substitute nor a new D5 campaign.

### 3.2 What it is

H1 is a **fixture and control set** for Andirit's S6.4: an authenticated
prior-writer set consisting of a historical graph-only (schema-2) database and the
pre-REM database/WAL, to be used only as disposable copies, with two controls â€”
historical readability and refusal of pre-REM states.

### 3.3 Disposition

**Disposition: OPEN â€” out of this commission's scope; storage-side preconditions supplied.**

H1 is a consumer-side fixture requirement, not a LatticeDB requirement, and the
commission cannot execute it (no downstream remediation; no access to Andirit's
authoritative fixtures and provenance instructions). The storage-side preconditions
that follow from this investigation:

| # | Precondition | Why it matters for H1 |
|---|---|---|
| H1-P1 | The H1 fixture's WAL is a **pre-v4 log**. Its durable boundary is therefore **unknown**: no engine can prove which prefix of it was durable when it was acknowledged. | H1's "historical graph-only schema-2 readability" control can legitimately be a *readability* control, but it cannot also be a *completeness* control on any current engine. Any expectation of completeness must be stated as an unknown boundary. |
| H1-P2 | The pre-REM refusal control is a control over the **engine's refusal behaviour**, and the refusal class depends on the frame position (D-04 Â§3). | The control must specify the frame position and the expected verdict; "the engine refuses" is not a sufficient expectation, because the newest-frame class is refused on one revision and silently trimmed on another. |
| H1-P3 | The fixture must be copied before any writable open. | A writable open rewrites the family and can delete the very bytes the control is about (SC-008; D-01 Â§6.3). The traceability matrix already requires disposable copies; this commission adds the reason. |
| H1-P4 | The refusal path must be chosen so that it does not write (read-only / overlay path where available). | The refused writable path on the v0.18.1 lineage touches the `-journal` member (D-06 Â§3), which would violate a "the family is unchanged" control even though the content is identical. |
| H1-P5 | The verdict must come from the engine. | The wrapper must not parse the pre-REM WAL to decide whether the pre-REM state is refused; D-10 Â§5 and the commission constraints both forbid it, and the engine's own classification is the only authority (A-1â€¦A-3 of D-10). |

### 3.4 What would close H1

Andirit's execution of the H1 controls against the manifest-bound disposable copies,
with the preconditions above, qualified independently. The storage facts this
commission contributes are the preconditions, not the execution.

## 4. Summary

| Identifier | Kind | Disposition | Closable here? | Contribution of this commission |
|---|---|---|---|---|
| F-S64W-01 | finding identifier (definition unknown) | **OPEN â€” unresolved identifier** | no | mechanism class assessed conditionally, with citations and receipts; no claim about the identifier's meaning |
| R1-04 | Andirit re-entry gate item | **OPEN** | no | five storage-side applicability constraints for the eventual H1 execution (H1-C1â€¦C5) |
| H1 | Andirit fixture/control set | **OPEN â€” out of scope** | no | five storage-side preconditions (H1-P1â€¦P5), including that a pre-v4 store cannot yield a completeness verdict at all |

The single most useful sentence this commission can offer to the Andirit side is
H1-P1: **a historical store's WAL has no provable durable boundary on any current
engine, so a historical-readability control must not be qualified as a
history-completeness control.**
