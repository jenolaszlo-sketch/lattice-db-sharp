# D-REF-03 â€” Counterexample-to-remediation traceability matrix

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-03
**Basis:** D-REF-01 (admitted counterexamples), D-REF-02 (revised obligations).

## 1. Matrix

| Counterexample | Type | Requirements violated | Remediation | Refined obligation | Verification |
|---|---|---|---|---|---|
| **CE-Q1-1**<br>Stale evidence resurrection / generation reuse | Evidence lifecycle | R1, O-1, O-2 | 1. Evidence file header includes `expected_record_count` (monotonic)<br>2. Generation switch carries forward full chain<br>3. Recovery refuses if `ev_record_count < expected` or chain doesn't connect to prior generation's final record | R-E1, R-E2, R-E3 | Q01 cases: generation mismatch, evidence rollback, stale resurrection all REFUSED |
| **CE-Q1-2**<br>Truncated evidence + new commits | Evidence lifecycle | R1, O-1, O-2 | 1. `ev_record_count` monotonically increasing in durable header<br>2. Recovery refuses if `ev_record_count < wal_frame_count` (or expected)<br>3. Evidence file append-only â€” no truncation | R-E1 | Q01 case: truncated evidence + new commits REFUSED |
| **CE-Q2-1**<br>Linearization ambiguity (steps 6â€“8 identical durable state) | Commit protocol | O-6 | 1. Evidence record has `acknowledged: Bool` field<br>2. Step 6: write record with `acknowledged=false`; fsync<br>3. Step 8: update record to `acknowledged=true`; fsync (or separate ack record)<br>4. Recovery boundary = max frame with `acknowledged=true` | R-E5 | Q02 cases: crash at step 6 â†’ boundary excludes unacked; crash at step 8 â†’ boundary includes acked |
| **CE-Q3-1**<br>Checkpoint generation switch loses history | Checkpoint lifecycle | R1, O-1, O-5, O-8 | 1. Checkpoint writes new data image + new WAL header (gen+1)<br>2. Evidence file for new gen starts with **copy of full prior evidence chain** + genesis record<br>3. Chain remains unbroken; `prev_digest` links across generations<br>4. Recovery on new gen sees complete chain â†’ correct boundary | R-E2 | Q03 cases: checkpoint switch, repeated recovery both COMPLETE with full history |
| **CE-Q3-2**<br>Migration v3â†’v4 incomplete treated as complete | Migration lifecycle | R1, O-7 | 1. Migration creates evidence file, writes `legacy_boundary` record:<br>   `{type: LEGACY_BOUNDARY, legacy_frame_count: N, legacy_boundary_status: UNCERTIFIED, prev_digest: 0}`<br>2. Then writes genesis v4 record<br>3. Recovery: if only LEGACY_BOUNDARY present â†’ verdict `complete=LEGACY-UNCERTIFIED`, refuses writable; if v4 records follow â†’ `complete=TRUE` for v4 prefix | R-E4 | Q03 cases: migration incomplete â†’ LEGACY-UNCERTIFIED; migration complete â†’ full history |
| **CE-Q3-3**<br>Repeated recovery not idempotent after switch | Recovery lifecycle | O-5, S-02 | 1. Evidence carry-forward (R-E2) makes recovery idempotent<br>2. Generation switch is atomic: new gen evidence written completely before WAL header updated<br>3. Recovery reads whichever generation is current; both have complete chain | R-E2, R-E6 | Q03 cases: repeated recovery after switch yields same COMPLETE verdict |

## 2. Remediation verification checklist

| Remediation | Must be implemented in | Tested in experiment |
|---|---|---|
| Evidence append-only + monotonic count | Evidence file format (header + records) | Q01, Q05 |
| Generation carry-forward of evidence chain | Checkpoint protocol | Q03 |
| Stale evidence detection (count + chain) | Recovery algorithm | Q01, Q04 |
| Acknowledged flag in evidence record | Commit protocol | Q02 |
| Legacy boundary record type | Migration protocol | Q03, Q06 |
| Recovery idempotence across lifecycle | Recovery algorithm | Q03, Q06 |

## 3. Cross-cutting impact

| Area | Impact of remediations |
|---|---|
| **Evidence file format** | Header: `expected_record_count` (monotonic); Records: add `acknowledged: Bool`; New record type: `LEGACY_BOUNDARY` |
| **Commit protocol** | 3 fsyncs per commit (WAL, evidence=false, evidence=true) â€” or batched with reported coarsening |
| **Checkpoint protocol** | Must copy full evidence chain (or verified summary) to new generation |
| **Migration protocol** | Explicit legacy boundary record; migration incomplete = refusal |
| **Recovery algorithm** | Boundary = max frame with `acknowledged=true`; check monotonic count; check chain continuity across generations; handle LEGACY_BOUNDARY verdict |
| **Cost** | +1 fsync per commit (for acknowledged flag); evidence growth unchanged (96B + 1B flag); checkpoint carries evidence (negligible) |

## 4. No new assumptions introduced

All remediations use only:
- Existing two-domain evidence (WAL + evidence file)
- Existing fsync barriers (E1â€“E3)
- Existing CRC32C chain
- No external anchors, no device-level assumptions beyond E1â€“E7
- No FC-4 detection claims