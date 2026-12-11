# D-QUAL-10 â€” Legacy migration assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-10
**Basis:** Q06 results, INV-01 O-7, D-11, CE-Q3-2.

## 1. Legacy v3 admission

**Current ALT-2 (A10):** v3 families (no evidence file) open read-only with
`complete=CANNOT-CERTIFY`. Writable open warns.

**Model result:** v3 family (evidence_present=False) â†’ Recovery returns REFUSED `-21`
(UNKNOWN_BOUNDARY). This is **correct behavior** â€” it refuses rather than
silently accepting. The verdict `complete=CANNOT-CERTIFY` maps to refusal in
the recovery algorithm, which is stronger (fail-closed).

**Assessment:** PASS. The model correctly refuses v3 families. The managed
wrapper must translate `-21` into the appropriate consumer-facing verdict.

## 2. v3 engine on v4 family

**ALT-2 claim:** v3 engine MUST refuse `-24` (UNSUPPORTED_VERSION) on v4
family.

**Model limitation:** Our model doesn't simulate v3 engine. But the design
requirement is clear: v3 engine ignores evidence file, serves shorter history â†’
silent loss. The `-24` refusal is a **design requirement**, not a model
property. Implementation must enforce version check at open.

## 3. Migration v3â†’v4 (CE-Q3-2)

**Scenario:** Migration creates evidence file but writes 0 records while WAL has
3 legacy frames. `ev_record_count=0`.

**Model result:** Recovery returns COMPLETE with boundary=-1, `replayed=[]`.
All 3 legacy transactions silently lost.

**Design contradiction:**
- D-11: "migration marks the legacy prefix uncertified until the first v4
  commit" â†’ implies migration should NOT return complete history for legacy.
- D-10 Recovery algorithm: `ev_record_count=0` â†’ returns COMPLETE with
  boundary=-1 â†’ silently accepts empty history.

**Resolution required:** The migration must either:
1. Write a **legacy boundary evidence record** that explicitly marks the
   pre-migration prefix as `CANNOT-CERTIFY` (boundary=last_legacy_frame, but
   verdict `complete=LEGACY-UNCERTIFIED`), OR
2. Write **no evidence records** but have the recovery algorithm treat
   `ev_record_count=0` with `evidence_present=True` and `wal_frame_count>0`
   as REFUSED `-21` (migration incomplete), OR
3. Write a complete evidence chain for legacy frames (if their acknowledgement
   can be independently established â€” which it cannot for v3).

**Recommendation:** Option 1 is most consistent with O-7. The recovery algorithm
must distinguish "empty evidence because no commits" from "empty evidence
because migration incomplete".

## 4. Completeness separation

The commission requires: **separate completeness relative to migration baseline
from completeness of historical acknowledgements.**

- **Migration baseline completeness:** all transactions acknowledged *after*
  migration are certified by v4 evidence.
- **Historical acknowledgement completeness:** transactions acknowledged
  *before* migration under v3 â€” **cannot be certified** (AR-02: v3 has no
  positive durable boundary proof).

The current design conflates these. The evidence record must carry a flag or
the verdict must distinguish:
- `complete=TRUE` â€” all acknowledged transactions preserved (v4 only)
- `complete=LEGACY-UNCERTIFIED` â€” pre-migration prefix not certified
- `complete=FALSE` â€” known incomplete (refusal)

## 5. Downgrade behavior

**ALT-2 A11:** v4â†’v3 downgrade not supported for writable use (`-24`). Read-only
inspection permitted with `CANNOT-CERTIFY`.

**Assessment:** Correct and consistent. The version check at open enforces this.

## 5. Summary

| Aspect | Status |
|---|---|
| Legacy v3 admission | PASS (refuses `-21`) |
| v3 engine on v4 | DESIGN REQUIREMENT (`-24` refusal) |
| Migration v3â†’v4 | **FAIL** (CE-Q3-2: silent loss; design contradiction) |
| Completeness separation | NOT IMPLEMENTED in recovery algorithm |
| Downgrade | PASS (design requirement) |

**Required refinement:** Migration must write a legacy boundary record and the
recovery algorithm must distinguish migration states from genuine empty history.