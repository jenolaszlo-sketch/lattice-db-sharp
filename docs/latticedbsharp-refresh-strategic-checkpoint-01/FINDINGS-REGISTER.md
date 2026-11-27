# FINDINGS-REGISTER

**Scope:** LATTICEDBSHARP-REFRESH-STRATEGIC-CHECKPOINT-01
**Status:** Consolidated findings. No severity is a production authorization.

**Legend:** Blocking = prevents a production claim under the stated contract. High = material correctness, availability or contract defect. Medium = qualification/documentation/packaging gap. Low/info = bounded or contextual. Confirmed = reproduced or source-confirmed in this commission or the cited historical evidence.

## 1. Material finding

### SC-001 - Production baseline silently omits an acknowledged transaction after final-frame truncation or removal

| Field | Value |
|---|---|
| Severity | **High / material** |
| Status | Confirmed on the exact published Windows x64 artifact |
| Subject | LatticeDbSharp 0.3.0, patched LatticeDB v0.15.0 `9800159e...`, published package `714a712f...`, Windows DLL `edb4493c...` |
| Observed | With `LATTICE_SYNC_MODE=full`, three acknowledged transactions reopened as rows 1,2 after the final frame was cut, removed or hidden by a valid header undercount. A four-row fixture with a multi-frame transaction returned only rows 1,2,3 when the final commit frame was cut or removed. A header undercount returned rows 1,2. |
| Source cause | `findLogEnd` treats a physically short/absent final declared frame as a torn unacknowledged tail, truncates it and lowers the header count. A lowered valid header count stops validation before the extra complete frames. No persistent post-sync boundary distinguishes the two histories. |
| Contract | Contradicts the proposed R1 no-silent-loss contract. Does **not** contradict the accepted 0.3.0 process-kill/hard-kill qualification, which did not claim post-acknowledgement storage integrity. |
| Consumer impact | A successful open after storage alteration is not proof of complete acknowledged history. A writable open destroys evidence in the file family. |
| Action | Publish [BASELINE-QUALIFICATION-ERRATUM.md](BASELINE-QUALIFICATION-ERRATUM.md); add a known-limitation regression; correct wording. Do not replace artifacts under this commission. |

## 2. Baseline and production findings

| ID | Severity | Status | Finding | Evidence | Action |
|---|---|---|---|---|---|
| SC-002 | Medium | Confirmed | The production baseline's read-only open does not replay pending WAL. A clean read-only open after acknowledged WAL commits returns no rows; damaged variants also return no rows. It is not a recovery audit path. | `evidence/baseline-reproduction.json`; read-only rows empty for clean and damaged cases. | Document precisely; do not present read-only as recovery. M-11. |
| SC-003 | High | Confirmed upstream and baseline | Unknown WAL record type with a valid checksum terminates the native process. Release v0.18.1 exits `0xc000001d`; source build and patched v0.15.0 exit `0xc0000005`. | `evidence/upstream-u2-baseline.json`; U-1 receipts for v0.18.1. | [UPSTREAM-U2-REPORT.md](UPSTREAM-U2-REPORT.md); no submission without authorization. |
| SC-004 | Medium | Confirmed | The local `artifacts/packages/LatticeDbSharp.0.3.0.nupkg` is not the published NuGet archive. Local: 5,035,846 bytes, `22e8fd57...`, 36 exports. Published: 5,974,974 bytes, `714a712f...`, 84 exports. | Package member inspection; BASELINE-INVENTORY. | Do not use the local archive as production identity; M-03/M-20/M-21. |
| SC-005 | Medium | Confirmed | Public wording ("durable", "durable first preview", "durable-recovery patch", "hard-kill recovery") can be read as a post-acknowledgement storage-integrity guarantee. The erratum shows that reading is unsafe. | README, `docs/native-runtime.md`, erratum. | Correct wording; M-01/M-02. |
| SC-006 | Medium | Confirmed | The compatibility table ends at 0.1.1 while 0.3.0 is published; native `upstream.json` lists macOS ARM64 as candidate although the published package ships it. | `docs/compatibility.md`, `native/upstream.json`, package members. | Update metadata; M-16/M-22. |
| SC-007 | Medium | Confirmed | The local 0.3.0 pack has only 36 verified exports while the published native member records 84. A mixed historical pack can be mistaken for the release. | Asset manifests. | Release-identity manifest and drift test; M-03/M-21. |
| SC-008 | Low | Confirmed | Read-write recovery of a truncated acknowledged family rewrites/truncates the WAL and checkpoints the database; the damaged family converges to the same WAL hash as a clean open. Evidence of the missing transaction is destroyed. | `evidence/baseline-reproduction.json` (output WAL `4d18c94f...` for clean and damaged). | Preserve the family before any writable open; consumer guidance. |

## 3. Upstream v0.18.1 findings

| ID | Severity | Status | Finding | Evidence | Action |
|---|---|---|---|---|---|
| SC-009 / U-1 | High | Confirmed on v0.18.1 release and source build | Removed, duplicated, reordered, invalid-number and invalid-prev-LSN middle frames are accepted. Removed/duplicate cases return rows 1,3 with row 2 acknowledged. Reorder/invalid identity return all rows despite invalid structure. | `evidence/upstream-u1-release.json`, `evidence/upstream-u1-source-build.json`; [UPSTREAM-U1-REPORT.md](UPSTREAM-U1-REPORT.md). | Prepared upstream report; no submission. |
| SC-010 / U-2 | High | Confirmed on v0.18.1 release and source build | Unknown record type crashes the process (see SC-003). | U-1 receipts; [UPSTREAM-U2-REPORT.md](UPSTREAM-U2-REPORT.md). | Prepared upstream report; no submission. |
| SC-011 / U-3 | High | Confirmed | v0.18.1 opens with rows 1,2 after final-frame truncation, removal or header undercount, in both read-write and read-only. The format has no positive newest-durable-boundary proof. | `evidence/upstream-v0181-truncation.json`. | Boundary design/owner decision; do not treat strict parsing as sufficient. |
| SC-012 | High | Confirmed historically | Strict mode rejects legitimate upstream power-loss/restore states and `lock=false`: Windows had 2 integration/restore failures and 6 crash failures; Linux strict had 3 integration failures and 6 crash failures. | Historical qualification records at `d467bd6`. | Must be resolved for any strict-mode upgrade; not a 0.3.0 issue. |
| SC-013 | Medium | Confirmed historically | Producer evidence included unasserted/observational rows; native suites were run without strict mode. | Qualification `d467bd6`, `QF-005`. | Treat observation sets as observations, not passes. |
| SC-014 | Medium | Confirmed historically | macOS ARM64 was not executed; Linux was WSL2, not bare metal; no physical power loss/OS crash. | Historical qualification finding `QF-006`. | Keep platform claim limited; future qualification. |

## 4. Architecture and design findings

| ID | Severity | Status | Finding | Evidence | Action |
|---|---|---|---|---|---|
| SC-015 | Blocking for that design | Confirmed | The dual-slot WAL v4 design is not qualified: 21 supported silent-loss combinations among 59 cases when the newest slot and latest frame are jointly damaged; both slots share one physical 4 KiB unit. | Historical design `42f3eb7` and independent qualification `40fc5b4`. | Preserve for comparison; do not implement. |
| SC-016 | Positive feasibility | Confirmed in model/smoke | The full-image reference protocol passed its supported model (3,410 complete, 311 refusals, zero supported losses) and a healthy native snapshot smoke. | Alt package, `PROTOCOL-MODEL-RESULTS.md`, `evidence/native-snapshot.json`. | Retain as research evidence; not a production architecture. |
| SC-017 | Fundamental limit | Confirmed in model | Coordinated rollback of both receipt histories can present a legitimate earlier state; detecting it needs a separately trusted high-water mark. | Alt package, ALT-05. | Owner decision if this is a product requirement. |
| SC-018 | High cost | Confirmed analytically | The full-image design writes approximately the whole image plus two receipt units and requires three barriers per changed transaction; a 1 KiB update to a 1 GiB database writes about 1 GiB. | `PERFORMANCE-MAINTAINABILITY.md`. | Disproportionate as a downstream default. |
| SC-019 | Open | Confirmed gap | No production publisher, real device barriers, platform bootstrap/locking, old-engine container gate, fencing or full semantic round trips were qualified. | Alt package limits; `ALT-09/ALT-10`. | Do not promote the reference to production. |

## 5. Managed wrapper findings

| ID | Severity | Status | Finding | Evidence | Action |
|---|---|---|---|---|---|
| SC-020 | High | Source-confirmed; managed behavior not dynamically reproduced | A commit can be durable before apply. `Commit` throws and leaves the transaction active on a non-`Ok`/non-`TransactionAborted` error. `Rollback` always consumes and can report success. `ExecuteWrite` attempts rollback after a commit exception. A caller can therefore infer a rollback that did not happen. | `LatticeTransaction.Commit/Rollback`, `LatticeDatabase.ExecuteTransaction`; QF-004 / RFE-003. | Conservative outcome contract; M-05 to M-08. |
| SC-021 | Medium | Confirmed | `Dispose` after a failed commit performs a best-effort rollback and cannot report an uncertain durable outcome. | `LatticeTransaction.Dispose`. | Document; make outcome explicit in M-05/M-06. |
| SC-022 | Medium | Confirmed | Durable streams are advertised in product material but are not bound in the managed 0.3.0 surface. | README/roadmap; PublicAPI files. | Bind or mark unsupported; M-14. |
| SC-023 | Low | Confirmed | Public API analyzer `Unshipped` file and some docs describe work already shipped. | `PublicAPI.Unshipped.txt`, README. | Reconcile; M-13. |

## 6. Qualification-method findings

| ID | Severity | Status | Finding | Evidence | Action |
|---|---|---|---|---|---|
| SC-024 | Info | Confirmed | The protocol model is not native qualification. Its zero-loss result applies only to the model and fault envelope. | Alt package; `PROTOCOL-MODEL-RESULTS.md`. | Keep model, native smoke and historical replay distinct. |
| SC-025 | Info | Confirmed | The 55 historical artifact checksums matched the committed Git bytes; the 69 historical IDs reconcile to 48 strict + 21 design. | Alt package `input-inventory.json`, `historical-cases.json`. | Preserve as evidence. |
| SC-026 | Info | Confirmed | The alternative package archive hash matches the expected value and its internal manifest verifies 26 files. | `evidence/alt-package-verify.txt`. | Preserve. |

## 7. Contradiction assessment

| Accepted claim | Contradicted? | Explanation |
|---|---|---|
| 0.3.0 process-kill/hard-kill recovery | No | The reproduced fault alters already-persisted bytes after acknowledgement; it is not a process kill with intact storage. |
| 0.3.0 close/reopen persistence on an intact family | No | Not tested under this fault and not contradicted. |
| Complete v2 frame checksum/middle/number refusal | No | The baseline still refuses these complete-frame cases. |
| Retrieval, ownership, locking, ABI, packaging results | No | Unrelated to this fault. |
| Proposed R1 no-silent-loss contract | **Yes** | The production baseline does not meet it under post-ack storage alteration. |
| Broad reading of "durable" as post-ack storage integrity | **Yes** | The erratum narrows that reading. |

## 8. Owner actions

1. Approve publication of the erratum and wording correction (M-01/M-02).
2. Decide whether R1 is binding for future production engines; if yes, prefer an upstream-owned boundary (Option C) over a downstream fork.
3. Authorize or decline U-1/U-2 submission.
4. Approve the managed conservative outcome contract before implementation.
5. Preserve the completed dual-slot design results and the full-image reference as comparison evidence; do not select a replacement architecture yet.

No finding authorizes a native replacement, consumer adoption, package publication or public upstream submission.
