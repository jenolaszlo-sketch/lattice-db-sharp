# R-02 — Applicable requirements and witness traceability

| Requirement | Implementation / registered witness | Actual execution and verdict |
| --- | --- | --- |
| R01 exact source/artifacts | S01/S09 source tree and per-RID manifest | Live SHA and ancestry verified. Candidate ID/profile mismatched. |
| R02 transaction semantics/legacy exports | Native bridge and eight managed imports, T01 direct Zig/C and independent trace, T02 export and compatibility checks | Native integration failed compilation. C failed and aborted. Imports compared at source only. |
| R03 explicit reads independent of hosting | S02 internal interop, T02 actual ABI/open/read dependency and S03 reader | Internal surface corrected statically. v5 open and end-to-end witness open. |
| R04 complete committed effects | T01 native read and activated NC01 drop, NC02 duplicate, NC03 reorder, NC04 split/merge | Compile failure blocked named negative controls. Current forged fixtures do not activate required faults. |
| R06 bounded native allocations and lifetime | T01/H1 allocation edges. T02 malformed handle, OOM, failed close and GC/pin/free. NC07 premature release while a real read is held, NC08 leaking owned record | H1 crash suite failed compilation. Historical surrogate ownership evidence cannot qualify the native profile. Managed controls open. |
| R10 reject unrelated/restored histories | T01 NC05 stale acceptance and H1 enrollment cuts | NC05 no executable assertion. H1 compile failure and actual sync-cut coverage gap. |
| R16 bound one commit | T01 1/exact/over limits and validated tails | Direct proof absent. C read aborted. |
| R22 fail closed on mismatched binaries | T02 wrong same-version library/bit/symbol set, loaded hash/build ID and C/C# offsets. NC06 false capability bit. H2 controlled-file/legacy parity | Capability test source defect corrected; behavior unexecuted. Probe remains v4. No valid H2 or runtime provenance. |
| P04 infrastructure controls | Dependency graph, wrong revision/library, exports, ABI, skip/discovery/results mismatch | Graph positive and undefined-dependency negative controls executed and passed. Runtime verifier negatives remain outstanding. |
| P06–P09 | Existing non-CDC compatibility, mutation, independent findings and re-verification | Partial legacy binding subsets recorded separately. No G02 tests or mutation. Review and closure in D-P08/D-P09. |

Later stage requirements appear in [R-06](R-06-REMAINING-IMPLEMENTATION-AND-RELEASE-ROADMAP.md). See [R-04](R-04-QUALIFICATION-EXECUTION-REGISTER.md) for run evidence.
