# FAIQ-D04 — Original MGT-2/G18 Obligation Recovery

## Qualification Obligation Matrix

| Obligation ID | Requirement | Candidate Scope | Platform Scope | Predecessor Evidence | Auth Status | Independent Execution Needed | Remaining Action | Final Disposition |
|---|---|---|---|---|---|---|---|---|
| MGT-2.1 | Exact native-managed pairing: Linux x64 | Native 461d4e5 + Managed bc60ea7 | Linux x64 | Predecessor hosted run 51017105375 (artifact-manifest.json) | Partially verified (artifact hash re-verified, runtime identity NOT verified locally) | Yes — runtime identity verification needed | Build/test native + managed on Linux x64; verify runtime artifact identity | PENDING (hosted evidence accepted, local verification blocked by RAM) |
| MGT-2.2 | Exact native-managed pairing: macOS arm64 | Native 461d4e5 + Managed bc60ea7 | macOS arm64 | Predecessor hosted run 51017105375 (artifact-manifest.json) | Partially verified (artifact hash re-verified, runtime identity NOT verified locally) | Yes — runtime identity verification needed | Build/test native + managed on macOS arm64; verify runtime artifact identity | PENDING (hosted evidence accepted, local verification blocked by RAM) |
| MGT-2.3 | Exact native-managed pairing: Windows x64 | Native 461d4e5 + Managed bc60ea7 | Windows x64 | Local build + test execution (test-results.json) | Fully verified | No — completed locally | None | PASS |
| G18.1 | Unchanged managed suite vs native candidate: Windows x64 | Managed 4a27c29 (unchanged) + Native 461d4e5 | Windows x64 | Native assurance: -2 observed on win-x64 for all 3 unsupported configs | Partially verified (native side executed, managed suite not run against native) | Yes — run managed suite against native on win-x64 | Execute unchanged managed suite against native 461d4e5 on win-x64 | PARTIAL (native side verified, managed suite execution needed) |
| G18.2 | Unchanged managed suite vs native candidate: Linux x64 | Managed 4a27c29 + Native 461d4e5 | Linux x64 | None | Unverified | Yes | Execute unchanged managed suite against native 461d4e5 on Linux x64 | PENDING |
| G18.3 | Unchanged managed suite vs native candidate: macOS arm64 | Managed 4a27c29 + Native 461d4e5 | macOS arm64 | None | Unverified | Yes | Execute unchanged managed suite against native 461d4e5 on macOS arm64 | PENDING |

## Original Acceptance Authority Recovery

### Original S03/G03 Acceptance Criteria (from predecessor evidence)

Per the predecessor commission's acceptance and documentation reconciliation (managed terminal revision `4a27c29`):

1. **Native CDC contract must be independently qualified** — Disposition A established by `LATTICEDB-CDC-NATIVE-CONTRACT-INDEPENDENT-ASSURANCE-01` (seal `99274d1`)
2. **Managed adaptation must be established** — MGT-1 satisfied by `LATTICEDBSHARP-CDC-NATIVE-CONTRACT-ADAPTATION-01` (commit `bc60ea7`, evidence seal `e69e5e7`)
3. **Exact native-managed pairing must be compatibility-qualified** — MGT-2 pending
4. **Production behavior boundary must be preserved** — MGT-3 verified (no production behavior changes)
5. **Cross-platform qualification** — win-x64 verified locally; linux-x64 and osx-arm64 from predecessor hosted evidence
6. **G18 experimental execution** — Deferred from native assurance commission

### Relationship Between MGT-1, MGT-2, MGT-3

- **MGT-1** (Managed adaptation): Establishes that the managed codebase correctly adapts to the corrected native contract. **ESTABLISHED** (Disposition A).
- **MGT-2** (Exact pairing qualification): Establishes that the specific native `461d4e5` + managed `bc60ea7` pairing works correctly across all mandatory platforms. **PENDING** — requires cross-platform execution.
- **MGT-3** (Production behavior boundary): Ensures the managed production behavior boundary is preserved (no unauthorized production changes). **VERIFIED**.

### Formal Acceptance Dependencies

Per the original commission charter, formal S03/G03 acceptance is **owner-reserved** — it is not automatically granted by technical qualification. The acceptance authority is:
- **Owner decision** — Formal S03/G03 acceptance remains an owner decision
- **Canonical integration** — Not authorized by this commission
- **Release readiness** — Not established by this commission

### G18 Original Definition

G18 — Unchanged-managed-suite experimental execution: Run the unchanged managed test suite against the isolated experimental native candidate to verify compatibility. Deferred by the native assurance commission due to:
1. Active parallel managed checkout usage
2. Cross-repository pairing requirements
3. Local resource admission constraints

## Discrepancy Reconciliation

The predecessor report states all phases 00–10 were complete with 133 tests passed, yet MGT-2/G18 remained pending. This is **not a contradiction**:

- The 133 tests (18 unit + 69 integration + 46 ABI) were executed against the **win-x64 platform only** with the locally built native artifact
- MGT-2/G18 requires **cross-platform** execution (Linux x64, macOS arm64) which was not performed locally
- G18 specifically requires the **unchanged managed suite** (4a27c29, before adaptation) executed against the **native candidate** (461d4e5), which is a different pairing than what was tested (adapted managed bc60ea7 against native 461d4e5)

The discrepancy is resolved by recognizing that:
1. Platform coverage was incomplete (only win-x64 locally)
2. The G18 pairing (unchanged managed 4a27c29 vs native 461d4e5) differs from the tested pairing (adapted managed bc60ea7 vs native 461d4e5)
3. Runtime artifact identity verification was not performed for linux-x64 and macOS-arm64
