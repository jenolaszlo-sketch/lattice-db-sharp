# D-P08 — Independent review

**Verdict from a fresh-context independent reviewer — corrective closure required.** G01 failed, and G02/S03 admission is withheld. The reviewer used the architecture and closure Git identities, architecture checksums, sealed plan and controls, all ten native logs, native run and artifact metadata, both managed workflow blobs, and the five-file correction diff. The reviewer independently verified the Linux archive and binary log digests. The reviewer did not unpack the archives or independently retrieve the managed annotation; the CI investigation retrieved both annotations separately. No independent execution of a new candidate occurred.

| ID · severity | Requirement and evidence | Consequence / corrective witness |
| --- | --- | --- |
| IR-01 · Blocker | G01/T01/H1, native job logs, cdc_bridge_test.zig, cdc_history_test.zig, cdc_wire.zig and c_api.zig | Native compilation, status output preservation and transaction read fail. Correct the compile failures, read-loop completion and rejected-call sentinel. Make required subprocess failure fail the gate. Rerun the affected C and binding witnesses. |
| IR-02 · Blocker | T01/NC01–05/H1, direct and crash fixtures | Forged tokens and comment-only NC05 do not activate the controls. Inject each actual fault, use an independent trace, and capture real enrollment barrier cuts and allocation balance. |
| IR-03 · Blocker | R01/R22/ADR-01/PACKAGING, native static build ID and managed loader/open | Candidate trust chain and checked v5 open absent. Require exact per-RID build input and binary evidence plus wrong-build/hash/bit/export rejection. |
| IR-04 · Blocker | T02/P04/P07, both managed YAMLs and zero-job runs | Dependency correction is sound statically. Repair candidate workflow target, actual C harness, native test selection, test discovery and reconciled TRX/identity gates before execution. |
| IR-05 · Blocker | R02/R06/T02, v4-only probe, unchecked native buffers and path-only export assertion | Validate argument lengths before call. Match C and managed v4/v5 plus wire bytes, exports and result consumption on each RID. |
| IR-06 · Major | R03/R06/NC07, SafeHandle and conditional unit scaffolds | Existing IVT and parent pin are visible in source. Register all four scaffolds and an instrumented call-in-flight with forced collection and exactly-once retirement. |
| IR-07 · Major | R02/R10/NATIVE-ABI, token, anchor and status helpers | Correct or defer unused future-stage helpers. Use canonical identity bytes, full anchor roundtrip and operation-specific result fixtures. |
| IR-08 · Major | H2/P06/P07, sealed tests and mutation tooling | Establish legacy parity, storage and admitted mutation execution with separate populations and no unexplained survivors. |
| IR-09 · Observation | S02 scope, exact managed working-tree diff | Preserve nine internal declarations, 16 removed entries, workflow and numeric assertion corrections as engineering. Verify the analyzer and APIs from the preserved revision. |

IR-01 through IR-08 remain material for their corresponding gates or use. See [R-05](R-05-INDEPENDENT-FINDINGS-AND-CORRECTIVE-ACTION-REGISTER.md).
