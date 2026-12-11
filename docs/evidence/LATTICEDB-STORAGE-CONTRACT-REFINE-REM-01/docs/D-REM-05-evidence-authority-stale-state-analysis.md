# D-REM-05 â€” Evidence authority and stale-state analysis

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-05
**Basis:** REFINE-01 R-E1 (evidence append-only + monotonic count), R-E3 (stale evidence
detection via count + chain). Examined against admitted counterexamples CE-Q1-1,
CE-Q1-2.

## 1. Authority and durability of `ev_record_count`

### Where the expected evidence count originates

In the refined design (D-REF-05, D-REF-08), `ev_record_count` is a field in the
evidence file header (4096-byte block, offset 28). It is initialized to 0 at
database creation and incremented **atomically with each evidence record append**
during the commit protocol (D-REF-07 steps 4â€“6):

```
4. Append evidence record {acknowledged=0, ...} to P-wal.evidence
5. Update header: expected_record_count += 1; recompute header CRC
6. fsync(P-wal.evidence) â€” B2 (provisional)
7. Update same evidence record: acknowledged := 1; recompute record_crc
8. Update header CRC (count unchanged)
9. fsync(P-wal.evidence) â€” B3 (acknowledged)
```

The count is incremented at step 5 (before B2), so it reflects the number of
evidence records that have been **appended to the file**, regardless of their
`acknowledged` state. This means `ev_record_count` is a monotonic counter of
**appended records**, not acknowledged records.

### Can header and evidence file both be stale while mutually consistent?

Yes. Consider a backup/restore scenario (FC-3):
1. Backup takes snapshot at time T: evidence file has 100 records, header count=100
2. System continues: 10 more commits occur, evidence file has 110 records, header count=110
3. Restore from backup at T: evidence file has 100 records, header count=100
4. WAL may have advanced to 110 frames (if WAL was also restored from a different backup)

**Detection:** On open, recovery compares `ev_record_count` (from header) with
`actual_records = len(ev_records)` (from scanning the file). If header was
restored but file was not, or vice versa, the counts disagree â†’ REFUSED -21.

However, if **both** header and file are restored from the same older backup,
they are mutually consistent (both say 100) but **stale** relative to WAL (which
has 110 frames). This is the CE-Q1-1 stale evidence resurrection scenario.

### Can stale generation metadata validate stale evidence?

Yes, if both header and file are restored together from an older backup, the
generation number and record count are internally consistent. The only way to
detect this is by comparing against the WAL domain:

- If `ev_record_count < wal_frame_count` and there's no LEGACY_BOUNDARY record,
  the evidence is stale relative to WAL â†’ REFUSED -21 (R-E3)
- If `ev_gen != wal_gen` â†’ REFUSED -21 (generation mismatch, R-E3)

The two-domain cross-check (evidence vs WAL) is what detects coordinated but
stale state. A single domain alone cannot detect its own staleness.

### Can truncation followed by valid append conceal lost history?

**Scenario:** Evidence file truncated to 50 records (header count=50), then 10
new commits append 10 records (file now has 60 records, header count=60).

**Detection:** The original 50 records are preserved (truncation removed records
51â€“100). The new records 51â€“60 are appended after the truncated point. The chain
is continuous: record 50's `record_crc` = record 51's `prev_digest`. The header
count=60 matches actual records=60.

**Result:** The recovery boundary will be the max `acknowledged=1` frame among
the 60 records. If the truncated records 51â€“100 had `acknowledged=1`, they are
**permanently lost** from the evidence chain. The truncation is **not detectable**
by count or chain integrity alone.

**This is a fundamental limitation:** The evidence file is append-only, but
truncation followed by append can create a valid chain that omits history. The
only detection is if the truncated records contained `acknowledged=1` transactions
that are now missing from the chain â€” but the recovery function only checks that
the chain is valid, not that it contains all previously acknowledged transactions.

**Mitigation in R-E1:** The design requires that evidence file is **never
truncated** â€” it is append-only for the lifetime of a generation. Truncation
only occurs at generation switch (checkpoint), where the **full chain is copied**
to the new generation's evidence file (R-E2). If truncation occurs outside
checkpoint, it's an FC-3 event (partial external modification) and the
cross-domain check with WAL will detect it: WAL will have frames beyond the
evidence boundary â†’ REFUSED -21.

**Conclusion:** Truncation followed by append can conceal lost history **only if**
the WAL is also truncated/rolled back in a coordinated way (FC-4). Under
admitted FC-3 (single-member modification), the WAL retains the true history and
the cross-domain check detects the discrepancy.

### Is digest continuity sufficient under every admitted FC-1â€“FC-3 transformation?

| Transformation | Digest continuity alone sufficient? |
|---|---|
| FC-1 crash during append | Yes â€” partial record either durable or not; chain valid or broken |
| FC-1 crash during B2/B3 | Yes â€” `acknowledged` flag determines boundary |
| FC-2 bit flip in record | Yes â€” CRC detects |
| FC-2 bit flip in `prev_digest` | Yes â€” chain broken |
| FC-2 truncation + append (evidence only) | **No** â€” chain continuous but history lost |
| FC-3 evidence truncation only | **No** â€” but WAL cross-check detects |
| FC-3 WAL truncation only | **No** â€” but evidence cross-check detects (boundary frame missing) |
| FC-3 both truncated coordinated | **FC-4** â€” excluded |

**Conclusion:** Digest continuity is **not sufficient** for FC-2 evidence
truncation+append or FC-3 single-member truncation. The **two-domain cross-check**
(evidence count vs WAL frame count, generation agreement) is essential.

### Is a partially published metadata update an invalid state?

**Scenario:** Step 5 increments `ev_record_count` in header and recomputes CRC,
but crash occurs before B2 fsync. Header on media has count=N+1, but evidence
file only has N records (the new record not fsynced).

**Result:** On recovery, `ev_record_count` (from header) = N+1, but
`actual_records = len(ev_records)` = N â†’ count mismatch â†’ REFUSED -21.

This is correct behavior: a partially published metadata update is detected as
corruption. The state is not "invalid" â€” it's detected and refused.

## 2. Stale evidence detection (R-E3) analysis

### Stale-state combinations admitted vs excluded

| Stale state | Detection mechanism | Admitted? |
|---|---|---|
| Evidence file older backup, WAL current | `ev_record_count < wal_frame_count` â†’ REFUSED | Yes (FC-3) |
| Evidence file current, WAL older backup | `ev_record_count > wal_frame_count` â†’ REFUSED (boundary frame missing) | Yes (FC-3) |
| Both older backup, same generation | Cross-domain count agreement, but both stale â†’ **NOT DETECTED** by two-domain check | **FC-4** (coordinated rollback) |
| Evidence generation older, WAL current | `ev_gen != wal_gen` â†’ REFUSED | Yes (FC-3) |
| Evidence current, WAL generation older | `ev_gen != wal_gen` â†’ REFUSED | Yes (FC-3) |
| Generation reuse (same gen, older evidence) | `ev_record_count` mismatch or chain gap â†’ REFUSED | Yes (FC-3) |

**Critical gap:** Coordinated rollback of both evidence and WAL to an older
consistent state (FC-4) is **not detected**. This is explicitly excluded per
INV-01 D-15 Â§2.1 and SC-017. The design does not claim to detect FC-4.

### Generation identity vs evidence identity

The evidence header carries both `generation` and `expected_record_count`.
Generation identity is bound to the WAL header's `generation`. Evidence identity
is the chain of `prev_digest` links. Both must agree for a valid state:

- `ev_gen == wal_gen` (generation agreement)
- `ev_record_count == len(ev_records)` (count agreement)
- `chain_intact(ev_records)` (chain integrity)

A stale evidence file that matches the current WAL generation but has a lower
record count is detected. A stale evidence file that has been "padded" with
valid-looking records to match the count would need to forge the chain digests,
which requires CRC32C collision (outside FC-2 model).

## 3. Assessment of R-E1 and R-E3 against admitted counterexamples

| Counterexample | R-E1/R-E3 prevention |
|---|---|
| **CE-Q1-1** Stale evidence resurrection | `ev_record_count` mismatch (restored count < current WAL frames) â†’ REFUSED -21 |
| **CE-Q1-2** Truncated evidence + new commits | If truncation external (FC-3): `ev_record_count` < WAL frames â†’ REFUSED. If truncation part of checkpoint (R-E2): full chain copied, no truncation. |

**Assessment:** R-E1 and R-E3 correctly prevent CE-Q1-1 and CE-Q1-2 **within the
admitted FC-1..FC-3 failure model**. The fundamental limitation is FC-4
coordinated rollback, which is explicitly excluded.

## 4. Specification defects identified

1. **`ev_record_count` semantics:** The header field is named
   `expected_record_count` but actually tracks **appended records**, not
   "expected" records. Renaming to `appended_record_count` would be clearer.

2. **Truncation detection at generation switch:** The design relies on
   "evidence file is never truncated outside checkpoint." This is a protocol
   requirement, not mechanically enforced. An implementation bug that truncates
   the evidence file would violate R-E1. The specification should state that
   any truncation outside the defined checkpoint protocol is a protocol
   violation and must be detected as corruption.

3. **FC-4 boundary:** The design correctly detects all FC-1..FC-3 stale-state
   combinations. FC-4 coordinated rollback is explicitly excluded. This
   boundary must be clearly documented in the normative contract.