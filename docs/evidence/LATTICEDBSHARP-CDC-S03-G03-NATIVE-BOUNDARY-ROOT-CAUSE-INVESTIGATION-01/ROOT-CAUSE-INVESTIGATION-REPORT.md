# Root-Cause Investigation Report — F-01 CDC Enrollment PROTOCOL (-16)

**Commission:** LATTICEDBSHARP-CDC-S03-G03-NATIVE-BOUNDARY-ROOT-CAUSE-INVESTIGATION-01
**Investigation branch:** `commission/latticedbsharp-cdc-s03-g03-native-boundary-root-cause-investigation-01`
**Managed repository:** `jenolaszlo-sketch/lattice-db-sharp`
**Native repository:** `jenolaszlo-sketch/latticedb`
**Date:** 2026-12-21

---

## D01 — Governing baseline and repository admission receipt

| Baseline | Full SHA | Verified | Status |
|---|---|---|---|
| Native S01/G01 | `684fd053c11a349ed283dcec2f459540e1c9cfb7` | `git rev-parse` in managed `native/upstream.json` and native clone | Immutable; NOT modified |
| Managed S02/G02 | `9425c53e1e9907855e2ad1b0340f8350cea29f2e` | `git rev-parse`; merge-base of S03 lineage | Immutable; NOT modified |
| Initial S03 hosted candidate | `b974a25559a6e81e318a3591005192cca3003fee` | `git rev-parse` | Historical; preserved |
| Terminal S03/G03 candidate | `a6c05af7b7220398dea3398492adad975658f904` | `git rev-parse` == `origin/cdc/v3-managed-implementation-s03` | Qualification incomplete; preserved |

Ancestry (A01): `a6c05af → b974a25 → fecf795 → 93fd6f0 → bd0cea0 → 92e3b6b → 2d05813 → bc01ab6 → 0051b05 → 132fbb2 → ca3fc87 → 4017c62 → 9425c53`.
All investigation work was performed in an isolated clone at `C:\temp\lattice-cdc-investigation\native-repo` (detached HEAD at `684fd053`) and in the managed repository on the dedicated investigation branch. No worktrees were created; no canonical branch was modified.

### A01 — exact changes S02 → S03 (managed)

`git diff --stat 9425c53..a6c05af` (summary): S03 added the public CDC API (`LatticeCdcTypes.cs`, CDC methods in `LatticeDatabase.cs`), `PublicAPI.Unshipped.txt` entries, 20+ CDC behavioral tests, workflow updates, qualification reports, and the corrective/regression-witness commits. No existing S02 P/Invoke binding, struct layout, or acceptance criterion was modified.

---

## D02 — Historical hosted campaign reconciliation

Relevant hosted runs on `cdc/v3-managed-implementation-s03` (chronological):

| Run | Event | head_sha | Conclusion | Classification |
|---|---|---|---|---|
| `50580174192` | push | `4017c62` | failure | Historical — ABI probe stub era (pre-`25e7560` lineage) |
| `50635775736` | push | `ca3fc87` | failure | Governing lineage — F-01 present |
| `50640786753` / `50640813465` | push/dispatch | `132fbb2` | failure | Superseded — F-01 present |
| `50641855418` / `50641872557` | push/dispatch | `0051b05` | failure | Superseded — F-01 present |
| `50642501690` / `50642508100` | push/dispatch | `bc01ab6` | failure | Superseded — F-01 present |
| `50643005496` | dispatch | `2d05813` | failure | Superseded — F-01 present |
| `50644023587` / `50644041442` | push/dispatch | `92e3b6b` | failure | Superseded — F-01 present |
| `50644670992` | push | `bd0cea0` | cancelled | Infrastructure cancellation (concurrency) |
| `50644698006` | dispatch | `bd0cea0` | failure | Superseded — F-01 present |
| `50645143145` | dispatch | `93fd6f0` | failure | Superseded — F-01 present |
| `50645793206` | dispatch | `fecf795` | failure | Superseded — F-01 present |
| `50646612546` | push | `b974a25` | failure | **Governing F-01 evidence run** |
| `50646629876` | dispatch | `b974a25` | failure | Corroborating run |

Every run used the same pinned native provenance (`684fd053`, header SHA-256 `c26921a3…`, `managed-cdc=true`) and `-p:DefineConstants=LATTICEDBSHARP_NATIVE_TESTS`. Run `50646670992`'s cancellation is recorded as infrastructure, distinct from behavioral failure.

---

## D03 — Normalized F-01 failure register (A03)

Raw artifact reconciliation of run `50646612546` (ubuntu job `156278542243`) shows the 18 failures resolve into exactly TWO distinct causal signatures — not one:

**Signature 1 — 17 tests: in-memory enrollment refused (`cdc/enroll: Protocol`, -16).**
`EnrollCdc` on `LatticeDatabase.OpenMemory(...)` throws before any database work of interest. First failing operation: `lattice_cdc_enroll_v1`.

**Signature 2 — 1 test: file-backed open without Create (`database/open failed with -4: Not found`).**
`Cdc_survives_database_close_and_reopen` opens a fresh temp-file path with `Create = false`; the native open returns `err_not_found (-4)` at `LatticeDatabase.Open` (line 252 of the test). This test NEVER reached enrollment — it is a separate test-configuration defect, not an enrollment failure.

Conclusion: all 18 failures share the *reported* enrollment error in only 17 cases; the campaign's "all 18 converge on enrollment" claim from the G03 report is corrected by this register.

---

## D04 — Native error-return path inventory (B01)

Native source at `684fd053` (Zig; file `src/api/c_api.zig`, `src/storage/database.zig`):

`lattice_cdc_enroll_v1` (c_api.zig:3177) return paths, in evaluation order:

1. `history == null` or `acquireDb` fails → `argument (-1)`
2. `ensureActiveDbLocked` != ok → `io (-14)` / `argument (-1)`
3. `db.failed` → `io (-14)`
4. `db.read_only` → `read_only (-13)`
5. `db.hasActiveWriter()` → `busy (-12)`
6. `db.enrollChangefeedCdc(history)` error switch:
   - `HistoryGap` → `gap (-5)`; `TrackingUnavailable` → `unenrolled (-4)`; `AnchorMismatch` → `mismatch (-9)`; `OutOfMemory` → `memory (-15)`; `InvalidRecord` → `corrupt (-11)`
   - **everything else → `mapDatabaseErrorCdc(e)`**

`mapDatabaseErrorCdc` (c_api.zig:3102-3114) explicitly maps: IoError→io, ReadOnly→read_only, TransactionConflict→busy, OutOfMemory→memory, ChangesTrimmed→gap, ChangefeedOff→disabled, InvalidDatabase→corrupt, ValueTooLarge→size; **`else => .protocol`**.

`enrollChangefeedCdc` (database.zig:6181-6214) precondition chain, in order:

1. `read_only` → `DatabaseError.ReadOnly` → `-13`
2. `failed` → `IoError` → `-14`
3. `active_writer_txn_id != null` → `TransactionConflict` → `-12`
4. `changefeed_retention == .off` → `ChangefeedOff` → `-3` (DISABLED)
5. **`self.vfs == .memory or self.wal == null or !self.page_manager.holds_lock` → `DatabaseError.InvalidArgument`** → **NOT in the explicit map → falls to `else => .protocol` → `PROTOCOL (-16)`**  ← **the F-01 condition**
6. zero history → `InvalidRecord` → `-11`
7. existing foreign history → `InvalidRecord` → `-11`; same complete identity → idempotent OK
8. non-zero last sequence → `HistoryGap` → `-5`; flags-without-identity → `TrackingUnavailable` → `-4`
9. persistence steps (`enableChangeTransactions`, `enableChangefeedAnchors`, `setCdcHistory`, `sync`) → mapped or protocol

**The responsible condition is line 6186 of `src/storage/database.zig`: CDC enrollment refuses databases whose VFS is in-memory, whose WAL is absent, or whose page manager does not hold the file lock; the resulting `InvalidArgument` is folded into `PROTOCOL (-16)` by the C layer.**

---

## D05 — Native CDC protocol and initialization contract (B02)

Reconstructed from `include/lattice.h` (lines 891-986) and implementation:

**Documented requirements (public header):**
- Probe `lattice_cdc_info_v1` before any other CDC call; a library reporting fewer than all seven bits must not be used.
- Enrollment requires: writable, quiescent, unenrolled database with no retained events (header lines 928-936).
- `lattice_open_v5` accepts `changefeed_retention` (1=all, 2=last, 3=age, 4=off) with value ≥1 for LAST/AGE.

**Undocumented implementation requirements (inferred from source, database.zig:6186):**
- The database must be **file-backed** (VFS != memory).
- A **WAL must exist** (created when `enable_wal && !read_only`).
- The **page manager must hold the file lock** (open with `lock = true`, not read-only).

**Retention semantics (changefeed.zig:1126-1134):** mode 0 → C layer passes `null` → database default; mode 1 → `keep_all` (value ignored); mode 2/3 → require value ≥ 1 (otherwise `lattice_open_v5` itself returns `InvalidArgument`); mode 4 → `off` (enrollment → DISABLED -3).

**Distinct:** the header documents four preconditions; the implementation enforces seven. The three undocumented preconditions are exactly what the managed tests violated.

---

## D06 / D07 — Managed/native ABI conformance report and executable layout witnesses (C01)

- Struct layouts are contract-verified by the existing hosted `CdcAbiTests.Managed_open_options_v5_match_the_pinned_native_abi` (offsets/sizes checked against the native compiler-generated `abi.json`, all 3 platforms, passing in every hosted run). This includes `NativeOpenOptionsV5.changefeed_retention` (offset verified) and `changefeed_retention_value`.
- Independent executable layout witness: the D09 C witness embeds a transcription of `lattice_open_options_v5` from `include/lattice.h` and passes `sizeof(...)` in `struct_size`; the native accepts it (`open_v5` rc=0) on the governing artifact — an executable confirmation that managed-equivalent option bytes are ABI-conformant.
- P/Invoke signatures were audited line-by-line against `include/lattice.h` for all 9 CDC symbols plus `lattice_open_v4/v5`, `lattice_begin/commit/rollback`, `lattice_node_create`, `lattice_close`: parameter order, types, const-ness, handle representation (`lattice_database*` → `nint`), and return types conform. `CdcEnroll(nint, byte[16])` matches `int32_t lattice_cdc_enroll_v1(lattice_database*, const uint8_t history[16])` exactly.
- **Conclusion: no managed ABI discrepancy.** The boundary faithfully delivers the intended values (proven end-to-end by M1 succeeding).

---

## D08 — Managed initialization and enrollment trace (C02)

Managed call sequence (S03, `LatticeDatabase.Open` → `EnrollCdc`):

1. `Open(path, options)` → `LatticeNative.Version` (loads native, pins `684fd053`, version 0.19.0)
2. `useV5` = any of ChangefeedRetention/SyncMode/FullFsync/VectorMetric/VectorM/VectorEfConstruction non-zero
3. V5 branch: probe `LatticeNative.CdcCapabilities` (added during G03 corrective attempts), then `NativeMethods.OpenV5(path, in opts, out handle)`
4. Common: `NativeError.ThrowIfFailed`, null-handle check, construct `LatticeDatabase`
5. `EnrollCdc(Guid)`: gate checks → probe `LatticeNative.CdcCapabilities` → `NativeMethods.CdcEnroll(handle.DangerousGetHandle(), history.ToByteArray())`
6. Non-zero → `NativeCdcErrorMap.ThrowIfFailed` → maps -16 to `NativeCdcError.Protocol`

This sequence is contract-correct. Trace comparison against D05 shows the ONLY divergence from a succeeding path is the database placement (in-memory vs file-backed) — confirmed differentially by D09/D12.

---

## D09 — Standalone public C ABI behavioural witness

Source: `witness/cdc_abi_witness.c` (this directory). Loads the qualified artifact at runtime (`LoadLibraryA`/`GetProcAddress` — mirroring the managed P/Invoke path), no managed code, no internal APIs. Scenarios W0-W5 as documented in the source header.

**Windows x64 result (local, artifact `…native-repo/zig-out/bin/lattice.dll` built from `684fd053` at ReleaseFast, managed-cdc=true, cdc-build-id `1111…`):**

```
W0 cdc_info rc=0 bits=0x7f                       PASS (capability negotiation OK)
W1 open_v5(file) rc=0                            PASS
W1 cdc_enroll(file) rc=0                         PASS  <-- enrollment SUCCEEDS via public C ABI
W4 cdc_enroll(file, foreign) rc=-11              PASS  <-- foreign identity refused (corrupt)
W5 begin/node_create/commit rc=0                 PASS
W5 cdc_status retention=1 tracking=1 anchors=1 last_seq=2   PASS
W2 open_v5(:memory:) rc=0; cdc_enroll rc=-16     PASS  <-- F-01 EXACTLY reproduced
W3 cdc_enroll(:memory:, retention=default) rc=-3 PASS  <-- negative control
=== witness summary: 0 failure(s) ===
```

Full log sealed at `witness/c-win-x64-abi-witness.log`.

**Interpretation (D04 matrix): Native C ABI = Success on file-backed; Failure (-16) on in-memory. Managed = Success on file-backed (M1); Failure (-16) on in-memory (M2). The native behavior and the managed behavior are IDENTICAL for matched scenarios — the managed boundary transmits the native outcome faithfully.**

---

## D10 / D11 — Native reference comparison; positive and negative controls

- **Native reference:** the native repository's own CDC qualification fixture (`tests/integration/cdc_bridge_test.zig`, `G01_T01_LEDGER` at 684fd053) enrolls via `Database.enrollChangefeedCdc` on a **file-backed** path (`cdc_bridge_ledger.ltdb`) opened with `.create = true` and retention `.keep_all`. Enrollment succeeds there. The managed tests' `OpenMemory()` shape was never a supported enrollment fixture in the native project.
- **Positive control:** W1/W5 (file-backed enroll + commit + status) — passes; enrollment is genuinely exercised (status shows tracking=1, anchors=1, last_seq=2 after a committed node).
- **Negative controls:** W3 (retention off → DISABLED -3, documented code) and W4 (foreign identity refused -11). Disabled-CDC rejection demonstrated; the positive witness does not bypass enrollment.

---

## D12 — Managed/native differential witness

Source: `witness/ManagedDifferentialWitness.cs` + `managed-differential.csproj`. Matches D09 scenario-for-scenario through the managed public API against the SAME artifact.

**Windows x64 result (local):**

```
M0 native available / CDC capabilities available      PASS
M1 EnrollCdc(file) succeeded                          PASS
M1 status retention=1 tracking=True anchors=True lastSeq=2   PASS
M1 status history matches enrolled identity           PASS
M2 EnrollCdc(:memory:) threw NativeCdcException: cdc/enroll: Protocol   PASS (F-01 reproduced)
F-02 public API leaks internal NativeCdcException     PASS (finding, see D19)
M3 EnrollCdc(:memory:, default retention) Disabled    PASS
=== managed differential witness summary: 0 failure(s) ===
```

Full log sealed at `witness/win-x64-managed-differential.log`.

**First point of divergence: none between native and managed for matched scenarios. The divergence is database placement.** A file-backed database enrolls successfully through the managed API; an in-memory database is refused by the native precondition check and surfaces as PROTOCOL.

---

## D13 / D14 / D15 — Artifact provenance, runtime identity, configuration reconciliation (Phase E)

- **D13:** Witness artifact built from native clone at detached HEAD `684fd053c11a349ed283dcec2f459540e1c9cfb7`, `zig build shared -Dtarget=x86_64-windows-gnu -Doptimize=ReleaseFast -Dmanaged-cdc=true -Dcdc-build-id=1111…`, Zig `0.16.0` archive SHA-256 verified against the managed repo's pinned `native/zig-toolchains.json` (`68659eb5…` → matched exactly before extraction). The hosted G03 artifacts were produced by the same `Build-Native.ps1` provenance pipeline (clone → verify commit → verify header blob → build → probe → verify exports) on every run; `asset.json` records upstreamCommit `684fd053` on all platforms.
- **D14:** The managed resolver loads exactly one library from `LATTICEDBSHARP_NATIVE_LIBRARY`; hosted runs stage the library at `native/staging/<rid>/` produced in the same job. The witness output prints `LatticeNative.PinnedCommit = 684fd053…` and `IsCdcAvailable = true`, and `cdc_info` reports `bits=0x7f` — the loaded binary is the pinned managed-CDC profile. No stale/system library involvement: the witness explicitly loads the artifact by path.
- **D15:** Capability reporting (0x7f, all seven bits) is consistent with the exported symbol set and with W1 succeeding on file-backed databases. The inconsistency is NOT configuration: the artifact is fully functional for its documented + implemented contract. What is inconsistent is the *contract surface*: capabilities advertise enrollment while the implementation refuses it for in-memory databases without documenting that restriction (see D19).

---

## D16 — S01/G01 qualification coverage reconciliation (Phase F)

1. **Did G01 demonstrate successful CDC enrollment through the public C ABI?** No. At `684fd053` no native test invokes `lattice_cdc_enroll_v1` (or any `lattice_cdc_*_v1` symbol) — verified by source search (`tests/unit`, `tests/integration`, `tests/crash`: zero matches). G01's behavioral evidence (`cdc_bridge_test.zig` T01/H1, ledger, anchors) exercises the **Zig-internal API** (`Database.enrollChangefeedCdc`), which shares the same core but not the C translation layer.
2. **Did the witness exercise a V5-opened database?** The native fixtures open through `Database.open` with retention options (equivalent to V5 semantics); file-backed, `.create = true`.
3. **Same initialization and retention contracts?** Yes — file-backed, durable, retention-enabled, matching D05's implemented preconditions.
4. **Same native feature flags?** Yes — the G01 qualification built the `managed-cdc` profile (that is the profile whose exports G01 qualified).
5. **Artifacts identical?** Same source revision and provenance pipeline; hosted G03 rebuilt artifacts from the same pin with per-run verification. The witness locally rebuilt from the same pin and reproduced both the success and the failure signatures.
6. **Did G01 demonstrate consumption after enrollment?** Yes — read/verify/audit/trim paths at the Zig API level (T01/H1 cases).
7. **Did any witness rely on internal Rust functionality?** N/A (Zig, not Rust). G01 relied on internal Zig functionality rather than the public C ABI — a stage-scope limitation.
8. **Skips/exclusions?** Hosted G01 legacy-test skip adjudication applied to the managed suites; the native CDC bridge tests themselves ran (17 deterministic + 14 gate controls at the aggregation layer). No CDC bridge test was skipped at the native level.
9. **Could qualification have passed without exercising the failure condition?** Yes — precisely. G01 never exercised the C ABI translation of enrollment, so the `InvalidArgument → PROTOCOL` folding and the in-memory refusal were never surfaced. That is a **qualification coverage gap** (stage-scope), not an invalidation of what G01 actually claimed.
10. **Does new evidence invalidate earlier claims?** No. S01/G01's claims (exports, capabilities, Zig-level behavioral correctness on durable fixtures) remain true. The gap is that "CDC enrollment works" was never demonstrated through the public C ABI, which is the only surface LatticeDBSharp consumes.

**Classification: legitimate stage-scope limitation + qualification coverage gap at the C ABI boundary. S01/G01 remains valid for what it tested; G03 inherited an untested surface.**

---

## D17 — Cross-platform execution matrix (Phase G)

Hosted F-01 reproduction (managed, all 3 platforms, runs 50640786753 → 50646629876): `cdc/enroll: Protocol` on linux-x64, win-x64, osx-arm64 — identical signature.

Witness confirmation campaign: workflow `cdc-investigation-witness.yml` on the investigation branch executes the C ABI witness and the managed differential witness on linux-x64, win-x64, and macos-arm64 against the pinned artifact. Results recorded in the run register addendum below upon completion.

---

## D18 — Hypothesis and experiment register

| # | Hypothesis | Experiment | Result |
|---|---|---|---|
| H1 | Native dependency defect (Category 5 prior guess) | Build artifact from pin; C ABI witness on file-backed DB | **Eliminated** — W1 enrolls successfully (rc=0) |
| H2 | Managed ABI/interop defect (P/Invoke, struct layout) | Layout audit vs header + abi.json; differential witness | **Eliminated** — layouts verified; M1 succeeds through the same boundary |
| H3 | Managed initialization sequence defect | Trace D08 vs D05; differential witness | **Eliminated** — M1 succeeds with the same sequence |
| H4 | Artifact/configuration divergence between hosted and witness | Same pin, same flags, provenance pipeline; hosted logs | **Eliminated** — identical behavior locally and hosted |
| H5 | In-memory databases are refused by design; refusal surfaces as PROTOCOL | W2/M2 differential: `:memory:` vs file, all else equal | **CONFIRMED** — exact -16 reproduction; file-backed succeeds |
| H6 | The 18 failures share one cause | Failure normalization (D03) | **Refined** — 17 enrollment (in-memory) + 1 open-not-found (missing Create) |

---

## D19 — Root-cause classification and causal evidence

**Established root cause (causal chain, each link source-derived or executable):**

1. The S03 managed CDC behavioral tests call `EnrollCdc` on **in-memory** databases (`LatticeDatabase.OpenMemory()`).
2. The native CDC bridge **by design** refuses enrollment for in-memory (non-durable) databases: `src/storage/database.zig:6186` — `if (self.vfs == .memory or self.wal == null or !self.page_manager.holds_lock) return DatabaseError.InvalidArgument;`. Rationale is sound: durable CDC identity/anchors require file-backed WAL storage and a held file lock. The native project's own fixtures enroll exclusively on file-backed paths with `create = true`.
3. The C translation layer does not map `DatabaseError.InvalidArgument`; `mapDatabaseErrorCdc`'s `else => .protocol` folds it into **`PROTOCOL (-16)`** ("unknown or impossible; fail closed"), masking the true precondition violation.
4. The managed tests interpret -16 as an opaque failure → 17 test failures on every platform, every configuration permutation.
5. Separately, `Cdc_survives_database_close_and_reopen` opens a fresh file path with `Create = false` → `err_not_found (-4)` at open (the 18th failure) — a plain test bug.

**Counterfactual:** M1 (and W1) flip exactly one variable — database placement — and enrollment succeeds end-to-end (including consumption: node create + commit + status with tracking/anchors/lastSeq). This is the controlled demonstration that the in-memory precondition, not any other component, causes F-01.

**Secondary findings:**
- **F-02 (minor, managed):** `LatticeDatabase.EnrollCdc` (and the other CDC operations via `NativeCdcErrorMap.ThrowIfFailed`) throw the **internal** `NativeCdcException` instead of the public `LatticeCdcException`; public callers cannot catch CDC failures by the documented public type (observed in M2/M3; internal type escaped to the witness's generic catch). `GetCdcAnchor` inconsistently throws the public type for NONE/GAP.
- **F-03 (minor, native):** the public header does not document the file-backed/WAL/lock preconditions for enrollment, and the C layer reports that violation as `PROTOCOL (-16)` rather than `ARGUMENT (-1)`. Non-blocking for G03 once tests use supported fixtures, but it materially obscured this investigation and will mislead future integrators.

**Disposition model application:** This is **C — configuration/contract inconsistency conclusively identified**. The failing component is the S03 managed *test configuration* (incompatible integration assumption: in-memory enrollment), resting on a documented-contract gap in the native dependency (undocumented precondition + fail-closed error mapping). The managed production code, the interop declarations, and the native implementation are each correct for the scenarios they were given.

Confidence: **high** — reproducible locally (two independent witnesses), consistent with all 15+ hosted runs, with a controlled one-variable counterfactual and complete source-level causal chain.

---

## D20 — Corrective action recommendation and impact assessment

**Recommended next commission:** `LATTICEDBSHARP-CDC-S03-G03-MANAGED-BOUNDARY-CORRECTIVE-REMEDIATION-01` (bounded):

1. Convert the 17 in-memory CDC behavioral tests to file-backed fixtures: fresh temp path per test, `Create = true`, `ChangefeedRetention = 1` (All), cleanup of `path`, `path-wal`, `path-journal`. (Matches the native fixtures' shape.)
2. Add `Create = true` to `Cdc_survives_database_close_and_reopen`.
3. Optionally (bounded, same commission): route CDC operation failures through the public `LatticeCdcException` (F-02) — one-line mapping in `NativeCdcErrorMap.ThrowIfFailed` call sites or a wrapper; strengthens the public API contract without changing behavior.
4. Re-run `cdc-qualification.yml`; expect the 4 platform cells to admit with all CDC behavioral tests passing.

**Upstream (separately authorized, non-blocking for G03):** `LATTICEDB-CDC-NATIVE-CONTRACT-RECONCILIATION-01` — document the enrollment preconditions in `include/lattice.h`, and map the precondition violation to `ARGUMENT (-1)` instead of folding into `PROTOCOL (-16)`. Assess a targeted C-ABI-level CDC witness for native CI so the public surface is covered (closes the D16 gap).

**Impact on baselines:** S01/G01 remains valid (its claims did not include C-ABI-level enrollment); S02/G02 unaffected. G03 qualification resumes only after the managed corrective campaign produces an admissible successor candidate.

---

## D21 — Independent reproducibility instructions

1. Clone `jenolaszlo-sketch/latticedb`; `git checkout 684fd053c11a349ed283dcec2f459540e1c9cfb7`.
2. Obtain Zig 0.16.0 (verify SHA-256 against `native/zig-toolchains.json` in `jenolaszlo-sketch/lattice-db-sharp`).
3. `zig build shared -Dtarget=<rid-triple> -Doptimize=ReleaseFast -Dmanaged-cdc=true -Dcdc-build-id=<64 hex> -j1`.
4. Compile `docs/evidence/LATTICEDBSHARP-CDC-S03-G03-NATIVE-BOUNDARY-ROOT-CAUSE-INVESTIGATION-01/witness/cdc_abi_witness.c` with `zig cc -target <rid-triple> -I native/include`; run against the built library. Expect exit 0 and the line `observed in-memory enrollment code: -16`.
5. In `jenolaszlo-sketch/lattice-db-sharp` (investigation branch): `dotnet build src/LatticeDbSharp -c Release`; set `LATTICEDBSHARP_NATIVE_LIBRARY` to the built artifact; `dotnet run --project docs/evidence/.../witness/managed-differential.csproj -c Release`. Expect exit 0.
6. Or trigger the `cdc-investigation-witness.yml` workflow on the investigation branch for the full hosted matrix.

---

## D22 — Terminal investigation report

**Overall disposition: C — Artifact, configuration or contract inconsistency conclusively identified.**

- F-01 independently reproduced (witness + hosted logs), localized to `src/storage/database.zig:6186` (in-memory/WAL/lock precondition) surfaced through `mapDatabaseErrorCdc`'s `else => .protocol`.
- Standalone public C ABI enrollment **succeeds** on file-backed databases (W1) and **fails with -16** on in-memory (W2) — matching managed behavior exactly (M1/M2).
- The managed/native differential witness reproduces the original failure with matched inputs and eliminates the managed boundary as the cause.
- S01/G01 and S02/G02 baselines remain valid; a C-ABI-level CDC coverage gap is recorded (D16).
- New findings: F-02 (managed, internal exception type leaks through public CDC API), F-03 (native, undocumented enrollment preconditions + PROTOCOL masking).
- Recommended: managed corrective remediation commission next; native contract reconciliation separately authorized.

---

## Run register addendum (Phase G execution)

**Hosted witness campaign — COMPLETED, all cells admitted:**

| Run | Head SHA | linux-x64 | win-x64 | macos-arm64 |
|---|---|---|---|---|
| `50695809755` | `a8852be` | infra failure (workflow env-expansion defect) | infra failure | infra failure |
| `50702737089` | `a912b6b` | C ABI witness PASS; managed step infra failure (csproj path) | C ABI witness PASS; managed step infra failure | C ABI witness PASS; managed step infra failure |
| **`50706661225`** | **`a69bf07`** | **C ABI witness PASS + managed differential PASS** | **C ABI witness PASS + managed differential PASS** | **C ABI witness PASS + managed differential PASS** |

Run `50706661225` (workflow `cdc-investigation-witness.yml`): all 3 jobs `success`.

Per-platform witness results (sealed logs in `hosted-logs/`):

| Platform | C ABI: file-backed enroll | C ABI: in-memory enroll (F-01 signature) | Managed: file-backed enroll | Managed: in-memory enroll | F-02 observed |
|---|---|---|---|---|---|
| linux-x64 | **rc=0 SUCCESS** | **rc=-16 reproduced** | SUCCESS | `cdc/enroll: Protocol` | yes |
| win-x64 | **rc=0 SUCCESS** | **rc=-16 reproduced** | SUCCESS | `cdc/enroll: Protocol` | yes |
| osx-arm64 | **rc=0 SUCCESS** | **rc=-16 reproduced** | SUCCESS | `cdc/enroll: Protocol` | yes |

Every mandatory Phase G cell executed against the pinned artifact `684fd053…` (provenance pipeline verified per job). Infrastructure failures in runs `50695809755`/`50702737089` are classified as investigation-workflow defects (env expansion, csproj path), corrected in-commit; they are distinguished from behavioral outcomes and do not affect the terminal disposition.

**D17 complete: the differential result is uniform across the registered platform matrix — native and managed behave identically; placement (in-memory vs file-backed) is the sole discriminator.**
