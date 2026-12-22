# Independent Assurance Report — LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-INDEPENDENT-ASSURANCE-01

**Assurance branch:** `commission/latticedbsharp-cdc-s03-g03-managed-boundary-independent-assurance-01`
**Assurance branch base:** `e68fcf7ba21226bb241489d447d01447b3c16aa5` (the tested implementation revision)
**Date:** 2026-12-22
**Predecessor:** LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-CORRECTIVE-REMEDIATION-01 (implementer disposition A)

> **Independence statement.** Every result below was independently produced by this commission. Predecessor
> claims were treated as hypotheses to falsify, not as accepted findings. Predecessor witnesses (W01–W14) were
> NOT relabeled; all independent witnesses carry the `IW-` prefix. Defect injection was performed only on an
> isolated experimental copy; the qualified candidate was never altered.

---

## IA-D01 — Commission admission and scope register

This commission independently verifies the corrected managed CDC implementation and produces an
evidence-driven recommendation on formal G03 acceptance. It does not authorize canonical integration,
publication, or S04/G04. It remains pinned to the qualified S01/G01 native revision `684fd053…` and does not
import anything from the concurrent native reconciliation commission.

## IA-D02 — Repository, revision and remote provenance report

Canonical repository `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git` (fetch+push `origin`).
All governing revisions resolved and independently verified:

| Baseline | Full SHA | Verified |
|---|---|---|
| Native S01/G01 | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | exists; pinned in `native/upstream.json` |
| Managed S02/G02 | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | exists; `origin/cdc/v2-managed-interop-s02-clean` |
| Original terminal S03/G03 | `a6c05af7b7220398dea3398492adad975658f904` | exists; `origin/cdc/v3-managed-implementation-s03` |
| Root-cause investigation | `47ab79bc5303eaf5c3efaa67ac83f6792789701f` | exists |
| Corrected implementation | `e68fcf7ba21226bb241489d447d01447b3c16aa5` | exists; tested by hosted run 50860938197 |
| Evidence-sealing | `9db0218df593ebce9cdc565b6a32dcb59c8d5e2a` | recovered full SHA; corrective branch tip |

Ancestry (verified via `git merge-base --is-ancestor`): S02 → corrected ✓; S03-terminal → corrected ✓;
corrected → sealing ✓. Corrective branch ancestry: `9db0218 → e68fcf7 → 0faddc9 → a6c05af → …`.

## IA-D03 — Protected baseline integrity report

- `origin/cdc/v2-managed-interop-s02-clean` = `9425c53e…` (unchanged).
- `origin/cdc/v3-managed-implementation-s03` = `a6c05af7…` (unchanged).
- `origin/main` = `5d98a9eb…` (untouched).
- Native S01/G01 clone at `684fd053…` with a clean working tree (no source modification).
- The corrected candidate and sealing revision were not modified by this commission. No force-push, no
  history rewrite, no worktree creation.

## IA-D04 — Evidence-sealing revision equivalence analysis (WP01)

`git diff --name-only e68fcf7 9db0218` returns exactly one file:
`docs/evidence/LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-CORRECTIVE-REMEDIATION-01/REMEDIATION-REPORT.md`
(193 insertions, documentation only).

No production source, test source, test discovery, test filters/exclusions, project files, package or native
dependencies, build scripts, workflow definitions, compiler settings, runtime configuration, native artifact
selection, or generated execution inputs changed between the implementation revision and the sealing revision.
**Qualification transfer from `e68fcf7` to `9db0218` is valid.** The extension-based claim was independently
confirmed by the file list, not assumed.

## IA-D05 — Predecessor evidence and deliverable audit

The predecessor's D01–D22 are present in
`docs/evidence/LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-CORRECTIVE-REMEDIATION-01/REMEDIATION-REPORT.md`.
Each predecessor claim was re-derived independently (see IA-D06–IA-D22 below). Two predecessor characterizations
required refinement:

1. **Native C ABI coverage gap** — the predecessor stated "no native test directly exercises the
   `lattice_cdc_*_v1` exports." Independently, `tests/cdc_abi.c` (31 KB) DOES behaviorally test all eight
   exports, but is referenced nowhere in `build.zig`, scripts, CI, or docs — it is **dormant**, not executed.
   The substance (exports not exercised in the executed pipeline) holds; the wording was imprecise. See IA-D22.
2. **Original S03/G03 scope** — the recovered charter defines S03/G03 as "Preservation & Publication," but the
   executed S03/G03 was "managed CDC public API." See IA-D23 (material limitation).

## IA-D06 — Historical 18-failure reproduction register (WP02)

Independently reconstructed against the original terminal candidate `a6c05af`:

- **17 tests** used `LatticeDatabase.OpenMemory(...)` in-memory fixtures and then called `EnrollCdc`. The
  native `enrollChangefeedCdc` (`src/storage/database.zig:6186` at `684fd053`) returns
  `DatabaseError.InvalidArgument` when `vfs == .memory or wal == null or !holds_lock`; the C mapper folds this
  into `PROTOCOL (-16)`. Confirmed by source inspection and reproduced by independent witness IW-01.
- **1 test** (`Cdc_survives_database_close_and_reopen`) opened a fresh GUID temp path with **no `Create = true`**
  (verified in the `a6c05af` source), producing `err_not_found (-4)` at the open boundary, never reaching
  enrollment. Confirmed by source inspection and reproduced by independent witness IW-03.

The predecessor's 17 + 1 decomposition is **accurate**. Both failure modes were independently reproduced
(IW-01, IW-03) and both corrections verified (69/69 IntegrationTests pass). No historical failure was
unexplained; none were merely "not reproduced."

## IA-D07 — Fixture migration and assertion-preservation analysis (WP03)

Test-by-test review of the 17 converted fixtures plus the reopen test:

- **Assertions preserved:** enrollment-result, status-field, anchor, token-verification, audit, trim,
  disposed-database, NC07 lease-counter, and changefeed-consumption assertions are all retained. No assertion
  was removed or downgraded to a bare success check.
- **Expected values not adjusted** to accommodate behavior; retention changed from `Last(2)/100` to `All(1)`,
  which the investigation confirmed as a supported configuration and which IW-02 independently verifies
  (`RetentionMode == All`).
- **Isolation:** each fixture uses a unique `lattice-cdc-{Guid:N}.ltdb` path; `IDisposable` cleanup removes
  `path`, `path-wal`, `path-journal`. xUnit creates a fresh class instance per test, so no cross-test path or
  residual-file dependence.
- **Parallel safety:** GUID-unique paths prevent database sharing; IW-10-equivalent (predecessor W10) and
  independent IW-02/IW-04 confirm no interference.
- **In-memory rejection remains explicitly tested** (predecessor W02; independent IW-01).
- **Semantic intent preserved:** the migration corrected an invalid test precondition (in-memory enrollment is
  unsupported by the qualified native contract) — it did NOT abandon a legitimate product requirement. The
  governing native contract (S01/G01) does not require in-memory CDC support; durable CDC identity requires
  file-backed WAL storage. Therefore the fixture migration is a valid precondition correction, not a
  concealment.

**Finding IA-F-02 (Minor):** the file-backed storage requirement is documented only in test-class XML docs, not
in consumer-facing public API docs or the README. See IA-D09/IA-D10.

## IA-D08 — F-02 public exception-contract assurance (WP04)

Independently verified:

- `NativeCdcErrorMap.ThrowIfFailed` now constructs the **public** `LatticeCdcException`; the internal
  `NativeCdcException` class is fully removed (zero references across `src/` and `tests/`).
- `LatticeCdcError` (public) carries numeric values identical to the former internal `NativeCdcError`
  (`Empty=1, None=2, Argument=-1 … Protocol=-16`), so the `(LatticeCdcError)Map(code)` cast is value-preserving.
- `LatticeCdcException` exposes public `Error`, `Operation`, `NativeCode`.
- **Independent consumer-level witnesses (IW-01, IW-06):** catch `LatticeCdcException` from a separate consumer
  assembly; confirm `Error == Protocol`, `NativeCode == -16`, `Operation == "cdc/enroll"`; confirm via
  reflection that the runtime type is public and exactly `LatticeCdcException` (no internal type escapes).
- **Consistency:** `GetCdcAnchor` constructs `LatticeCdcException` directly for `None`/`Gap` (richer messages);
  `ReadCdc` has a direct `Protocol` fallback; all other operations route through `ThrowIfFailed`. All paths now
  surface the public type.
- **Discrimination proven (IA-D20):** with the F-02 defect re-injected on an isolated copy, IW-01 and IW-06
  FAIL (exit 1); against the real candidate all 35 assertions PASS (exit 0).

The native `PROTOCOL(-16)` imprecision is **not** conflated with the managed exception exposure: F-02 (managed
exposure) is closed; F-03 (native error-code precision) remains a separate native residual.

## IA-D09 — Configuration boundary qualification (WP05)

| Configuration | Treatment | Independent witness | Result |
|---|---|---|---|
| File-backed + `Create=true` + retention | Positive | IW-02 | PASS |
| In-memory enrollment | Explicit rejection | IW-01 | PASS (Protocol/-16) |
| Existing DB reopen, `Create=false` | Positive persistence | IW-04, IW-05 | PASS |
| Missing DB + `Create=false` | Negative | IW-03 | PASS (throws; file not created) |
| Reopen of never-created DB | Negative (anti-recreation) | IW-03/IW-04 design | PASS |

Managed behavior matches the actual qualified native capabilities. Documentation completeness is addressed in
IA-D10.

## IA-D10 — Managed consumer-facing documentation audit (WP05/WP09)

- Public XML docs (`EnrollCdc`, `GetCdcStatus`, `GetCdcAnchor`, `AuditCdc`, `VerifyCdcToken`, `ReadCdc`,
  `TrimCdc`) declare `<exception cref="LatticeCdcException">` — consistent with the implementation.
- **Finding IA-F-02 (Minor):** neither the public API XML docs nor the README state that CDC enrollment requires
  file-backed storage and that in-memory databases do not support durable CDC enrollment (surfacing
  `PROTOCOL(-16)` under the current native contract). The README's `OpenMemory` examples concern vector search,
  not CDC, so no example is actively misleading, but the supported-configuration boundary is not stated where a
  consumer would encounter it. Recorded as a finding; qualification was NOT silently extended.

## IA-D11 — Independent durable CDC semantic witnesses (WP06)

Independent witness suite `IW-01`–`IW-07` (35 in-process assertions) plus `IW-05` process-boundary durability
(4 assertions). All PASS against the independently rebuilt native artifact. Expected outcomes were derived from
the native contract and public API, not from implementation logic. Witness source and logs:
`witnesses/IndependentWitness.cs`, `results/IA-in-process-witnesses.log`,
`results/IA-iw05-write-phase.log`, `results/IA-iw05-read-phase.log`.

## IA-D12 — Creation, reopening and persistence evidence (WP06)

**IW-05 process-boundary durability** (stronger than the predecessor's same-process reopen):
- Process 1 (`write`): open `Create=true`, enroll (history `2f1eca56-d0dd-48d8-9698-5a1ad9892295`), commit a
  node (lastSeq=2), exit.
- Process 2 (`read`, separate PID): reopen the SAME file with `Create=false`, recover tracking=True,
  history=`2f1eca56-…` (exact match), lastSeq=2.

This rules out database recreation, fixture reseeding, in-memory retained state, still-open native handle reuse,
and re-registration masking lost durable state. **Genuine durability across a fresh process boundary is
established.** No claim is made of power-loss durability or exactly-once delivery beyond the contract.

## IA-D13 — Checkpoint and recovery witness evidence (WP06)

The governing S03/G03 managed contract does not expose an explicit checkpoint/recovery API beyond
`Serialize`/`Deserialize` and WAL-backed commit durability. The durable-commit path was verified via IW-05
(committed sequence survives process boundary). **No independent checkpoint/recovery obligation was identified
in the recoverable managed contract; none was invented.** The predecessor made no checkpoint claim to verify.
Recorded as the applicable scope; not treated as a silent gap.

## IA-D14 — Native artifact provenance and hash inventory (WP07)

Independent assurance rebuild from verified source. Full inventory in
`results/IA-D14-native-provenance.md`:
- Source revision `684fd053…` (clean tree), Zig 0.16.0 archive SHA-256 `68659eb5…` verified against the pinned
  manifest, `managed-cdc=true` profile.
- Independent rebuild SHA-256 `DBD8B2F2F4EDBB984DBF6730704BC26BC2BB31DC3F2521B154F9D8C86131A1E9`.
- CDC exports verified present via CdcAbiTests executed against this artifact.
- The hosted run 50860938197 built its own per-job native artifacts via `Build-Native.ps1` (provenance
  pipeline verifies the pinned revision per job).

## IA-D15 — Managed/native ABI compatibility analysis (WP07/WP14)

- `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` passes against the independently rebuilt
  artifact: managed `NativeOpenOptionsV5` size/offsets match the native compiler-generated ABI manifest.
- P/Invoke signatures for the nine CDC/OpenV5 entry points were cross-checked against `include/lattice.h`
  during the investigation and re-confirmed consistent (handle = `nint`, `byte[]` buffers, `int` returns).
- No fallback library or stale artifact: the witness explicitly loads the artifact by path and reports
  `PinnedCommit = 684fd053…`, `IsCdcAvailable = True`.

## IA-D16 — Local execution and regression evidence (WP08)

Independent local replay (logs in `results/IA-D16-*.log`):

| Configuration | Passed | Failed | Skipped | Matches predecessor |
|---|---|---|---|---|
| IntegrationTests + native | 69 | 0 | 0 | yes |
| Tests + native | 22 | 0 | 1 | yes |
| Tests, no native | 18 | 0 | 5 | yes |

Build: 0 warnings, 0 errors. Runtime: .NET 8.0, SDK present. Exit codes 0 for all three runs.

## IA-D17 — Test isolation, skip and exclusion analysis (WP08)

The single native-mode skip (`Missing_explicit_native_library_has_actionable_diagnostics`) is a **legitimate
mutual-exclusion condition**: the test requires the native library resolver to be uninitialized, but in a
native-enabled run other tests initialize it first (the resolver caches `resolvedHandle`), so the environment
override cannot take effect. The behavior is still demonstrated in the non-native run (the test executes and
passes there) and was demonstrated in an isolated process during the investigation. This is an environment
requirement, not a concealed coverage omission. No other skips or exclusions exist; no test filters were
applied. The qualified test suite was not modified to force execution or conceal the skip.

## IA-D18 — Hosted qualification audit and replay evidence (WP09)

Hosted run **50860938197** (`cdc-qualification.yml`, `workflow_dispatch`) independently audited:

- **headSha = `e68fcf7ba21226bb241489d447d01447b3c16aa5`** (exact implementation revision).
- Conclusion: success; all 4 jobs success (native-ubuntu-x64, native-windows-x64, native-macos-arm64, cabi-test).
- Workflow blob at `e68fcf7` = `3c31bc44…` (matches).
- Ubuntu job log: `Verify-UpstreamManifest.ps1 -VerifyRemote` verified the contract at `684fd053…`; Zig 0.16.0;
  IntegrationTests 69/69; Tests 22 + 1 skip. Windows and macOS jobs report identical counts.
- **Anomaly investigated and cleared:** a `Commit: b8a594ea…` line in the job log is the **GitHub Actions hosted
  compute agent's** own commit (runner-image-provisioner banner, "Hosted Compute Agent, Version 20261111.635",
  Azure eastus2), NOT a repository commit. That SHA does not exist in the repository. No candidate-identity
  discrepancy.

No independent hosted replay was executed by this commission (to avoid unnecessary hosted load); the predecessor
run was audited from its raw logs and its headSha binding was independently confirmed.

## IA-D19 — Independent witness register (WP10)

| ID | Requirement/risk | Expected | Actual | Platform | Disposition |
|---|---|---|---|---|---|
| IW-01 | In-memory enrollment rejection + F-02 public type | throws public LatticeCdcException, Protocol/-16, cdc/enroll, runtime type public & exact | PASS (8 assertions) | win-x64 local | PASS |
| IW-02 | File-backed enrollment positive | succeeds; tracking/anchors/history/retention | PASS (5) | win-x64 local | PASS |
| IW-03 | Missing DB without Create rejected | throws; file not created | PASS (3) | win-x64 local | PASS |
| IW-04 | Genuine reopen preserves state | tracking/history/sequence preserved | PASS (3) | win-x64 local | PASS |
| IW-05 | Durability across process boundary | history/sequence survive fresh process | PASS (4) | win-x64 local, 2 processes | PASS |
| IW-06 | Multiple CDC error paths throw public type | GetCdcAnchor None/2; VerifyCdcToken foreign | PASS (5) | win-x64 local | PASS |
| IW-07 | Error-code mapping + public exception surface | enum values; public members | PASS (9) | win-x64 local | PASS |

Total: 35 in-process + 4 process-boundary = **39 independent assertions, all PASS**. Witness source:
`witnesses/IndependentWitness.cs`. These are NEW witnesses, not relabeled predecessor W01–W14.

## IA-D20 — Negative-control discrimination report (WP10)

Defect-injection on an isolated experimental copy (never the qualified candidate): the F-02 fix was reverted so
`ThrowIfFailed` throws an internal `InternalCdcDefectException` instead of the public `LatticeCdcException`.

- **With defect:** IW-01 "catchable as public LatticeCdcException" FAIL; IW-06 "VerifyCdcToken … public" FAIL;
  exit code 1. (Log: `results/IA-defect-injection-discrimination.log`.)
- **Without defect (real candidate):** all 35 assertions PASS; exit code 0.

The witnesses **detect the targeted defect** rather than merely executing a failing path. Discriminating controls
also cover: missing initial creation (IW-03 would fail if the DB were silently created), loss of persistence
across reopen (IW-04/IW-05 would fail if state were recreated or in-memory), and public-vs-internal exception
exposure (IW-01/IW-06). Note: `GetCdcAnchor`'s direct `LatticeCdcException` construction for None/Gap is
unaffected by the `ThrowIfFailed` injection, which correctly localizes the control to the `ThrowIfFailed` path.

## IA-D21 — F-03 residual assessment (WP11)

F-03 is accurately characterized: the native public header (`include/lattice.h`) does not document the
file-backed/WAL/lock enrollment preconditions, and the C ABI maps the precondition violation to `PROTOCOL(-16)`
rather than a more specific code. Independently confirmed:
- The managed implementation exposes this **truthfully** (IW-01 observes Protocol/-16 and documents it as the
  current native behavior).
- The managed implementation does **not** claim more precise native error semantics than available.
- Managed documentation (test-class) communicates the restriction; consumer-facing docs are incomplete (IA-F-02).

**Acceptance implication:** F-03 is a native-side residual. It is compatible with qualified managed scope because
the managed boundary faithfully surfaces the native outcome. It does NOT block managed corrective qualification,
but formal G03 acceptance should note it as a native residual routed to
`LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01`. This commission did not fix F-03.

## IA-D22 — Native public CDC C ABI coverage-gap assessment (WP12)

Independently verified against the native source at `684fd053`:
- `tests/integration/cdc_bridge_test.zig` exercises CDC via the **Zig-internal API** (`db.enrollChangefeedCdc`),
  not the public C ABI.
- `tests/cdc_abi.c` (31 KB) IS a C harness that behaviorally drives all eight `lattice_cdc_*_v1` exports
  (including `test_enroll_and_identity`), but it is referenced **nowhere** in `build.zig`, scripts, CI, or docs.
- Therefore the exports are **not executed in the native build/test pipeline**; the C ABI test is dormant.

**Evidence categories distinguished:** (1) general C ABI smoke coverage — exists (`native/probes/abi.c`, run by
`Build-Native.ps1`); (2) exported CDC symbols — verified; (3) managed invocation of CDC exports — verified by
this commission's witnesses; (4) native CDC implementation testing — Zig-internal tests exist; (5) direct public
CDC C ABI behavioral testing — **source exists but is dormant/unexecuted**.

**Classification:** a documented native residual compatible with qualified managed scope, but its characterization
should be refined: it is not that "no test exists," but that the existing C ABI test is not wired into the
pipeline. `LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01` is the appropriate remediation authority (wire
`cdc_abi.c` into the native build and qualify it). Not a managed blocker.

## IA-D23 — Original S03/G03 acceptance reconciliation (WP13)

**Material limitation (Finding IA-F-01, Major):** the recovered governing charter
(`docs/evidence/LATTICEDBSHARP-NATIVE-MANAGED-CDC-INTEGRATION-01/D-R03`, `D-R08`, `D-R10`) defines **S03/G03 as
"Preservation & Publication"** (release evidence, NuGet readiness, owner authorization, Andirit baseline). The
executed S03/G03 work (commits `4017c62`–`a6c05af`, and the corrective candidate) is **"managed CDC public API
implementation and qualification"** — a redefined stage scope. The authoritative acceptance register for the
executed (managed-CDC-API) S03/G03 scope is **not recoverable** from repository evidence; the remediation
commission's G01–G17 register is NOT a substitute and was not used as one.

De facto acceptance criteria for the executed scope were reconstructed from the test obligations and the native
contract (CDC public API surface; enrollment/status/anchor/audit/verify/read/trim; durable semantics; NC07;
cross-platform hosted qualification). These were independently verified (IA-D06–IA-D20). However, because the
formal original acceptance register is unavailable/ambiguous, **this commission cannot certify that "all original
S03/G03 acceptance conditions are satisfied"** in the strict sense required for an unconditional disposition A.

The charter's original S03/G03 (Preservation & Publication) was never executed and remains not-started; it is
out of scope for this managed-CDC assurance and was not conflated with it.

## IA-D24 — Independent findings register

| ID | Severity | Finding | Impact | Recommended action | Acceptance implication |
|---|---|---|---|---|---|
| IA-F-01 | Major | Original S03/G03 acceptance scope ambiguity: charter S03 = Preservation/Publication; executed S03 = managed CDC API; authoritative register for the executed scope not recoverable from repo | Prevents strict certification that "all original S03/G03 conditions satisfied" | Owner clarification of the governing acceptance register for the managed-CDC scope | Withholds unconditional A; supports B |
| IA-F-02 | Minor | Consumer-facing docs (public XML + README) omit the file-backed/in-memory CDC boundary | Consumers not told enrollment requires file-backed storage | Add configuration-boundary statement to public API docs/README | Non-blocking; documentation condition |
| IA-F-03 | Minor | Native C ABI CDC test (`tests/cdc_abi.c`) exists but is dormant (not in `build.zig`) | Public CDC C ABI not exercised in native pipeline | Native reconciliation commission to wire and qualify it | Native residual; not a managed blocker |
| IA-F-04 | Observation | F-03 native PROTOCOL(-16) masking + undocumented preconditions | Misleading error code for unsupported enrollment | Native contract reconciliation commission | Native residual; truthfully surfaced by managed boundary |

No Critical findings. No Major defect invalidates the central managed implementation.

## IA-D25 — Assurance gate disposition matrix

| Gate | Obligation | Disposition | Basis |
|---|---|---|---|
| IA-G01 | Candidate identity, repo, remote provenance | PASS | IA-D02, IA-D18 (headSha binding; runner-commit anomaly cleared) |
| IA-G02 | Protected baseline integrity | PASS | IA-D03 |
| IA-G03 | Evidence-sealing revision equivalence | PASS | IA-D04 (doc-only diff) |
| IA-G04 | Predecessor deliverable integrity | PASS | IA-D05 (D01–D22 present; claims re-derived) |
| IA-G05 | Historical 18-failure reconciliation | PASS | IA-D06 (17+1 reproduced; corrections verified) |
| IA-G06 | Fixture semantic preservation | PASS | IA-D07 (assertions preserved; precondition correction) |
| IA-G07 | F-02 public exception-contract qualification | PASS | IA-D08, IA-D20 (witnesses + discrimination) |
| IA-G08 | Supported/unsupported config boundaries | PASS | IA-D09 |
| IA-G09 | Managed consumer-facing documentation | PARTIAL | IA-D10 (IA-F-02: boundary not in consumer docs) |
| IA-G10 | Independent durable CDC behavioural qualification | PASS | IA-D11, IA-D12 (39 assertions) |
| IA-G11 | Creation, reopening, persistence qualification | PASS | IA-D12 (process-boundary durability) |
| IA-G12 | Checkpoint and recovery semantics | NOT APPLICABLE | IA-D13 (no explicit managed checkpoint/recovery obligation in recoverable contract; justified) |
| IA-G13 | Native artifact provenance and runtime loading | PASS | IA-D14, IA-D15 |
| IA-G14 | Managed/native ABI compatibility | PASS | IA-D15 |
| IA-G15 | Local execution and regression reconciliation | PASS | IA-D16 |
| IA-G16 | Test isolation, skips, exclusions | PASS | IA-D17 (legitimate mutual-exclusion skip) |
| IA-G17 | Hosted cross-platform qualification | PASS | IA-D18 (4/4 jobs; 3 platforms; counts verified) |
| IA-G18 | Independent witness validity | PASS | IA-D19 (39 new IW assertions) |
| IA-G19 | Discriminating negative controls | PASS | IA-D20 (defect injection detected) |
| IA-G20 | F-03 residual characterization | PASS | IA-D21 (accurately characterized; native residual) |
| IA-G21 | Native C ABI coverage-gap characterization | PASS | IA-D22 (refined: dormant test exists) |
| IA-G22 | Original S03/G03 acceptance traceability | PARTIAL | IA-D23 (IA-F-01: scope ambiguity; register not recoverable) |
| IA-G23 | Findings classification and disposition consistency | PASS | IA-D24 (no Critical; dispositions consistent) |
| IA-G24 | Evidence reproducibility and completeness | PASS | IA-D26 |
| IA-G25 | Final integrity, synchronization, scope compliance | PASS | IA-D28 |

Two PARTIAL dispositions (IA-G09 documentation, IA-G22 original-acceptance traceability) and one NOT APPLICABLE
(IA-G12, justified). No FAIL, no BLOCKED.

## IA-D26 — Reproducibility instructions and evidence manifest

Reproduce independent witnesses:
1. Native artifact: clone `jenolaszlo-sketch/latticedb` at `684fd053…`; verify Zig 0.16.0 archive SHA against
   `native/zig-toolchains.json`; `zig build shared -Dtarget=x86_64-windows-gnu -Doptimize=ReleaseFast
   -Dmanaged-cdc=true -Dcdc-build-id=<64hex> -j1`.
2. In-process witnesses: build `witnesses/IndependentWitness.csproj` (references the public LatticeDbSharp);
   set `LATTICEDBSHARP_NATIVE_LIBRARY` to the artifact; run → expect exit 0, 35 PASS.
3. Process-boundary durability: run `IndependentWitness.exe write <path>` then `IndependentWitness.exe read <path>`
   as separate processes → expect exit 0 each, history/sequence preserved.
4. Defect injection (isolated copy only): revert `ThrowIfFailed` to throw an internal exception; rebuild the
   variant witness → expect exit 1 with IW-01/IW-06 FAIL.

Evidence manifest: `witnesses/` (witness source + defect-injection source), `results/` (witness logs, local test
logs, native provenance, defect-injection log). Hosted evidence: run 50860938197 (audited from raw logs).

## IA-D27 — Qualification recommendation and residual obligations

**Recommendation: withhold unconditional formal G03 acceptance; award independent conditional qualification
(disposition B).** Core managed CDC correctness is independently established. Residual obligations before
unconditional G03 acceptance:
1. **IA-F-01 (Major):** owner clarification of the governing original S03/G03 acceptance register for the
   executed managed-CDC scope (charter S03 = Preservation/Publication vs executed scope = managed CDC API).
2. **IA-F-02 (Minor):** add the file-backed/in-memory configuration boundary to consumer-facing documentation.
3. **IA-F-03/IA-F-04 (native residuals):** route to `LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01` (wire and
   qualify `cdc_abi.c`; document enrollment preconditions; review PROTOCOL(-16) mapping). Any resulting native
   replacement requires a separate managed/native compatibility qualification.

## IA-D28 — Final integrity and remote synchronization report

- Working tree clean at the assurance branch base; assurance evidence committed to the dedicated assurance
  branch (no modification of protected baselines or the corrected candidate).
- No worktrees, no force-push, no history rewrite, no destructive cleanup.
- Remote synchronization is reported in the final owner report after push.

## IA-D29 — Final independent assurance owner report

See the final owner report delivered with this commission. Terminal disposition: **B — Independent conditional
qualification established.**
