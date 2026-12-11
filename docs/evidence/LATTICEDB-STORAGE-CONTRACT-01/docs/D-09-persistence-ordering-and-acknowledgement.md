# D-09 â€” Persistence ordering and acknowledgement semantics

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-09
**Basis:** D-06 Â§3/Â§6, D-07 Â§5/Â§6, INV-01 D-09 Â§3.2, S-01, SC-020â€¦SC-022.

## 1. Commit barrier sequence (normative)

For each transaction, in order, with no reordering across an fsync barrier:

```
1. append txn_commit frame to P-wal            (buffered)
2. write WAL header (frame_count advisory)      (buffered)
3. fsync(P-wal)                                 â† barrier B1 (payload durable)
4. append evidence record {generation, frame_number, lsn, txn_id, prev_digest}
   to P-wal.evidence                            (buffered)
5. fsync(P-wal.evidence)                        â† barrier B2 (boundary durable)
6. return DURABLE_SUCCESS to the application
```

- Step 5 MUST NOT be reordered before step 3: "evidence exists" MUST imply
  "the frame it names existed and was durable" (D-06 Â§3).
- The acknowledgement (step 6) MUST follow B2, never B1 alone.
- A checkpoint is never required for acknowledgement (S-01).

## 2. Acknowledgement semantics (tri-state, O-6)

| Outcome | Condition | Contract |
|---|---|---|
| `DURABLE_SUCCESS` | B1 and B2 both returned success | recovery MUST preserve the transaction's effects (INV-1); it appears exactly once, in order |
| `KNOWN_FAILURE` | failure before step 4 (or evidence write known-failed) | transaction MUST NOT appear in recovery; MUST NOT be reported as "rolled back" unless non-commit is proven |
| `UNKNOWN` | exception/error between step 4 and step 6, or B2 outcome unknown | the transaction MAY be durable; writer is poisoned; the outcome MUST be reported as `UNKNOWN` with a query-by-token on a fresh authoritative inspection (S-01); MUST NOT be reported as rolled back (SC-020/SC-021) |

The engine MUST NOT infer rollback from a crash or an error (no arbitrary
rollback claim â€” D-03 Â§4).

## 3. Durability ordering guarantees

| Guarantee | Class | Basis |
|---|---|---|
| After DURABLE_SUCCESS, recovery under FC-1 (incl. power loss) returns at least the acknowledged prefix, provided E1â€“E3 hold | environmental (E1â€“E3) | barriers B1/B2 + two-domain evidence; device-level qualification Q-DEV still required (SC-014) |
| Under FC-2/FC-3 (no barrier assumption at all), recovery returns the complete acknowledged history or refuses â€” never silent loss | **unconditional** | boundary is a recorded fact in a separate unit; verdict rules D-10 |
| Frame beyond B after a crash before B2 is ignorable, and its commit was never acknowledged | unconditional | barrier ordering |
| Data-file image protection against torn flush | environmental (E1â€“E3) | existing `-journal` double-write retained (AR-08) |

## 4. Batching option (MAY, with explicit coarsening)

Evidence records MAY be batched (one evidence record per group of commits,
fsync once per batch) â€” this trades boundary granularity for throughput. If
batched, the contract MUST state that DURABLE_SUCCESS covers the whole batch
and that recovery granularity is the batch; the coarseness MUST be reported in
the verdict, never hidden (INV-1 wording rules, D-07 Â§12).

## 5. Write amplification of the design

Per acknowledged commit: 1 frame append (â‰¤ 4096 B) + 1 evidence record
(96 B) + **2 fsyncs**. No full-image writes, no in-place rewrites (contrast
ALT-4, SC-018). See D-12 for the full cost model.
