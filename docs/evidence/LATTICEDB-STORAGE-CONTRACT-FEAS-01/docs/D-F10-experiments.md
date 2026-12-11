# D-F10 Â· Experiment results and raw execution evidence

The qualified single-worker runner executed each of three independent Python programs twice. On both runs all three result files matched byte-for-byte. The [command log](../evidence/model-commands.json) binds the executed scripts, hashes, return codes, destination paths and stdout. Results below distinguish an empty class-wide action intersection from a particular policy producing an illegal answer. Experiments reuse histories, so totals across families cannot be summed as unique cases.

| Family | Actual scenario and result |
|---|---|
| E-F01 | F1 histories 18 and 46 produce the same four-member bytes. The two permitted action sets have empty intersection. |
| E-F02 | All F1 cuts and one-member snapshots under recorded eligibility contain two impossible observation classes. D-F03 gives the minimal conflicting assumptions and their removal. |
| E-F03 | Caller-exact fails even on intact kills around delivery. Receipt-exact fails between observation and receipt persistence. Durable-exact and recorded eligibility permit a common action at every intact F1 cut. |
| E-F04 | Kill before and after each serial issue, writeback, barrier invocation and completion, and reply event for each family. All seven have a nonempty terminal-action intersection per intact durable-exact class. This verifies representability at these cuts. |
| E-F05 | Replace each locally restorable member with each of its previously reached valid versions. Every altered-only class permits typed refusal. This is an integrity-only experiment. |
| E-F06 | Compare intact classes with crash-plus-restoration classes together. F1, F4 and F6 each have two impossible exact-decision classes. F2, F3 and F7a each have one. F5 has zero with an available protected decision. |
| E-F07 | Two witnesses. Under durable-exact the maximum policy gives 18 illegal outcomes and unanimity 36. Under pending-choice, maximum gives zero and unanimity 18. |
| E-F08 | Three witnesses. Under durable-exact majority gives 72 illegal outcomes. With explicit pending-choice after damage, majority gives zero while maximum gives 18. |
| E-F09 | Restore self-contained root in the presence of unchanged auxiliary state. Two classes still fail even under pending-choice. |
| E-F10 | Available protected authority, durable-exact, zero policy errors. Unavailable authority introduces two empty exact classes and 86 errors for the always-refusing offline policy. |
| E-F11 | 61 checkpoint/reader rows, 49 within conditional bounds and 12 counterexample rows, including unprotected authority replacement and premature retirement. |
| E-F12 | 216 restart schedules check interrupted persistent steps, reader retention and repeated settling under a protected selector. All satisfy the bounded conditional oracle. |
| E-F13 | 32 retry, token and reply schedules. Six counterexamples with forgotten index state. The remaining 26 satisfy their declared query, poisoning and reapplication predicates. |
| E-F14 | 82 migration/restart observations. Two deliberately invalid policies certify the legacy prefix or accept incompatible origins. The conditional protocol keeps legacy scope uncertified. |
| E-F15 | 32 analytical cost rows. D-F13 gives units, assumptions, omitted costs and operational implications. |
| E-F16 | All ten deliberate weaknesses were scored on the actual mutated result and detected. The corresponding unmutated control was accepted in every case. |
| E-F17 | Enumerated one to five positive members with all allowed old-member subsets at each budget. For post-ack positive knowledge all-fresh and never-written histories cease to be separable when every positive can be removed. D-F08 proves the scoped bound. |
| E-F18 | Cross-family policy experiments support F5 with a protected available frontier, F6 for intact local recovery, and F2/F7a only with the defined pending-choice semantics and one stale member. |
| E-F19 | Independent two-token post-success experiment. Across 27 WAL/witness prefix combinations, 18 are safe and nine unsafe. All cases with at most one older member are safe. An additional fork control demonstrates that equal numeric positions need an identity check. |
| E-F20 | Nine independently paired selected-snapshot and WAL images. The three matching pairs certify their selected prefix. Only the matching current pair covers all observed successes. Six mismatches refuse. |

The core search produced 558 unique crash cuts and 1,861 intact or restored histories from 1,108 attempted program-event transitions, 558 crash edges and 1,303 restoration edges. It uses no random seed. Sharing and bounds are specified in D-F09. E-F11â€“15 produced 423 distinct rows, including 20 counterexample rows and 32 estimates. These include sensitivity cases outside the positive profiles. All cases remain in the raw results.

[Core cuts, policies, class memberships, minimal witnesses and mutations](../evidence/core.json) Â· [Lifecycle traces and estimates](../evidence/lifecycle.json) Â· [Additional restore-set cases](../evidence/restore-sets.json) Â· [Machine-derived summary](../evidence/summary.json)
