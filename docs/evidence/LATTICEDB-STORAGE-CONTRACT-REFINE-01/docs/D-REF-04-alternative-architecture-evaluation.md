# D-REF-04 â€” Alternative architecture evaluation

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-01 Â· **Deliverable:** D-REF-04
**Basis:** D-REF-02 (refined obligations), D-REF-03 (remediation traceability).
**Rule:** ALT-2 (two-domain boundary evidence) retained as working hypothesis.
Alternatives evaluated where necessary for specific remediation challenges.

## 1. Remediation-specific alternatives

### R-E1/R-E2: Evidence carry-forward across generations

| Alt | Description | Correctness | Crash consistency | Operational cost | Verdict |
|---|---|---|---|---|---|
| **A (selected)** | Full evidence chain copy to new generation | âœ“ Complete history preserved | âœ“ Atomic switch (evidence first, then WAL header) | Low: evidence file small (~96B/commit); copy is one sequential write | **Selected** |
| B | Two-phase switch: old gen evidence frozen, new gen references old gen's final digest | âœ“ Complete history | ~ Requires reading two evidence files on recovery | Medium: dual evidence file management | Rejected â€” complexity |
| C | Verified summary: only checkpoint LSN + hash of prior chain | âœ— Loses per-transaction evidence; can't distinguish truncation | âœ“ | Low | Rejected â€” weakens R-E1 |
| D | External anchor (separate file/device) for generation high-water mark | âœ“ Strongest | âœ“ | High: new failure domain, backup complexity | Rejected â€” FC-4 territory, out of scope |

**Selection:** A (full chain copy). Evidence file is small; copy is fast; maintains single recovery code path.

### R-E5: Acknowledged flag linearization

| Alt | Description | Correctness | Cost | Verdict |
|---|---|---|---|---|
| **A (selected)** | Single evidence record, two fsyncs: first `acknowledged=false`, second `acknowledged=true` | âœ“ Durable distinction | +1 fsync/commit (3 total) | **Selected** |
| B | Two evidence records: provisional + confirmed | âœ“ | +1 record + 1 fsync | Rejected â€” more complex |
| C | Ack = evidence fsync (step 6); network partition = uncertain commit | âœ“ (per S-01/S-02) | No extra fsync | Rejected â€” doesn't resolve O-6 for local crashes |
| D | Separate `acknowledged` bitmap in WAL header | âœ“ | +1 WAL header fsync | Rejected â€” couples domains |

**Selection:** A. Three fsyncs/commit (WAL, evidence=false, evidence=true) is the cost.
Batching option (D-REF-02 A12) trades granularity for throughput, must be reported.

### R-E4: Migration legacy boundary

| Alt | Description | Correctness | Verdict |
|---|---|---|---|
| **A (selected)** | Explicit `LEGACY_BOUNDARY` record with `legacy_boundary_status: UNCERTIFIED` | âœ“ Distinguishes migration states | **Selected** |
| B | Migration refuses until complete (no partial state) | âœ— Breaks one-way migration requirement | Rejected |
| C | Migration writes full evidence chain for legacy (if possible) | âœ— v3 has no boundary evidence | Rejected |

## 2. Holistic architecture comparison (refined ALT-2 vs alternatives)

| Criterion | Refined ALT-2 | ALT-1 (single-domain) | ALT-3 (dual-slot) | ALT-4 (full-image) | ALT-6 (external anchor) |
|---|---|---|---|---|---|
| R1 (no silent loss FC-1..FC-3) | âœ“ (with remediations) | âœ— CE-Q1-1, Q1-2, Q3-1 | âœ— SC-015 | âœ“ | âœ“ |
| O-1 (authoritative boundary) | âœ“ (carry-forward, ack flag) | âœ— | ~ | âœ“ | âœ“ |
| O-2 (typed refusal) | âœ“ (monotonic count, stale detection) | âœ— | ~ | âœ“ | âœ“ |
| O-5 (atomic transition) | âœ“ (generation carry-forward) | âœ— | âœ— | âœ“ | âœ“ |
| O-6 (tri-state) | âœ“ (acknowledged flag) | âœ— | âœ— | âœ“ | âœ“ |
| O-7 (legacy) | âœ“ (LEGACY_BOUNDARY) | âœ— | âœ— | âœ“ | âœ“ |
| Crash consistency (FC-1) | âœ“ | ~ | âœ— | âœ“ | âœ“ |
| Physical independence | File-level only | None | None | File-level | Device-level |
| Write amplification | 3 fsyncs + 96B/commit | 1 fsync | 1 fsync | ~1 GiB/1 KiB | 1 external sync |
| Operational burden | +1 file, backup includes evidence | None | None | Prohibitive | Anchor mgmt |
| Implementation complexity | Medium | Low | Medium | High | Medium+ops |
| FC-4 claim | None | None | None | None | Claims (requires anchor) |

**Conclusion:** Refined ALT-2 remains the only architecture satisfying all
requirements within the declared failure model with acceptable cost. The
remediations (evidence carry-forward, acknowledged flag, legacy boundary) are
minimal extensions that close the specific gaps without changing the
fundamental architecture.

## 3. Fundamental limitations (documented, not solved)

| Limitation | Why it cannot be solved within scope |
|---|---|
| **Physical storage independence** | Two files on same device share fate; device-level fault injection never run (SC-014) |
| **FC-4 rollback detection** | Requires independently trusted external evidence (explicitly excluded) |
| **Power-loss durability** | Environmental (E1â€“E3); never device-qualified |
| **Unkeyed CRC** | Adversary with write access can forge valid CRCs |

These are documented as explicit non-guarantees (D-REF-02 Â§5), not hidden.