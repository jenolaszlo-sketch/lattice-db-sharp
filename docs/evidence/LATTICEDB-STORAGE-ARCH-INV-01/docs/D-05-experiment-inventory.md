# D-05 â€” Experiment inventory

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-05
**Rule:** every experiment must be disposable, sequential, bounded and reproducible
from the bytes in this directory. No protected original is ever opened for recovery.

## 1. Budget regime (declared before execution, applied to every experiment)

| Bound | Value | Enforcement |
|---|---|---|
| Wall clock, whole commission | 600 s per experiment | `experiments/confirm-decisive-matrix.py` stops the run when the deadline passes and records `stopped` |
| Wall clock, one trial | 60 s | `subprocess.communicate(timeout=60)`; on expiry the **process tree** is killed with `taskkill /PID /T /F` and the trial is recorded as `timeout` |
| Memory | no allocation above the fixture size; each family â‰¤ 1 MiB | fixtures are built from three acknowledged transactions with a 12 KB value |
| Output | bounded: one JSON receipt file and one text transcript per experiment | `experiments/e-new-a-results.json`, `experiments/e-new-a-results.txt` |
| Concurrency | strictly sequential; one trial at a time | the runner loops shapes â†’ cases â†’ modes without threads |
| Fixtures | disposable copies under a scratch root, deleted at the end | `C:\Windows\Temp\opencode\storage-arch-01\e-new-a-<epoch>`, removed unless `--keep` |
| Protected inputs | the published DLLs are opened read-only; no fixture path ever points into a repository or a user store | the runner resolves the DLL and creates every fixture below the scratch root |

## 2. Recovered prior evidence (inventory, not re-executed)

| Artefact | Content | Identity | Used for |
|---|---|---|---|
| `harness/campaign.py` | campaign driver, worker protocol, damage semantics, family hashing | this directory, commit `da0657d` | E-NEW-A reuses it unchanged; D-04 damage semantics |
| `harness/abi.py` | C ABI declarations and graph helpers | same | E-NEW-A |
| `harness/reconcile.py` | result reconciliation | same | evidence recovery |
| `fixtures/oracle.json` | independent ledger of acknowledged values per shape | same | the oracle of every comparison |
| `fixtures/windows-020|030|0181|strict|graph/results.json` + `inputs.zip` | per-trial receipts and the exact damaged families opened | same | D-04 inheritance, SC-001â€¦SC-012 cross-checks |
| `fixtures/linux-020|030|graph/results.json` | the same campaign on Linux | same | platform spread |
| `logs/*.txt` | per-trial transcripts | same | D-04 inheritance |
| `machine-readable/baseline.json` | baseline facts | same | D-02 |
| `LatticeDBSharp/docs/latticedbsharp-refresh-strategic-checkpoint-01/evidence/*` | sealed checkpoint evidence (SC-001â€¦SC-026) | canonical repo `main` @ `7b90961` | cross-reference; not re-derived |

Prior campaigns covered 5 shapes Ã— 6 cases Ã— 3 modes plus a writer-active
concurrency probe, on Windows and Linux, for the 0.2.0, 0.3.0, v0.18.1 and strict
candidate artifacts.

## 3. E-NEW-A â€” bounded confirmation of the decisive matrix

**Why it was needed.** The inherited receipts predate this commission and were
produced by a harness this commission did not write. The architectural conclusion
rests on a small number of decisive rows; those rows are re-produced here on the
exact published artifacts, with the same oracle and the same damage semantics, so
that the terminal disposition rests on receipts of this commission.

**Declared scope.** Shapes `single`, `multi`; cases `intact`, `half`, `frame`,
`count`, `absent`, `checksum`; modes `ro`, `rw`. `ro-off` and the graph shapes are
excluded as non-decisive.

**Artifacts.**

| Label | File | sha256 | Bytes |
|---|---|---|---|
| `baseline-030` | `<temp>\latticedbsharp-recovery-01\baseline\package\runtimes\win-x64\native\lattice.dll` | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` | 2,580,992 |
| `upstream-0181` | `<temp>\latticedbsharp-recovery-01\release\win\latticedb-0.18.1\lib\lattice.dll` | `6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0` | 3,546,624 |

**Result.** 48 trials, 9.0 s wall clock, no timeouts, no stop conditions hit.
Full transcript: `experiments/e-new-a-results.txt`; machine-readable:
`experiments/e-new-a-results.json`.

Baseline 0.3.0 (`baseline-030`), acknowledged `[10,21]` / `[10,21,32]`:

| Case | ro | rw | family unchanged (ro / rw) |
|---|---|---|---|
| intact | `[10]` | `[10,21]` | True / False |
| half | `[10]` | `[10]` | True / False |
| frame | `[10]` | `[10]` | True / False |
| count | `[10]` | `[10]` | True / False |
| absent | `[10]` | `[10]` | True / False |
| checksum | `[10]` | **open `-3`** | True / True |

Upstream v0.18.1 (`upstream-0181`):

| Case | ro (single / multi) | rw (single / multi) | unchanged (ro / rw) |
|---|---|---|---|
| intact | `[10,21]` / `[10,21,32]` | `[10,21]` / `[10,21,32]` | True / False |
| half | `[10]` / `[10,21]` | `[10]` / `[10,21]` | True / False |
| frame | `[10]` / `[10,21]` | `[10]` / `[10,21]` | True / False |
| count | `[10]` / `[10,21]` | `[10]` / `[10,21]` | True / False |
| absent | `[10]` / `[10]` | `[10]` / `[10]` | True / False |
| checksum | `[10]` / **open `-3`** | `[10]` / **open `-3`** | True / True / True / False |

**Agreement with the inherited receipts.** Every row agrees with
`logs/windows-030.txt` and `logs/windows-0181.txt`, including the two
non-obvious ones: the one-frame checksum damage is silent on v0.18.1 and refused
on 0.3.0, and the multi-frame checksum damage is refused on v0.18.1.

**One new observation.** On v0.18.1, the *refused* multi-frame checksum trial
still changed the family: the `-journal` member's modification time advanced by
6.458 s while its content and length stayed at zero bytes, and the other two
members were bit-identical. The prior receipt carried the same effect
(`fixtures/windows-0181/results.json`, `store-journal` mtime +6.458 s) but it was
never isolated. The mechanism is in the source: the journal is recovered before the
WAL is opened (`page_manager.zig:164-177` runs before `database.zig:1571`), and
recovering a complete journal truncates and syncs it (`journal.zig:202-203`).
**A refusal on the v0.18.1 writable path is therefore not side-effect free.**
The baseline has no journal, and its refusal leaves the family unchanged.

## 4. Experiments deliberately not run, and why

| Candidate experiment | Reason not run | Consequence for the conclusion |
|---|---|---|
| Device-level power cut | no controlled facility; inherited evidence is process-level only (SC-014) | F-B/F-C rest on the source ordering of the barriers plus the inherited crash tests |
| Bare-metal Linux re-run | the inherited Linux receipts already exist; this commission adds no new Linux-specific claim | none |
| Large-record (`large_fragment`) damage | the fragment path is read, not exercised; the 12 KB fixture value does cross a frame boundary but no fragment-level damage was applied | the fragment reassembly validator (`wal.zig:826-875`) is unexercised |
| Multi-process writer contention beyond the lock probe | the lock excludes it by design; the probe already returns `-16` | F-F settled |
| Native modification in an isolated research copy | the commission is investigation-only: no native source change was made, so there is nothing to test | the recommended direction in D-09 is a design, not a prototype; no performance or correctness claim is made for it |
| Any wrapper-side WAL parsing or repair | expressly out of scope | the recommendation keeps all format knowledge in the native engine |
| Coordinated rollback (F-E) | needs an external trusted high-water mark that does not exist in the estate | recorded as a residual limit (SC-017) |
| Re-running the graph shapes | non-decisive for storage | none |

## 5. Reproducibility

```
cd <solo>\LATTICEDB-STORAGE-ARCH-INV-01
python -B experiments\confirm-decisive-matrix.py `
  --artifact "baseline-030=<temp>\latticedbsharp-recovery-01\baseline\package\runtimes\win-x64\native\lattice.dll" `
  --artifact "upstream-0181=<temp>\latticedbsharp-recovery-01\release\win\latticedb-0.18.1\lib\lattice.dll" `
  --output experiments\e-new-a-results.json
```

The runner imports `harness/campaign.py` for the worker protocol and the damage
semantics; it re-implements only the trial supervision (timeout, process-tree kill,
budget deadline) and the receipt writing. Fixtures are disposable copies; the
scratch tree is deleted at the end.
