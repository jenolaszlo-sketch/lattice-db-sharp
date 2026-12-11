# D-04 â€” Candidate architecture comparison

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-04
**Basis:** INV-01 D-08 (options Aâ€“D), D-09 (recommended direction Â§3), FINDINGS-REGISTER
(SC-015â€¦SC-019), admitted E-NEW-A receipts, commission text Â§4.
**Rule:** alternatives are compared against R1 + O-1â€¦O-8, then the recommendation is
selected. The previously investigated **two-domain receipt approach** (commit
evidence split across two independently checksummed units: the WAL header's
generation field and a separate boundary-evidence file) is evaluated as ALT-2;
its exact mechanism is **not** assumed pre-approved â€” it is compared on merits.

## 1. Candidates

| Id | Architecture | One-line description |
|---|---|---|
| ALT-1 | **Single-domain boundary** | newest-durable boundary recorded only in the WAL header (as a `synced_frames`-style field), like today |
| ALT-2 | **Two-domain boundary receipts** | boundary named by a record in a *separate* evidence file (`<path>-wal.evidence`), cross-checked against the WAL header generation â€” payload and its proof live in different units |
| ALT-3 | **Dual-slot in one 4 KiB unit** | two alternating slots inside the single 4 KiB header block (the rejected DUAL design, `42f3eb7`) |
| ALT-4 | **Full-image reference protocol** | every commit also writes a full consistent image to a reference file (the rejected FULL design, SC-016â€¦SC-019) |
| ALT-5 | **Managed-track only** | no format change; the wrapper reports tri-state outcomes and warns (INV-01 D-09 Â§4) |
| ALT-6 | **External high-water mark** | an anchor outside the family (separate file/device/service) records the acknowledged frontier |

## 2. Assessment matrix

Criteria per commission Â§4: sufficiency for R1 and O-1â€¦O-8 Â· crash consistency Â·
persistence ordering Â· independence of commitment evidence Â· failure-domain
assumptions Â· recovery determinism Â· performance/write amplification Â· format
impact Â· compatibility/migration Â· native complexity Â· operational burden Â·
testability Â· FC-1â€¦FC-4 behaviour.

| Criterion | ALT-1 | ALT-2 | ALT-3 | ALT-4 | ALT-5 | ALT-6 |
|---|---|---|---|---|---|---|
| R1 (no silent loss under FC-2/FC-3) | âœ— count-lowered (`count`) obeys the field; `absent` WAL removes the only evidence â†’ silent loss (AR-01, AR-03) | âœ“ boundary survives single-member loss; disagreement â†’ refusal | âœ— 21/59 combos silently lost (SC-015): both slots share one unit, a torn 4 KiB write kills both | âœ“ by construction | âœ— no R1 mechanism at all | âœ“ strongest, but needs the external anchor to survive FC-4 |
| O-1 committed boundary | âœ— AR-02: field excludes its own frame; no positive proof | âœ“ record names {lsn, frame, txn, generation, prev-digest} | ~ | âœ“ | âœ— | âœ“ |
| Crash consistency (FC-1) | âœ“/âœ— as today | âœ“ with 2 barriers/txn | âœ— | âœ“ | n/a | âœ“ |
| Independence of commitment evidence | âœ— same file as payload | âœ“ separate unit, own CRC, own generation | âœ— same unit | âœ“ separate file | âœ— none | âœ“ fully independent |
| FC-3 (partial external modification) | âœ— `absent` case = silent loss | âœ“ WAL-removed â‡’ evidence still present â‡’ disagreement â‡’ refusal; evidence-removed â‡’ header generation vs missing evidence â‡’ refusal | âœ— single unit | âœ“ | âœ— | âœ“ |
| FC-4 (whole-family rollback) | âœ— | âœ— **explicitly not claimed** (SC-017) | âœ— | âœ— | âœ— | âœ“ only ALT-6 addresses FC-4, and only if the anchor is outside the rolled-back set â€” out of this commission's scope |
| Recovery determinism | ~ depends on tail shape (AR-04) | âœ“ verdict from named boundary, not tail shape | âœ— history-dependent | âœ“ | n/a | âœ“ |
| Performance / write amplification | 1 fsync/txn (today) | 2 fsync/txn + ~96 B record/txn | 1 fsync/txn | ~1 GiB write per 1 KiB update (SC-018), 3 barriers/txn | 0 | +1 external sync/txn |
| Format impact | none | WAL v4 + new sidecar; header unchanged otherwise | WAL v4 dual-slot | new reference format | none | external dependency |
| Compatibility / migration | n/a | legacy v2/v3 read-only admission with stated limits (D-11) | legacy readable | n/a | n/a | n/a |
| Native complexity | none | low (one append+sync of a small record; recovery adds a cross-check) | medium | high | none | medium + ops dependency |
| Operational burden | none | +1 small file per store; included in backup/copy guidance | none | prohibitive | none | anchor must be backed up, monitored |
| Testability | poor (tail-shape dependent) | âœ“ byte-level fault injection fully covers the decision logic | âœ— | âœ“ but slow | n/a | needs anchor fault injection |

## 3. Verdicts

- **ALT-1 rejected** â€” it is the current defect: AR-01/AR-02/AR-03 are precisely the
  failure modes of a single-domain boundary.
- **ALT-3 rejected** â€” SC-015: a dual slot inside one 4 KiB block is not two
  failure domains; a torn block write destroys both slots. Independence requires
  *separate units*, not two offsets in one unit.
- **ALT-4 rejected on cost** â€” SC-016â€¦SC-019: model-passing but ~1 GiB written per
  1 KiB update and 3 barriers per transaction is disproportionate for a boundary
  problem; also destroys the incremental-log recovery property.
- **ALT-5 rejected as the sole mechanism** â€” it cannot satisfy R1 (the native open
  still silently loses acknowledged transactions); retained as the *outcome
  wording* layer on top of any native fix (O-6), exactly as INV-01 D-09 Â§4.
- **ALT-6 rejected for this commission's scope, recorded as the FC-4 remedy** â€”
  it is the only design that detects coordinated whole-family rollback, but it
  requires independently trusted external evidence (SC-017), which the commission
  text forbids claiming without such evidence. D-14 carries it as residual
  qualification R-EXT.
- **ALT-2 selected** â€” the two-domain receipt approach, *evaluated and selected
  here on merits*, not assumed approved. It is the cheapest design that makes
  every FC-2/FC-3 trace either recover completely or refuse (R1), with a
  deterministic, tail-shape-independent verdict (O-1, AR-04), at the cost of one
  extra fsync per commit.

## 4. Selection statement

**Recommended architecture: ALT-2** â€” a native, upstream-owned, two-domain
boundary-evidence extension of the existing WAL (WAL v4), with the existing
`-journal` double-write retained for data-file tear protection (AR-08), the
generation switch for retirement (AR-10), and the managed tri-state outcome
contract (ALT-5's wording) as the API surface. Full normative definition in
D-06â€¦D-11.
