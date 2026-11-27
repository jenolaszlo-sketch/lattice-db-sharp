# MANAGED-MAINTENANCE-ROADMAP

**Scope:** Managed-wrapper work that can proceed against the retained LatticeDbSharp 0.3.0 / patched LatticeDB v0.15.0 baseline.
**Status:** Prioritised plan only. No production change was implemented in this commission.
**Constraint:** Every item below is independent of adopting v0.18.1 unless explicitly marked shared.

## 1. Current baseline observations

| Area | Observed state |
|---|---|
| Native ownership | One `SafeHandle` per owned native handle; database children hold a reference; transaction/query/result release callbacks balance parent counts; finalizer paths are defensive. |
| Close | `LatticeDatabase.Close` refuses while transactions or queries are active; `CloseChecked` distinguishes a retained handle from a consumed handle; a non-`InvalidArgument` close error consumes the handle and is thrown. |
| Commit | `LatticeTransaction.Commit` completes the managed owner on `Ok` or `TransactionAborted`; other errors leave the transaction active and throw. |
| Rollback | `Rollback` consumes the transaction even when native rollback fails and throws the native error. |
| Scoped helpers | `ExecuteWrite` commits on callback success; on any exception it attempts `Rollback` if the transaction is not completed, then rethrows or aggregates. |
| Error model | Numeric native code and static message are preserved; query diagnostics have a separate exception type. There is no transaction-outcome or database-health state. |
| API surface | 0.3.0 exposes database/transaction/query/graph/retrieval/index/hash-embedding/serialize paths. Streams, admin edge scan, query-cache admin and embedding-client calls remain unbound. |
| AOT | `IsAotCompatible` is set; a Linux x64 NativeAOT smoke job exercises a bounded subset. Windows/macOS AOT and broader API coverage are not proven. |
| Packaging | The 0.3.0 package is verified in CI; the local `artifacts/packages` archive differs from the published NuGet archive; Windows PE output is not byte-reproducible; the compatibility table lags the shipped versions. |

## 2. Priority model

- **P0** protects the production claim and prevents consumer misuse. Documentation and evidence only.
- **P1** reduces the chance that a consumer treats an uncertain commit as rolled back. Managed-side changes with API/behavior impact.
- **P2** hardens ownership, close and error paths without changing the native engine.
- **P3** closes API/documentation gaps that mislead consumers.
- **P4** extends portability/AOT proof.
- **P5** makes artifact identity and release provenance auditable.
- **P6** adds regression coverage, including tests that intentionally pin current limitations.

## 3. Prioritised backlog

| ID | Priority | Work item | Independent of v0.18.1? | Rationale | Risk / effort | Gate |
|---|---|---|---|---|---|---|
| M-01 | P0 | Publish `BASELINE-QUALIFICATION-ERRATUM.md` and link it from README/compatibility docs. | Yes | A successful open must not be presented as proof of complete acknowledged history after storage alteration. | Low / low | Documentation review; no native change. |
| M-02 | P0 | Replace broad "durable" wording with explicit scope: process-kill/hard-kill qualified; post-ack storage alteration not a production guarantee; power-loss/storage-target unqualified. | Yes | Prevents overreading of "durable first preview" and "durable-recovery patch". | Low / low | Owner wording approval. |
| M-03 | P0 | Add a release-identity manifest that records package SHA-256, every native member SHA-256, nuspec commit, native pin, patch hashes and effective-source hash. | Yes | The local 0.3.0 archive is not the published archive (36 vs 84 exports); identity must be explicit. | Low / medium | Release engineering review. |
| M-04 | P0 | Add a regression test that pins the current final-frame truncation/removal/header-undercount behaviour as a **known limitation**, not a pass. | Yes | Makes the erratum executable and prevents accidental "fix" claims. | Medium / medium | Native test harness; must not crash the test host. |
| M-05 | P1 | Introduce an explicit commit-outcome contract: `Committed`, `NotCommitted`, `Indeterminate`; any changed read-write commit error is `Indeterminate` until native evidence exists. | Yes, conservatively | Current `Commit` throws and leaves the handle active; a later `Rollback` can report success after a possibly durable commit. | Medium-high / medium | Public API review; owner approval. |
| M-06 | P1 | Make the transaction state sticky after an indeterminate commit: reject retry, reject "rollback succeeded" claims, direct caller to reopen/reconcile, and keep `RecoveryRequired` a database state rather than a transaction outcome. | Yes, conservatively | Avoids implying atomic rollback after an unknown native outcome. | Medium / medium | Depends on M-05. |
| M-07 | P1 | Stop `ExecuteWrite`/`ExecuteRead` from automatically claiming rollback success after a commit error; surface the indeterminate outcome and preserve the original exception. | Yes | Scoped helpers currently attempt rollback after any commit exception. | Medium / low-medium | Depends on M-05/M-06. |
| M-08 | P1 | Audit `Dispose` after a failed commit: document that best-effort rollback is not a success claim and does not establish no durable effect. | Yes | Finalizer/`using` cleanup can hide an uncertain commit. | Low / low | Tests for exception preservation. |
| M-09 | P2 | Add ownership/close tests for: retained handle on active child, failed close, double dispose, finalizer-only release, query/result ordering, and rejected operation after close. | Yes | Protects the strongest existing property of the wrapper. | Low-medium / medium | No native API change. |
| M-10 | P2 | Audit native error propagation: every `-1..-16` code retained; query diagnostics preserved; no generic I/O collapse. | Yes | Consumers need stable codes for decision logic. | Low / low-medium | Error matrix tests. |
| M-11 | P2 | Document read-only behaviour precisely: the production baseline does not replay pending WAL in read-only mode; a clean crash can yield no rows. | Yes | Prevents misuse of read-only as a recovery audit. | Low / low | Erratum linkage. |
| M-12 | P2 | Bound and document `LATTICE_*` environment variables used by tests (`SYNC_MODE`, `STRICT_RECOVERY`, changefeed retention) and keep them out of the public contract. | Yes | Hidden process state is not a per-database contract. | Low / low | Configuration docs. |
| M-13 | P3 | Reconcile the public API analyzer files with the shipped 0.3.0 assembly; remove stale unshipped entries and record intentional omissions. | Yes | `PublicAPI.Unshipped.txt` still describes work already shipped. | Low / low | API review. |
| M-14 | P3 | Decide streams: bind the stable v0.15.0 stream surface or explicitly mark durable streams unsupported in the wrapper. Do not claim them in capabilities. | Yes for decision; binding work is larger | The README/product material mentions durable streams while the managed surface does not expose them. | Medium / medium-high | Owner scope decision. |
| M-15 | P3 | Reconcile `native/capabilities.json` duplicates, RID tiers and feature claims; make the schema reject duplicate keys. | Yes | Current metadata drifts from what is shipped and tested. | Low / medium | CI manifest check. |
| M-16 | P3 | Update `docs/compatibility.md` matrix through 0.3.0, including the published package hash and native member hashes. | Yes | The matrix currently ends at 0.1.1. | Low / low | Documentation review. |
| M-17 | P3 | Document deliberate omissions: admin edge scan, query-cache admin, borrowed deserialize, HTTP embedding client, and their rationale. | Yes | Prevents "missing API" confusion. | Low / low | Documentation. |
| M-18 | P4 | Extend NativeAOT/trim smoke beyond Linux x64 and beyond the bounded subset; cover Windows x64 and macOS ARM64, serialization, retrieval and error paths. | Yes | `IsAotCompatible` is a project property, not a proof for every path. | Medium / medium | Hosted RID runners. |
| M-19 | P4 | Add a clean-machine package consumer test for each shipped RID, including trim/AOT where claimed. | Yes | Package-only consumption is the real contract. | Medium / medium | CI release gate. |
| M-20 | P5 | Make release provenance reproducible: record source commit, patch hashes, native member hashes, package hash and build environment in one receipt. | Yes | The published and local archives differ; PE timestamps vary. | Medium / medium | Release engineering. |
| M-21 | P5 | Add a package-drift test that fails if the local pack's native member hashes do not match the release manifest. | Yes | Prevents another mixed 0.3.0 artifact. | Low / low-medium | CI. |
| M-22 | P5 | Align `native/upstream.json` RID tiers with the shipped package (macOS ARM64 is shipped but listed as candidate). | Yes | Metadata currently contradicts the release. | Low / low | Manifest review. |
| M-23 | P6 | Add external-process regression tests for U-1/U-2 behaviour on the baseline and on any future engine: removed/duplicate/reorder/invalid-LSN frames and unknown record type. | Yes for baseline; partly shared | A native crash cannot be tested in-process; an external harness is required. | Medium / medium | Test infrastructure. |
| M-24 | P6 | Add a crash-recovery matrix that distinguishes process kill, torn uncommitted tail, acknowledged truncation, header undercount and complete-frame corruption. | Yes | The current suite does not separate these fault classes. | Medium-high / medium | Native harness; expected results per erratum. |
| M-25 | P6 | Add a performance/regression guard for the existing retrieval and traversal paths; compare only like-for-like baseline builds. | Yes | Prevents unrelated regressions while durability work is paused. | Low-medium / medium | Benchmark harness. |

## 4. Independent versus upgrade-dependent

**Independent of v0.18.1 (can proceed against the retained baseline):** M-01 to M-17, M-20 to M-25, and the Windows/Linux portions of M-18/M-19.

**Shared with a future native upgrade:** the public outcome contract (M-05 to M-08) will need native outcome/state accessors to distinguish `NotCommitted` from `Indeterminate`; the conservative managed rule can land first. Stream binding (M-14) depends on the chosen native surface. AOT/package work must be repeated for any new native asset. Regression tests (M-23/M-24) become acceptance inputs for any upgrade.

**Requires owner approval before implementation:** any public API addition or behavior change (M-05 to M-08, M-14), any documentation claim change (M-01/M-02), and any release/packaging change (M-03, M-20 to M-22).

## 5. Recommended immediate sequence

1. **M-01/M-02/M-03** - make the claim and artifact identity truthful before any new consumer guidance.
2. **M-04/M-11/M-24** - make the limitation executable and distinguish fault classes.
3. **M-05 to M-08** - conservative commit-outcome semantics; this is the highest-value managed safety work that does not depend on a native upgrade.
4. **M-09/M-10** - ownership and error regression tests.
5. **M-13 to M-17** - API/documentation reconciliation.
6. **M-18 to M-25** - portability, packaging and coverage.

## 6. Non-goals

- No native engine replacement or patch in this roadmap.
- No v0.18.1 promotion.
- No consumer dependency upgrade.
- No NuGet publication.
- No claim that the managed wrapper can reconstruct data removed from persistent storage.
- No silent weakening of the proposed R1 requirement; any contract revision requires explicit owner approval.
