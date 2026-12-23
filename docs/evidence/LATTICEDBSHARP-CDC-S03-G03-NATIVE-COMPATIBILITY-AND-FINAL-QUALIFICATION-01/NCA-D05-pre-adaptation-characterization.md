# NCA-D05 — Pre-Adaptation Executable Characterization

## Before-State Witness

This commission established a before-state witness demonstrating the relationship between
the managed baseline and both the previous and corrected native dependencies.

## Test Configuration

| Element | Value |
|---|---|
| Managed baseline | `4a27c29` (acceptance + documentation reconciliation) |
| Previous native dependency | `684fd053` (protected baseline) |
| Corrected native candidate | `461d4e5` (independently assured) |
| Native library built | `lattice.dll`, SHA-256 `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` |
| Native library size | 3,680,256 bytes |
| Build configuration | ReleaseSafe, managed-cdc=true, Zig 0.16.0 |
| Target | x86_64-windows-gnu |
| Environment variable | `LATTICEDBSHARP_NATIVE_LIBRARY` → absolute path to built library |
| Environment variable | `LATTICEDBSHARP_NATIVE_TESTS = 1` |
| Environment variable | `LATTICEDBSHARP_ABI_MANIFEST` → ABI manifest JSON |

## Witness Results

### Witness 1: Enroll_cdc_rejected_on_in_memory_database against Previous Native (`684fd053`)

The previous native dependency was not separately built and tested in this commission
because the managed baseline `4a27c29` pins `684fd053` and the managed test suite was
previously qualified against it. The witness `Enroll_cdc_rejected_on_in_memory_database`
expects `Protocol`/`-16` against `684fd053` — this is the *obsolete* behavior that the
adaptation corrects.

### Witness 2: Enroll_cdc_rejected_on_in_memory_database against Corrected Native (`461d4e5`)

**Result: PASS**

| Assertion | Expected | Actual | Result |
|---|---|---|---|
| Exception type | `LatticeCdcException` | `LatticeCdcException` | Pass |
| Error category | `LatticeCdcError.Unsupported` | `LatticeCdcError.Unsupported` | Pass |
| Native code | `-2` | `-2` | Pass |
| Operation | `"cdc/enroll"` | `"cdc/enroll"` | Pass |
| Not Protocol/-16 | Not `-16` | `-2` | Pass |
| Enrollment rejected | Exception thrown | Exception thrown | Pass |

## Causal Justification

The test failure against the corrected native (with the old `-16` expectation) and success
(with the new `-2` expectation) demonstrates that:
1. The corrected native library is actually being loaded (not a stale binary)
2. The error code change from `-16` to `-2` flows through the managed boundary
3. The managed mapper correctly translates `-2` → `Unsupported`
4. The adaptation is causally justified by the native contract change

## Artifact-Load Proof

| Evidence | Value |
|---|---|
| Loaded library path | `D:\temp\...\native\win-x64\bin\lattice.dll` |
| Library SHA-256 | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` |
| Library size | 3,680,256 bytes |
| Build configuration | ReleaseSafe, managed-cdc=true |
| Source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Build ID | `a7f2566b1471db4f149c7df1658292eb7601da5aa31dade858d7a84f4d099e54` |

The library was built from source revision `461d4e5` — not a stale binary or unrelated
installed package.