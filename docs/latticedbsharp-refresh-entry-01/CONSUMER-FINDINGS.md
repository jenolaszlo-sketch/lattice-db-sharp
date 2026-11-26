# Consumer-derived findings

## Andirit evidence

The S6.4 entry report was read from assessment revision `dda4358bc2588368efc6ab6a7bd774857d998026`, which records published Andirit main at `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa`. The tested dependency was LatticeDbSharp **0.2.0**, also built on patched native v0.15.0. The reviewed observations cover a real shared linked file in two genuine local project index units on Windows x64, reproduced in a graph-only lane and an integrated occurrence lane. [Andirit baseline](https://github.com/jenolaszlo-sketch/andirit/commit/99b04c0ebb5dfa43065581bb6489fe2468d9a5aa) · [LatticeDbSharp 0.2.0 payload](evidence/inventory.json)

| Input | Evidence and attribution |
| --- | --- |
| Duplicate physical mirror nodes | F-S64E-01. The source invokes `CreateNode` for each `unit.Nodes` contribution and overwrites the dictionary binding for the same logical ID. The first observer reported 21 physical entries for 20 logical identities and two physical nodes for the shared logical file. `NativeGraphMirror.Rebuild` then only knows the last physical ID. RFE-006. |
| Reopen accumulation | The enabled reopen reconstructs the mirror using only the previous manifest mapping. One orphan is left and another copy appears. The physical count grew 21 → 22 and the shared-ID count grew 2 → 3. A read-only census in a generic LatticeDB fixture shows stable IDs across plain reopen. The extra creation is explained by the Andirit rebuild path. RFE-006. |
| Retention on disabled publication and re-enable | F-S64E-02. In `LatticeCodeGraphStore.Persist`, the disabled branch deletes the mirror manifest through `DeleteMany` and leaves physical nodes from the prior enabled lane. The observer saw 22 rows with no manifest after a disabled publication and 43 after re-enable rebuilt. Consumers must explicitly reconcile existing rows through their lifecycle and identity rules. RFE-006. |
| Cancellation | S6.1 accepted managed-wait and pre-native boundaries, atomic native execution once started, and awaited truthful outcomes. There is no in-flight cancel from the exposed APIs. S6.2 tracks unknown outcomes and requires corroboration. v0.18.1 still lacks a general cancel export. RFE-009. |
| Publication consistency | The S6.4 observer found ordered sampled traversal parity even when raw mirror identities were duplicated or orphaned. S6.3 establishes bounded concurrent publication/reopen behavior. Compare raw node/edge cardinality, endpoint mappings and the projected result on the same frozen fixtures. Keep the accepted P-03 current-query work-bound gap visible. |
| Process termination | S6.3 D-07 evidence covers a holder stopped after staging at an idle boundary. The generic probes independently killed disposable holders after acknowledged commits and a staged write. Reopen recovered acknowledged commits and omitted the staged write. In-flight native commit, OS crash and power loss require the fault matrix. |

[Mirror source](https://github.com/jenolaszlo-sketch/andirit/blob/99b04c0ebb5dfa43065581bb6489fe2468d9a5aa/src/Andirit.LatticeDb/NativeGraphMirror.cs#L52-L117) · [Store completion](https://github.com/jenolaszlo-sketch/andirit/blob/99b04c0ebb5dfa43065581bb6489fe2468d9a5aa/src/Andirit.LatticeDb/LatticeCodeGraphStore.cs#L969-L1015)

## Isolated observations at the database boundary

| Lane | Exact result | Interpretation |
| --- | --- | --- |
| Released managed 0.3.0 and its bundled DLL, Windows .NET 8 and .NET 10 | Two explicit creates with one logical property value produce physical IDs 1 and 2. The third staged create was rolled back. Reopen enumerates exactly IDs 1 and 2. | Wrapper exposes physical IDs and preserves two explicitly requested creates. |
| Direct C against patched v0.15.0 | Creates, rollback and reopen return the same two IDs and values. Staged work is absent after idle termination. | Physical multiplicity and persistence are engine contract behavior for these unconstrained inserts. |
| Direct C against v0.18.1 | Same results in the normal fixture and staged-holder probe. Plain delete now refuses nodes with edges and detach delete succeeds inside a transaction. | Target preserves basic identity behavior. The delete change needs consumer replay against `NativeGraphMirror.Rebuild`, including mapped/unmapped tree and relationship cases. |
| Released managed 0.3.0 with candidate DLL override | Version mismatch refused on both managed runtimes. | A refreshed managed wrapper requires separate authorization and an exact-candidate replay. |

[Managed probe](evidence/managed-probe.jsonl) · [Native probe](evidence/native-probe.json)

The neutral fixture deliberately models explicit physical creation and reopen. The mirror-option transition is attributed by the consumer source and its sealed observer, which supplied both graph and integrated lanes. App logic controls identity normalization, stale materialization cleanup and publication consistency. Consumer compatibility follow-up should use a read-only source/tag audit followed by disposable copies of accepted plan fixtures. Hongxian and Andirit implementation/code changes are outside this assessment.
