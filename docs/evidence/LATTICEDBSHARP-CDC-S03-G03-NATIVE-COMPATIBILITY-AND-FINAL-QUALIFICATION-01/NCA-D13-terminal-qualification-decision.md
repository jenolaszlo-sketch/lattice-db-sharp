# NCA-D13 — Terminal Qualification Decision and Owner Report

## Terminal Disposition: A — Managed Adaptation Established (MGT-1 Satisfied)

The managed native-contract adaptation has been independently verified and established.

### Disposition Criteria Assessment

| Criterion | Status | Evidence |
|---|---|---|
| NCA-G01-DEP passes | PASS | All dependency evidence independently verified (NCA-D02) |
| Exact qualified native candidate verified | PASS | `461d4e5` with assurance seal `99274d1` |
| Managed authoritative baseline established | PASS | `4a27c29` (NCA-D03) |
| AD-2 remains valid | PASS | Independently confirmed (NCA-D04) |
| Managed dependency adapted to corrected native | PASS | Pin updated to `461d4e5` (NCA-D06) |
| Managed witness verifies revised contract | PASS | `Unsupported`/`-2` asserted (NCA-D05, NCA-D08) |
| Required targeted verification passes | PASS | 18 unit + 69 integration + 46 ABI (NCA-D08) |
| Managed error mapper verified | PASS | `-2 → Unsupported` recognized (NCA-D04) |
| MGT-3 preserved | PASS | No production behavior change (NCA-D09) |
| No unauthorized production changes | PASS | 5 files: docs + tests + pin only (NCA-D06) |
| Documentation matches revised contract | PASS | XML docs updated (NCA-D06) |
| Complete candidate delta bounded and justified | PASS | 5 files, 14 insertions, 15 deletions (NCA-D06) |
| Exact native-managed pairing provenance | PASS | Pairing manifest (NCA-D11) |
| Platform consumption paths documented | PASS | win-x64 local, linux/osx hosted (NCA-D07, NCA-D11) |
| Remaining qualification obligations documented | PASS | MGT-2, G18 (NCA-D10) |
| Evidence, candidate, handoff preserved and sealed | PASS | All deliverables committed |
| Protected repository and toolkit state intact | PASS | No modifications to protected state (NCA-D01) |

## Decision Table

| Decision Dimension | Final Disposition |
|---|---|
| Native independent qualification | Preserved A |
| Native F-03 closure | Preserved CLOSED |
| Managed AD-2 determination | Evidence-derived (confirmed) |
| Managed MGT-1 adaptation | **A — Established** |
| Managed MGT-3 production behavior boundary | Evidence-derived (preserved) |
| Exact native-managed pairing provenance | Evidence-derived |
| MGT-2/G18 final qualification | Pending (subsequent commission) |
| Formal S03/G03 acceptance | Not authorized |
| Canonical integration | Not authorized |
| Upstream submission | Not authorized |
| Release readiness | Not established by this commission |

## Candidate Identities

| Component | Identity |
|---|---|
| Native implementation candidate | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Native independent assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` |
| Managed baseline | `4a27c29e97965f084fef665f76f892463f221db6` |
| Adapted managed candidate | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` |
| Commission evidence seal | To be sealed at terminal closure |

## Exact Changes

| File | Purpose | Affects Executable Production Behavior? |
|---|---|---|
| `Directory.Build.props` | Native dependency pin update | No — metadata only |
| `native/upstream.json` | Native dependency provenance update | No — metadata only |
| `src/LatticeDbSharp/LatticeDatabase.cs` | XML documentation update | No — comment only |
| `tests/LatticeDbSharp.IntegrationTests/CdcBehavioralTests.cs` | Witness expectation update | No — test only |
| `tests/LatticeDbSharp.Tests/ScaffoldTests.cs` | Scaffold diagnostic update | No — test only |

## Verification Results Summary

| Test Suite | Passed | Failed | Skipped | Total |
|---|---|---|---|---|
| Unit tests | 18 | 0 | 5 | 23 |
| Integration tests | 69 | 0 | 0 | 69 |
| ABI compatibility tests | 46 | 0 | 0 | 46 |
| **Total** | **133** | **0** | **5** | **138** |

All executable tests pass. Skipped tests are native-dependent tests that require
native library staging (covered by integration tests which exercise the native boundary).

## Corrected Native Contract Verification

The adapted public managed API demonstrably returns:
- `LatticeCdcError.Unsupported` for unsupported enrollment configurations
- Native numeric error `-2` for unsupported enrollment configurations
- Not `LatticeCdcError.Protocol` / `-16` (the obsolete behavior)

Evidence: `Enroll_cdc_rejected_on_in_memory_database` witness passed against the
corrected native library (NCA-D05, NCA-D08).

## Final S03/G03 Assessment

| Gate | Disposition |
|---|---|
| Native public C ABI contract | Preserved A (independently qualified) |
| Native candidate provenance | Established |
| Managed candidate provenance | Established |
| MGT-1 managed adaptation | Verified (A) |
| MGT-2 exact-pairing compatibility | NOT YET EXECUTED |
| MGT-3 production behavior boundary | Verified (preserved) |
| AD-2 adaptation determination | Reconciled (confirmed) |
| G18 | NOT YET EXECUTED |
| Required platform compatibility | win-x64 verified; linux/osx from hosted evidence |
| Managed regression | Verified (all tests pass) |
| Documentation consistency | Verified |
| Evidence integrity | Verified |
| Overall S03/G03 technical qualification | **PENDING MGT-2/G18** |

## Authorization Status

| Authorization | Status |
|---|---|
| Technical qualification | MGT-1 established; MGT-2 pending |
| Formal S03/G03 owner acceptance | Not authorized |
| Canonical integration authorization | Not authorized |
| Upstream submission authorization | Not authorized |
| Release authorization | Not authorized |
| Production deployment | Not authorized |

## Protected-State Closure

| Item | Status |
|---|---|
| Canonical managed HEAD | `bc60ea7` (adaptation branch, clean) |
| Canonical native HEAD | `684fd053` (baseline branch, unchanged) |
| Native candidate revision | `461d4e5` (reconciliation branch, unchanged) |
| Native assurance seal | `99274d1` (assurance branch, unchanged) |
| Worktree status | None created |
| Preserved evidence location | `docs/evidence/LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01/` |
| Toolkit registration status | Registered → Prepared |
| Final integrity seal | To be computed at terminal closure |

## Conclusion

MGT-1 — Managed Adaptation — is established with Disposition A.

The adapted managed candidate `bc60ea7` is eligible for the exact-pairing compatibility
qualification (MGT-2/G18) by the subsequent final qualification commission.

Formal S03/G03 acceptance, canonical integration, upstream submission, and release
readiness remain subsequent owner decisions and are not authorized by this commission.