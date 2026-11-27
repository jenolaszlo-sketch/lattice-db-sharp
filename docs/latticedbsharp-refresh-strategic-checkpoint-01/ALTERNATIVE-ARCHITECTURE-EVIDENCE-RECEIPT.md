# ALTERNATIVE-ARCHITECTURE-EVIDENCE-RECEIPT

**Package:** `latticedbsharp-refresh-recovery-alt-design-01` (the independent Astra alternative-architecture package)
**Date verified:** 27 November 2026
**Disposition of package:** Research evidence retained. Not adopted as production architecture.

## 1. Package identity

| Item | Value |
|---|---|
| Package | External Astra research package `latticedbsharp-refresh-recovery-alt-design-01` (not redistributed in this repository) |
| Archive | `latticedbsharp-refresh-recovery-alt-design-01.zip` |
| Archive size | 83,537 bytes |
| Expected SHA-256 | `71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1` |
| Actual SHA-256 | `71a7c152bc6ccb35e5a4670acfef7be40d0c2b16551b0f7f53bbf46fe5d15df1` |
| Result | **Exact match** |

Package verification with `python -B model/verify_package.py` exited 0:

```text
26 file hashes, 13 documents, 3726 observations, 69 historical mappings verified
```

The directory contains 27 files: 26 files covered by `SHA256SUMS` and the manifest itself. The verifier rejects missing, altered or extra files. The archive was also extracted to a temporary directory and compared file-by-file with the directory: 27/27 files identical by SHA-256.

## 2. Tested revisions

| Role | Commit |
|---|---|
| Published wrapper 0.3.0 | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` |
| Upstream LatticeDB v0.18.1 | `ce4d672ed3996931f2bd00c36238203502a7360c` |
| Published refresh assessment | `5747c8a7c858d0afbca3b5a0d3d022aeb00de3ce` |
| Experimental strict native candidate | `855de452310554ae451c2ce5302d84f17100f72c` |
| Candidate producer report and patch | `593d84c13c93038d1ca9be4ef991e6fb5a415be3` |
| Independent strict qualification | `d467bd604cf1ceb2e374b264f7d4b6405aa4d8a3` |
| Rejected dual-slot design | `42f3eb7da95b9b24d2a19ecdc86fc6f39e994fe7` |
| Independent design qualification | `40fc5b46e26ce040049d9b657607b9495f25a558` |

The strict candidate tree is `5c48018c72dd06d786dcdb8c2642e4aa3302b02f`. The candidate producer patch SHA-256 is `f8f213a202311667899021b47d65a34b1d239228f1f697ce0bbd6fcbf17a8714`. The published wrapper used patched upstream v0.15.0 based on `9800159e22e200f2b6888c7c6be1810adb695506`.

## 3. Count reconciliation

### 3.1 Supported model observations

The external Astra package's `evidence/model-results.json` reports 3,726 cases. The declared supported bound is 3,721; five unsupported scenarios are excluded from pass totals.

| Classification | Count | Reconciliation |
|---|---:|---|
| Complete successful recovery | 3,410 | Sum of all `complete successful recovery` groups in `model-results.json`. |
| Correct corruption refusal | 311 | Sum of all `correct corruption refusal` groups. |
| Unnecessary availability failure | 0 | No supported case classified this way. |
| Silent acknowledged-data loss | 0 | No supported case classified this way. |
| Partial transaction visibility | 0 | No supported case classified this way. |
| Unsupported failure scenario | 5 | Three two-domain ancestry gaps refused; two coherent/observationally equivalent two-domain rollbacks exposed an older state. All five excluded from supported results. |
| **Within declared bound** | **3,721** | 3,410 + 311 = 3,721. |

The counts describe enumerated traces, not probabilities or unique disk states. In the supported model: **zero silent acknowledged losses, zero partial transaction visibility and zero unnecessary refusals**.

### 3.2 Ordinary interruption cases

| Group | Count |
|---|---:|
| Commit interruption | 228 |
| Checkpoint interruption | 228 |
| **Total ordinary interruption cases** | **456** |

All 456 recovered successfully. The larger 912-case "interruption + one stale domain" and 1,552-case repair-restart groups are additional compound/recovery-interruption coverage, not part of the 456 ordinary count.

### 3.3 Historical reconciliation

| Family | Count | Projection |
|---|---:|---|
| Strict candidate native failures | 48 | 24 Windows x64 + 24 Linux x64. Every row joined to its platform campaign and acknowledged fixture. |
| Design counterexamples | 21 | Seven metadata modes x three data faults from the 59-case design model. |
| **Unique historical IDs** | **69** | Each occurs once in the normalized historical index. |
| Historical artifact checksums | 55 | 18 entry + 15 strict producer + 13 strict qualification + five design producer + four design qualification. **55/55 matched committed Git bytes.** |

Strict projections on scratch WAL: 48 complete recoveries. Strict projections on the authoritative image/metadata analogue: 36 damaged/missing images refused; 12 checksum-valid undercounts recovered all transactions with a stale receipt lane plus an intact image. Design projections: 15 complete, six explicit receipt conflicts refused on scratch; all 21 refused on the image analogue.

The four strict case labels per platform include valid undercount and two boundary/removal forms; they are not 48 independent byte-level mechanisms. The "wrong epoch" and "parity" design projections use a correctly sealed conflicting successor, so those six direct cases refuse even with sound payload.

## 4. Native smoke

The package reports one healthy native Windows x64 smoke using the frozen official v0.18.1 DLL. It created two nodes and an edge, changed an indexed property and term, set a vector, serialized/deserialized, and verified four lookups and the earlier image. The result is a feasibility smoke, not native recovery qualification.

The smoke receipt is the external Astra package's `evidence/native-snapshot.json`. It records the DLL hash, image sizes and actual read results.

## 5. Classification boundary

**These results are protocol-model results.** They are not native engine qualification. The model:

- enumerates phase cuts and representative write shapes for a serial publisher;
- uses an external acknowledged-transaction oracle;
- does not enumerate every bit pattern;
- does not implement disk allocation, a lock manager or a quorum service;
- does not prove serializer correctness for all mutations;
- does not measure device barriers or native crash latency;
- does not qualify a production publisher, real device barriers, platform bootstrap/locking, an old engine against an actual container, or all native index mutations.

The reported zeroes apply to this model and fault envelope. They must not be transferred to the native engine or to a consumer deployment.

## 6. What the package supports

- **ALT-01:** a valid surviving WAL prefix does not prove it contains the newest acknowledged transaction.
- **ALT-02:** alternating generations can leave one authoritative copy; 21 compound cases lost it.
- **ALT-03:** quiescent serialization produced separable images preserving graph, property, full-text and vector observables in the smoke.
- **ALT-04:** dual independent receipt histories after the image barrier eliminated silent acknowledged loss in the supported enumeration; it is a reference architecture, not a qualified deployment.
- **ALT-05:** joint rollback of both histories can present a legitimate earlier state; detecting this needs a separately trusted high-water mark.
- **ALT-06:** generic native errors cannot establish rollback after a possible commit.
- **ALT-07:** a legacy migration or retained baseline can contain fewer than previously acknowledged rows.
- **ALT-08:** full-image publication shifts a storage service into the wrapper; cost is disproportionate as a default.
- **ALT-09/ALT-10:** platform, device, physical-independence and broad semantic qualification remain open.

## 7. Reproduction

From the package root:

```text
python -B model/run_model.py
python -B model/verify_package.py
```

Optional source re-verification requires the wrapper and upstream repositories:

```text
python -B model/collect_inputs.py <wrapper-repo> <upstream-repo>
```

Optional native probe requires the pinned v0.18.1 checkout and official Windows x64 DLL:

```text
python -B model/snapshot_probe.py <upstream-v0.18.1-checkout> <official-win-x64-lattice.dll> <external-package>/evidence/native-snapshot.json
```

The verifier output for this receipt is stored at `evidence/alt-package-verify.txt`.

## 8. Custody

The external Astra package is not redistributed in this repository. Its archive hash, verifier output, revision table and reconciliation counts are recorded here so the public documentation can reference the verified result without publishing the raw research workspace. No Git commit, push, release artifact replacement, consumer migration or upstream submission was performed. Historical sources were read by immutable revision. The package checksum manifest covers every delivered file except itself; the enclosing archive hash is recorded above.

## 9. Receipt conclusion

The archive and directory verify exactly. The stated counts reconcile to the machine-readable results. The package is accepted as **research evidence for architectural comparison**, not as a production design, native qualification or replacement recommendation.
