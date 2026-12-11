# D-QUAL-15 â€” Implementation readiness recommendation

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-15

## 1. Recommendation

**NOT READY FOR IMPLEMENTATION.**

The ALT-2 design as specified in CONTRACT-01 has **material counterexamples**
that violate binding requirements R1, O-1, O-2, O-5, O-6, O-7 within the
declared failure model. These are not minor clarifications â€” they are
architectural gaps requiring design refinement.

## 2. Required design refinements (from D-QUAL-14)

| Refinement | Description | Priority |
|---|---|---|
| **R1** Carry evidence forward across generation switches | Checkpoint must preserve full evidence chain or use two-phase switch with old-generation reference. | BLOCKER |
| **R2** Detect and refuse evidence truncation | Evidence header must include monotonic record count; recovery must refuse if `ev_record_count < expected` or chain broken. | BLOCKER |
| **R3** Migration must write legacy boundary record | Migration creates evidence record marking pre-migration prefix `LEGACY-UNCERTIFIED`; recovery treats this as special verdict. | BLOCKER |
| **R4** Make DURABLE_SUCCESS linearization point durable | Add `acknowledged: Bool` to evidence record, or make step 8 part of durable state (e.g., evidence fsync *is* the ack). | BLOCKER |
| **R5** Specify evidence compaction/truncation protocol | Evidence file must be append-only or carry forward chain; no silent truncation. | BLOCKER |
| **R6** Specify platform read-only flags for O-3 | Document `O_NOATIME` (POSIX) / `FILE_READ_DATA` (Windows) requirements. | HIGH |
| **R7** Device-level fault injection (Q-DEV) | Required before any power-loss durability claim (Q-2, Q-QUAL-8). | HIGH |

## 3. What works (can be retained)

- Two-domain boundary evidence concept (WAL + separate evidence file)
- Pure-function recovery algorithm with three-verdict model
- Generation cross-check and chain validation
- Tri-state commit semantics (once linearization fixed)
- Error taxonomy -20..-25
- Refusal-before-mutation at algorithm level
- Legacy v3 admission as REFUSED (fail-closed)
- FC-4 explicitly excluded (correct)

## 4. Next steps

1. **Design refinement commission** to address R1â€“R5.
2. **Re-qualification** after refinement.
3. **Device-level fault injection capability** (Q-DEV) before any FC-1 claim.
4. **Implementation** only after qualification disposition A.

## 5. Constraints honored

No implementation, no source changes, no finding closure, no upstream
submission, no package publication, no Andirit modifications. Source baselines
verified untouched:
- LatticeDBSharp: `7b90961`
- Recovery worktree: `40fc5b4`
- Upstream: `ce4d672`
- INV-01 evidence: `71c9104`
- CONTRACT-01 design: `9e0c4d8`