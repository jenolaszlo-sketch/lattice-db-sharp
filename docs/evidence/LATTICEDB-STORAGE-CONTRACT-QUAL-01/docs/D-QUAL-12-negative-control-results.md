# D-QUAL-12 â€” Negative-control results

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-12
**Basis:** NEGATIVE_CONTROLS in `e-qual-01-results.json`.

## 1. Purpose

Negative controls deliberately weaken the qualification framework to prove it
detects known defects. Each control introduces a specific defect and verifies
that the correct model diverges from the weakened model.

## 2. Results

| Control | Defect introduced | Correct model | Weakened model | Detected? |
|---|---|---|---|---|
| **NC1** | Accept broken evidence chain (skip `chain_intact`) | REFUSED `-20` | COMPLETE (accepts broken chain) | **YES** â€” correct refuses, weak passes |
| **NC2** | Accept evidence before WAL fsync (evidence present, wal_frame_count=0) | REFUSED `-20` (missing frames) | COMPLETE | **YES** â€” correct refuses |
| **NC3** | Skip generation validation (`ev_gen != wal_gen` accepted) | REFUSED `-21` | COMPLETE | **YES** â€” correct refuses |
| **NC4** | Accept truncated evidence (use valid prefix of broken chain) | REFUSED `-20` | COMPLETE (uses prefix) | **YES** â€” correct refuses |
| **NC5** | Mutation in refusal path | N/A (pure function) | N/A | N/A â€” algorithm is pure |
| **NC6** | Writer poisoning bypass | N/A (model) | N/A | N/A â€” model doesn't simulate writer |

## 3. Assessment

All applicable negative controls **detected the introduced defects**. The
qualification framework correctly distinguishes the correct model from weakened
variants. This validates the experimental methodology.

## 4. Framework soundness

The negative controls prove:
- Evidence chain validation is necessary (NC1)
- Persistence ordering (WAL before evidence) is necessary (NC2)
- Generation cross-check is necessary (NC3)
- Suffix-loss detection is necessary (NC4)

These are exactly the mechanisms ALT-2 relies on for R1. The framework's
ability to detect their weakening confirms the counterexamples CE-Q1-1, CE-Q1-2,
CE-Q3-1, CE-Q5-1 are genuine design defects, not experimental artifacts.