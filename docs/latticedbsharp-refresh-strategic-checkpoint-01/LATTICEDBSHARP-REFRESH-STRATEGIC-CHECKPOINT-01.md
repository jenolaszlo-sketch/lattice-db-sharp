# LATTICEDBSHARP-REFRESH-STRATEGIC-CHECKPOINT-01

**27 November 2026 - B - STRATEGIC CHECKPOINT CONDITIONALLY COMPLETE**

The recovery research is preserved. The published LatticeDbSharp 0.3.0 package and its patched LatticeDB v0.15.0 engine remain the production baseline. The independent Astra v0.18.1 alternative architecture is retained as research evidence, not adopted. No native artifact, consumer dependency, package or public upstream report was changed or published.

A material baseline limitation is now independently confirmed: the published 0.3.0 Windows x64 engine can open successfully after a final WAL frame is truncated, removed or hidden by a valid header undercount, and return fewer acknowledged rows than the client committed. This is **post-acknowledgement persistent-storage alteration**, not ordinary crash recovery. It does not invalidate the accepted 0.3.0 process-kill/hard-kill qualification, which never claimed post-acknowledgement storage integrity. It does contradict the stronger proposed "no silent loss of an acknowledged durable transaction" contract that the recovery investigation was evaluating, and it means the current documentation must be qualified by an erratum.

## 1. Owner direction retained

| Direction | Disposition |
|---|---|
| Production package | Retain LatticeDbSharp 0.3.0 and its patched LatticeDB v0.15.0 native engine. |
| Existing qualification | Preserve within its established process-kill/hard-kill, close/reopen, locking and bounded-tail scope. |
| New limitation | Document through an additive qualification erratum; do not rewrite historical evidence. |
| v0.18.1 | Retain as an experimental native upgrade; do not promote. |
| Alternative architecture | Preserve the independent full-image protocol as research evidence; do not implement. |
| Production native artifacts | Do not replace. |
| Consumer dependencies | Do not upgrade. |
| NuGet | Do not publish a new package. |
| Design remediation workstream | Preserve its completed results for comparative assessment; do not restart or select a final architecture. |
| New native durability redesign | Not initiated. |
| Upstream reports | Prepared for U-1 and U-2; not submitted. |

## 2. Evidence verified

- Alternative-architecture package: the independent Astra research package `latticedbsharp-refresh-recovery-alt-design-01` (not redistributed in this repository). The package records disposition **D - STRATEGIC ARCHITECTURAL CHANGE RECOMMENDED**; this checkpoint retains it as evidence, not as an adopted decision.
- Archive: `latticedbsharp-refresh-recovery-alt-design-01.zip`, 83,537 bytes, SHA-256 `71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1`. Exact match to the expected archive hash.
- Package verification: 26 file hashes, 13 documents, 3,726 observations and 69 historical mappings verified; `model/verify_package.py` exit 0.
- Production package: the published NuGet 0.3.0 archive was independently re-downloaded and matches the archival copy used for reproduction, SHA-256 `714a712fcce6694e471cf3970bc1a7fb31f62735627f19f2afb86c8bc880bef0`.
- Protocol-model reconciliation: 3,410 complete successful recoveries; 311 correct corruption refusals; zero supported-model silent losses, partial visibility or unnecessary refusals; five unsupported scenarios; 456 ordinary interruption cases; 48 historical native failures; 21 historical design counterexamples; 55 historical artifact checksums.
- **These are protocol-model results, not native engine qualification.** They do not qualify a production publisher, real device barriers, platform bootstrap/locking or all native index mutations. See [ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md](ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md).

## 3. Material baseline finding

The published NuGet 0.3.0 archive is `714a712f...` (5,974,974 bytes). Its Windows x64 member is `lattice.dll`, 2,580,992 bytes, SHA-256 `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914`, built from LatticeDB v0.15.0 `9800159e...` plus the disclosed `latticedb-v0.15.0-durable-recovery` patch.

With three acknowledged single-frame transactions and `LATTICE_SYNC_MODE=full`, the exact published DLL reopened a disposable copy as follows:

| Mutation after acknowledgement | Successful open | Rows returned | File family |
|---|---|---|---|
| None (control) | 0 | 1, 2, 3 | Rewritten by normal open |
| Final frame cut in half | 0 | 1, 2 | Rewritten; evidence of row 3 removed |
| Final frame removed | 0 | 1, 2 | Rewritten; evidence of row 3 removed |
| Final frame truncated at boundary | 0 | 1, 2 | Rewritten; evidence of row 3 removed |
| Header count lowered to 2, checksum recomputed | 0 | 1, 2 | Rewritten; evidence of row 3 removed |
| Control, read-only | 0 | none | Byte-preserved |

A second fixture with four acknowledged rows, where row 4 is a transaction spanning multiple frames, returned only rows 1, 2 and 3 after the final frame was cut or removed. The whole acknowledged transaction disappeared. A header undercount returned only rows 1 and 2.

This is a successful open with an acknowledged transaction missing. The engine's `findLogEnd` treats a physically incomplete final declared frame as an interrupted unacknowledged write, truncates it and decrements the header count. A lowered valid header count stops the loop before the extra complete frames. There is no persistent post-sync boundary statement that distinguishes an unacknowledged torn tail from an acknowledged frame later removed. See [BASELINE-QUALIFICATION-ERRATUM.md](BASELINE-QUALIFICATION-ERRATUM.md).

## 4. Does this contradict an accepted guarantee?

**No accepted 0.3.0 process-kill/hard-kill guarantee is contradicted, provided that scope is read correctly.** The 0.3.0 evidence covered close/reopen persistence, process kill, locking, repeated lifecycle, and a bounded "repair-or-refusal" tail case. It explicitly left power-loss and storage-target qualification open. The scenario reproduced here removes or alters bytes after the commit returned; it is outside that accepted scope.

**The stronger proposed R1 contract is contradicted.** The recovery workstream proposed "no silent loss of an acknowledged durable transaction" for LatticeDbSharp 1.0.0. The production baseline does not meet it under post-acknowledgement storage alteration. R1 was proposed, not accepted for 0.3.0.

**Documentation overstates if read broadly.** "Durable", "durable first preview", "durable-recovery patch" and "hard-kill recovery" are accurate for their intended process-kill scope but invite the inference that a successful open proves complete acknowledged history. The erratum must narrow that inference without invalidating unrelated qualification results.

## 5. Upstream and managed work

- **U-1** (missing, duplicated or reordered WAL frames accepted) and **U-2** (unknown WAL record type terminates the native process) are independently reproduced and prepared as concise reports. Neither was submitted. See [UPSTREAM-U1-REPORT.md](UPSTREAM-U1-REPORT.md) and [UPSTREAM-U2-REPORT.md](UPSTREAM-U2-REPORT.md).
- Managed-wrapper improvements that are independent of a native upgrade are prioritised in [MANAGED-MAINTENANCE-ROADMAP.md](MANAGED-MAINTENANCE-ROADMAP.md). They were not implemented in this commission.
- Native upgrade alternatives A-E are assessed in [NATIVE-UPGRADE-STRATEGIC-OPTIONS.md](NATIVE-UPGRADE-STRATEGIC-OPTIONS.md). The current pin remains the production choice; no replacement is selected.

## 6. Pending architectural comparison

The recovery design remediation commission completed at design revision `42f3eb7da95b9b24d2a19ecdc86fc6f39e994fe7` and independent qualification revision `40fc5b46e26ce040049d9b657607b9495f25a558`. It is **completed and rejected for implementation**: the dual-slot design had 21 supported silent-loss combinations among 59 enumerated cases, and its two slots shared one physical 4 KiB unit. The full-image alternative architecture is separate research evidence.

Neither design is selected. The completed results are preserved for comparative assessment; no final replacement architecture is chosen until the competing designs and the upstream option are reconciled.

## 7. Conditions of this checkpoint

1. Publish this checkpoint and the additive erratum before using the 0.3.0 baseline in any new deployment that assumes post-acknowledgement storage integrity.
2. Correct public documentation to distinguish process-kill recovery from post-acknowledgement persistent-storage alteration.
3. Obtain an explicit owner decision before treating the stronger R1 contract as binding for a future production engine, or before narrowing it.
4. Keep U-1/U-2 private until separate submission authorization.
5. Preserve the completed design-remediation and alternative-architecture evidence without modification.
6. Do not publish, replace artifacts, upgrade consumers or implement managed changes under this commission.

## 8. Disposition rationale

**B - STRATEGIC CHECKPOINT CONDITIONALLY COMPLETE.** The checkpoint is complete: identities, evidence, erratum, upstream drafts, roadmap, strategic options and findings are recorded. It is conditional because the production documentation still requires the erratum, and the stronger durability requirement remains an open owner decision. **C** is not selected because no accepted 0.3.0 process-kill qualification result is contradicted and the owner has directed retention within the established scope; production remediation would be required only if the stronger contract is made binding for the current baseline.

## 9. Deliverables

- [BASELINE-QUALIFICATION-ERRATUM.md](BASELINE-QUALIFICATION-ERRATUM.md)
- [ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md](ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT.md)
- [UPSTREAM-U1-REPORT.md](UPSTREAM-U1-REPORT.md)
- [UPSTREAM-U2-REPORT.md](UPSTREAM-U2-REPORT.md)
- [MANAGED-MAINTENANCE-ROADMAP.md](MANAGED-MAINTENANCE-ROADMAP.md)
- [NATIVE-UPGRADE-STRATEGIC-OPTIONS.md](NATIVE-UPGRADE-STRATEGIC-OPTIONS.md)
- [FINDINGS-REGISTER.md](FINDINGS-REGISTER.md)
- [EVIDENCE-MANIFEST.md](EVIDENCE-MANIFEST.md)

No production native replacement, consumer adoption, package publication or public upstream submission was performed.
