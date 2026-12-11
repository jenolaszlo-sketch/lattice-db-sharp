# D-Q2-01 Â· Evidence admission
Five private GitHub repositories were read through the authenticated repository API and cloned from their HTTPS origins into isolated bare object stores. The full identities, GitHub numeric and node IDs, advertised refs, local status, both fsck transcripts, manifest entries and tree inventories are in [admission.json](../evidence/admission.json). Each local and recovered main resolved to the commissioned object. All ten full fsck commands exited zero. Local INV-01 also reported a dangling commit, unrelated to the admitted tree. Both INV-01 sealing verifiers passed, including insertion-only preservation of its live ledgers.

| Baseline | Commit | Tree |
|---|---|---|
| INV-01 | 71c91043b5bf26937217c290cee754bb081be39d | dca20a8210f417e2554f875bd8c2fa8a820fd921 |
| CONTRACT-01 | 9e0c4d891892b98ca7d187b438a34292a8f2f929 | e0ac7b520bea5cb91dd646ec3e88cb847649085d |
| QUAL-01 | 9b6cc3507fd972595ebaddfb215febc7e0a989ea | f3b116a36b238251228669e7bf2a18fb00a7c02b |
| REFINE-01 | c7fa5b03ddc4ae46adbd93ecb12a3b674fe75662 | 652596230c1ceb7ca18aeb69573ffe9fe53938de |
| REFINE-REM-01 | d62755ba6af54ce83f270bd1bdd19704d1fcfb4a | 8117ea6c317763b6493fb07f6edb62509b615cb7 |

Candidate main has direct parent d8a8a7aa6e69b36a87ded9aa6015928289c359b5, tree a4d9a59a1b5fe5de45ac86b367dbb90bae13c999. The unchanged D-REM-16 describes the earlier disposition B and local â€œno remoteâ€ seal. The current remote privately serves the exact continuation and parent. That establishes present recoverability. Git does not date the original remote configuration.

**Candidate evidence defects.** The tree has 16 tracked paths, including 11 D-REM documents (05â€“09 and 11â€“16). The Python model identifies itself as D-REM-10. No separately identifiable D-REM-01â€“04 or claimed machine-readable traceability file exists in either tree. D-REM-13 supplies a prose matrix. All 15 candidate manifest entries match their declared raw checkout representations, including two reproducible CRLF representations of Git blobs. The manifest authenticates the files it lists. The Markdown ledger ends L-010, L-011, L-010 where JSON ends L-010, L-011, L-012. The former ends with B, the latter with A. The parent-to-child diff changes two ledgers, manifest, model and results. Every normative document has the same blob as at the incomplete baseline.

**Historical failed runs.** QUAL-01's tracked result is a zero-byte blob. REFINE-01 and the earlier REM-01 parent have model source but no tracked JSON result. Noncanonical working files were identified before admission and left alone. All three failed pinned programs were executed from isolated copies. Raw stdout, exit status, code identity and reconstructed counts survive in this repository. Re-execution is secondary evidence and cannot authenticate the original missing stdout. The candidate's own tracked JSON equals the independent replay of its pinned executable. [Historical run evidence](../evidence/historical-runs.json)

| E-REM | Recoverable support and limitation |
|---|---|
| 01 | REFINE model replays 13 ordinary and four control failures. Original decision-bearing JSON absent. |
| 02 | QUAL replay reconciles eight rows. Correct broken-link fixture separately refuses. |
| 03 | Captured three local mismatches. Whole old file missing from its cases. |
| 04 | Two surviving receipt indexes supplied as expected, excluding lost successes from its oracle. |
| 05 | Four snapshots. Barrier return and early writeback are conflated. |
| 06 | Post-checkpoint fixture sets seven frames physically present despite a fresh empty WAL. |
| 07 | Three migration snapshots. Header-only initiation and duplicate origin absent. |
| 08 | Three evaluations of a pure function. Durable recovery writes absent. |
| 09 | Q04â€“Q08 groups exist. Named groups do not establish exhaustive combined transitions. |
| 10 | Four weakened outputs computed but discarded before scoring. |
| 11 | Arithmetic in D-REM-09. Five Q08 labels run recovery on the empty state. No timing or measured I/O receipt. |
| 12 | Human-readable mapping exists. Several outcomes are projected. Machine-readable counterpart absent. |

The binding R1, FC-3 definition, observed-success rule, exact protocol and boundary predicate are present in immutable objects. These suffice for an adverse safety decision. Missing completion evidence limits affirmative claims about the other obligations. No missing requirement was supplied by inference.
