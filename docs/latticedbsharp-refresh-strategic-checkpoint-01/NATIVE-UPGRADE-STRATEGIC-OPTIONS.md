# NATIVE-UPGRADE-STRATEGIC-OPTIONS

**Purpose:** Compare the native-engine strategies available after the independent alternative-architecture disposition D.
**Status:** Assessment only. No option is selected or implemented. No contract is revised.
**Binding-requirement rule:** The proposed R1 requirement - no successful recovery may omit an acknowledged durable transaction - remains the reference requirement for a future production engine. It is not an accepted 0.3.0 release guarantee. Narrowing it requires explicit owner approval, a documented scope and consumer communication. It must not be weakened by implication.

## 1. Evaluation criteria

| Criterion | Question |
|---|---|
| Correctness | Does the option meet R1, or explicitly define a narrower contract? What residual faults remain? |
| Compatibility | Managed API, C ABI, file format, old readers/writers, supported RIDs. |
| Feature availability | Graph, Cypher, vector, full-text, indexes, streams, backup/restore/replication. |
| Maintenance cost | Permanent downstream ownership, upstream tracking, patch burden, qualification cost. |
| Migration | Copy-and-cutover, format break, rollback, consumer coordination, data loss boundary. |
| Qualification burden | Fault model, platforms, devices, performance, independent review. |
| Consumer impact | Immediate behavior, upgrade requirement, operational dependencies, support burden. |

## 2. Option A - Retain the current native engine

**Subject:** LatticeDbSharp 0.3.0 with patched LatticeDB v0.15.0 (`9800159e...` plus `latticedb-v0.15.0-durable-recovery`).

| Dimension | Assessment |
|---|---|
| Correctness | Process-kill/hard-kill, close/reopen, locking and bounded-tail repair are qualified. Complete v2 frame checksum/middle/number corruption is refused with `-3`. Post-acknowledgement final-frame truncation/removal/header undercount silently omits acknowledged rows. The unknown record type can crash the process. `prev_frame_lsn` is not validated. R1 is not met under post-ack storage alteration. |
| Compatibility | No change. Managed package 0.3.0, native v0.15.0, file format and RIDs remain. Existing consumers continue. |
| Feature availability | Frozen v0.15.0 surface: graph, Cypher subset, vector, per-property FTS, indexes, serialize/deserialize. No v0.18.1 improvements. Streams remain unbound in the managed wrapper. |
| Maintenance cost | Lowest native cost. Continued documentation/erratum maintenance; known defects remain. No upstream patch ownership. |
| Migration | None. |
| Qualification burden | Existing process-kill evidence remains valid. Add erratum regression and explicit fault-class matrix. No new RID qualification required for unchanged assets. |
| Consumer impact | No forced change. Consumers assuming post-ack storage integrity must add independent safeguards or accept the limitation. |

**Use when:** the production requirement is the already-qualified process-kill/hard-kill contract, and no consumer needs post-acknowledgement storage-integrity assurance.

## 3. Option B - Upgrade to v0.18.1 under a narrower, explicit durability contract after structural remediation

**Subject:** LatticeDB v0.18.1 (`ce4d672...`), with U-1 and U-2 fixed and an explicitly documented durability scope.

| Dimension | Assessment |
|---|---|
| Correctness | v0.18.1 adds WAL v3 sync evidence, format 4, substantial query/graph/vector/platform work and many fixes. It also accepts removed/duplicate/reordered/invalid frames, crashes on unknown record types, and still loses acknowledged rows on final-frame truncation/removal/header undercount. Structural remediation (U-1/U-2) is necessary but not sufficient for R1. The contract must either fail closed on ambiguous final boundaries or explicitly exclude post-ack truncation/removal. Strict mode also fails upstream power-loss/restore/lock=false cases. |
| Compatibility | File format 4 is a one-way break: old v0.15.0 refuses target-written files. The managed version guard requires a wrapper release. Consumers need migration. Repository policy classifies a storage break as major. |
| Feature availability | New upstream features and C ABI surface; wrapper binding work is required for each new surface. Some features may not be exposed initially. |
| Maintenance cost | Medium-high. Re-pin, re-archive header, ABI probe, patch reconciliation, three-RID qualification, managed changes and ongoing upstream tracking. |
| Migration | Copy-and-cutover with an independently accepted starting state; old source preserved; rollback is lossless only before target writes. |
| Qualification burden | High: full native suite, corruption matrix, process-kill and simulated power-loss, migration, index/vector/FTS oracles, macOS, package consumer. Independent review required. |
| Consumer impact | Major. Not a drop-in. Consumers must migrate and accept the documented durability scope. |

**Use when:** the owner accepts a narrower contract and the upstream structural fixes are available, but R1 is not required for this generation.

## 4. Option C - Adopt an upstream-owned durable-boundary solution

**Subject:** An upstream design and implementation that establishes the newest acknowledged durable boundary in the on-disk format, with downstream wrapper binding and qualification.

| Dimension | Assessment |
|---|---|
| Correctness | Potentially the strongest long-term answer. The upstream owns the format, recovery, checkpoint, backup, restore and replication semantics. A correct solution must distinguish a synced frame from a torn tail without sacrificing legitimate crash availability. No committed upstream solution was identified in the reviewed revisions through v0.18.1. |
| Compatibility | Depends on the design: additive open option, versioned WAL extension or new format. Old readers/writers need explicit gates; migration may be required. |
| Feature availability | Upstream roadmap-dependent; the wrapper can expose the solution once stable. |
| Maintenance cost | Lower permanent downstream cost than Option D; dependent on upstream priorities and release cadence. The wrapper still owns binding, diagnostics and consumer migration. |
| Migration | Likely a format/version migration; copy-and-cutover; coexistence rules must be defined. |
| Qualification burden | Shared with upstream, but downstream still needs independent replay, RID packaging and consumer migration. Upstream acceptance is not a substitute for wrapper qualification. |
| Consumer impact | Delayed until upstream delivers; eventual major upgrade; best alignment if R1 is binding. |

**Use when:** R1 is binding and the project can influence or wait for upstream ownership. This is the preferred long-term direction over a permanent downstream fork.

## 5. Option D - Maintain a downstream native durability extension

**Subject:** A LatticeDbSharp-owned native format/protocol, such as the rejected dual-slot design or the full-image reference architecture.

| Dimension | Assessment |
|---|---|
| Correctness | The dual-slot design is not qualified: 21 supported silent-loss combinations among 59 enumerated cases, and both slots shared one physical 4 KiB unit. The full-image reference protocol passed its supported model but needs two independent fault domains, whole-image publication and three persistent barriers per changed commit. A coordinated rollback of both histories remains possible without an external high-water mark. |
| Compatibility | New container/format and entry points; old-engine access must be gated; wrapper API and packaging change; migration required. |
| Feature availability | Can preserve current engine features through private images, but the wrapper becomes responsible for publisher, fencing, backup, restore, migration, diagnostics and indexing/stream visibility. |
| Maintenance cost | Very high. A permanent native/storage-service ownership burden, re-qualified on every upstream upgrade. |
| Migration | New lineage/container; cutover; lossy after target writes; consumer coordination and operational provisioning. |
| Qualification burden | Extreme: independent fault domains, physical device/sector behaviour, three RIDs, ENOSPC/short I/O, checkpoint/restore/replication, performance and independent review. |
| Consumer impact | High. An ordinary NuGet consumer cannot provision independent domains by installing a binary. Only deployments with explicit storage engineering can use it. |

**Use when:** the stronger contract is binding, upstream will not own it, and a specific deployment can fund the storage service and qualification. It is not a default for the binding.

## 6. Option E - Evaluate alternative embedded database engines

**Subject:** Replace LatticeDB with an engine that explicitly supports the required fault model and the needed graph/vector/FTS workload.

| Dimension | Assessment |
|---|---|
| Correctness | Depends entirely on the candidate engine and its documented/qualified fault model. Marketing claims are insufficient; the same post-ack storage-alteration tests must be applied. Many engines offer crash recovery, not necessarily a positive newest-durable-boundary proof. |
| Compatibility | New native API, query dialect, data model and file format. The managed wrapper is largely rewritten; consumers face a backend migration. |
| Feature availability | Likely gaps in the combination of property graph, Cypher, vector search, BM25/FTS and per-property indexes. Feature parity must be proven, not assumed. |
| Maintenance cost | New dependency and upstream relationship; potentially lower than Option D if the engine is mature, but feature-parity work can dominate. |
| Migration | ETL/export-import, schema and query translation, index rebuild, consumer validation. |
| Qualification burden | High: engine-level fault model, wrapper behavior, RIDs, performance, migration and independent review. |
| Consumer impact | Very high. Only justified if the stronger guarantee is a purchase criterion and feature parity is demonstrated. |

**Use when:** the stronger contract is non-negotiable, upstream will not provide it, and a candidate engine demonstrates both the required fault model and sufficient graph/retrieval parity. No candidate was qualified in this work.

## 7. Comparative matrix

| Criterion | A. Retain v0.15.0 | B. v0.18.1 + narrower contract | C. Upstream durable boundary | D. Downstream extension | E. Alternative engine |
|---|---|---|---|---|---|
| R1 under post-ack storage alteration | Fails | Fails unless narrowed or boundary added | Can meet if designed correctly | Can meet in model; deployment-dependent | Unknown until qualified |
| Process-kill recovery | Qualified | Qualified; strict-mode regressions need resolution | Depends | Depends | Depends |
| Compatibility today | Best | Major break | Future break | New format/container | New backend |
| Feature availability | Frozen | New upstream features | Upstream-dependent | Current features via images | Parity risk |
| Maintenance cost | Lowest | Medium-high | Medium long-term | Very high | Medium-high |
| Migration | None | Required, one-way | Required | Required, operational | Required, ETL |
| Qualification burden | Existing + erratum | High | Shared/high | Extreme | High |
| Consumer impact | None immediate | Major upgrade | Delayed major | High operational | Very high |
| Timing | Now | After remediation | Unknown | Research only | Unknown |

## 8. Recommendation

1. **Retain Option A now.** It is the only option consistent with the owner direction and the accepted process-kill scope. Publish the erratum and qualify the claim.
2. **Prepare U-1 and U-2 for upstream.** They are bounded, reproducible hardening fixes that improve any future engine and do not require a format change. Do not submit without authorization.
3. **Do not promote Option B yet.** U-1/U-2 remediation is necessary but does not solve the final boundary. A narrower contract would require explicit owner approval and a consumer migration plan.
4. **Prefer Option C if R1 is binding.** An upstream-owned durable boundary is more sustainable than a permanent downstream fork. Fund a narrow upstream design discussion only after the owner decides the requirement is binding.
5. **Treat Option D as research, not a default.** The dual-slot design is rejected; the full-image reference is feasible evidence, not a production architecture. Revisit only with a target deployment that can provide independent fault domains and the associated qualification budget.
6. **Keep Option E as a contingency.** Evaluate only if the stronger guarantee is a purchase criterion and a candidate demonstrates feature parity plus the same fault model.

## 9. Contract-revision protocol

Any move from the current scope to a different contract must record:

- the exact requirement being added, narrowed or removed;
- the failure model and storage assumptions;
- the affected wrapper/native versions and file formats;
- the migration and rollback boundary;
- the qualification evidence and residual risks;
- explicit owner approval and consumer communication.

No option in this document authorizes a silent weakening of R1. Option B's "narrower contract" is a proposal that requires approval, not a default.

## 10. Dependencies and open questions

- Does any current or planned consumer require post-acknowledgement storage integrity, or only process-kill recovery?
- Can target deployments provide independent fault domains or an external witness?
- Is an explicit "recovery required" outcome acceptable when no complete copy survives?
- Will upstream accept U-1/U-2 and own a durable-boundary design?
- What is the target performance budget for full-image publication if Option D is revisited?
- Which RIDs and devices must be qualified for any future production claim?

Until these are answered, the production pin remains A and no replacement architecture is selected.
