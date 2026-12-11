# Remote recovery â€” canonical record

**Commissions:** LATTICEDB-STORAGE-ARCH-INV-01 (prepared) Â·
LATTICEDB-STORAGE-ARCH-PRESERVE-01 (published and verified)
**Purpose:** make the sealed investigation recoverable **off this machine** from the
canonical private GitHub repository, without touching any source repository.

## 1. Canonical state (after PRESERVE-01)

| Property | Value |
|---|---|
| Canonical remote | `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git` â€” **private** (API-verified) |
| Canonical branch | `main` â€” the **sole** local and remote branch; remote default branch |
| Canonical local working copy | `<solo>\LATTICEDB-STORAGE-ARCH-INV-01` (branch `main`, tracking `origin/main`, clean) â€” the only local clone |
| Clone-verified remote commit | `f7e53c8373d316521097eb756e539eb3f82fa9ae`, tree `7007ea6cf65907af20344ad4e7cfa47f9c97479c` |
| Sealed evidence commit | `f589990003488a8c98962e1d362c67f994245291` ("Close LATTICEDB-STORAGE-ARCH-INV-01: â€¦") |
| Sealed evidence tree | `d0e8733a479c184f236700f86f5ec91371f96711` |
| Baseline commit (inherited harness, fixtures, logs) | `da0657d35e6fa92e5b2c6aa8dfedfda42ea129ec` |
| Live HEAD | identify with `git ls-remote https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git refs/heads/main` (a commit cannot contain its own hash; the clone-verified commit above is recorded in `machine-readable/RECOVERY-POINT.json`) |

The repository is self-contained: the harness, the fixtures, the damaged families
that were actually opened (`inputs.zip`), the per-trial logs, the oracle, the
experiment code, the receipts of E-NEW-A, the sealed deliverables D-01â€¦D-15, the
owner decision record, the ledger, the evidence manifests, the verification
tooling and the PRESERVE-01 terminal report.

## 2. History of the remote publication

* INV-01 prepared recovery **without** publishing: no remote was configured, so a
  verified `git bundle` transfer artefact was produced instead (Â§3 of the previous
  revision of this file; receipt in `machine-readable/bundle-receipt.json`).
* PRESERVE-01 (owner-authorized) created the private repository, renamed the local
  branch `evidence` â†’ `main` (**ref move only** â€” `evidence` @ `6444b11` became
  `main` @ the same `6444b11`; no commit was rewritten), and pushed `main` as the
  sole branch.
* A fresh clone from GitHub was then verified (Â§4) and, only after that, the local
  bundle and the temporary clones were removed (Â§5).

## 3. The earlier transfer bundle (superseded, removed)

| Item | Value |
|---|---|
| Artefact | `git bundle â€¦ --all`, 226,710 bytes, sha256 `a4028ff218eae43d407d5451ff25067f6819363631c11b20fc356162d27d7a7f`, tip `6c148e7` |
| Verification when produced | `git bundle verify` okay (complete history); clone test passed; `git fsck --full` clean; both verifiers PASS in the clone |
| Removal | removed from the scratch area **after** the GitHub clone at `f7e53c8` demonstrated remote recoverability and `6c148e7` was confirmed an ancestor of `origin/main` (local and remote commit counts identical, 11 = 11) |
| Record | `machine-readable/bundle-receipt.json` (retained; carries the removal status) |

The bundle is produced **after** the decision transition is committed, so it
carries the sealed evidence, the owner decision record and the ledger entries.
It is written outside the working tree (approved scratch area) so that it does not
become part of the history it carries; the command and the hash make it
reproducible from the commit alone.

## 4. Recovery procedure

### 4.1 Recover from the bundle (no network, no remote)

```
git clone <path>\latticedb-storage-arch-inv-01.bundle recovered-investigation
cd recovered-investigation
git log --oneline
git fsck --full
```

Expected: the branch `evidence` with the sealed commit, the baseline commit and the
decision-transition commits; `git fsck` reports no errors.

### 4.2 Verify the recovered copy against the sealed manifest

Run the integrity tool. It is the authoritative check and needs no arguments:

```
python tools\verify-sealed-integrity.py
```

Expected: `RESULT: PASS - sealed evidence intact; only insertions in the live
ledgers.` and exit code 0.

**Do not use a naive "hash every file against the manifest" loop.** The sealed
manifest was taken over the *canonical* (LF) form of the files, and the two
execution ledgers are **append-only by design**: the owner-decision transition
added entries to `LEDGER.md` and `machine-readable/ledger.jsonl` after sealing.
A naive loop therefore reports those two files as modified even when the evidence
is perfectly intact. The tool checks the property that actually matters:

| Class | Check | Expected |
|---|---|---|
| 49 immutable sealed files | exact digest match | all match |
| `LEDGER.md`, `machine-readable/ledger.jsonl` | **insertion-only**: every sealed line must survive unmodified and in order; only additions are permitted | 0 removed/modified |
| ledger sequence | sealed entries present and in order; post-seal entries contiguous | `L-001..L-016` |
| ledger twins | the `LEDGER.md` index and the JSONL twin must agree | consistent |
| post-decision manifest | digests match, excluding the two live ledgers | 0 mismatches |

**Line endings.** Git's `core.autocrlf=true` (the default on this host) rewrites
LF to CRLF in a fresh checkout, so the recovered working tree will differ
byte-wise from the sealed blobs for every text file while being
content-identical. The tool compares on the canonical form and reports such
files as "line-ending-equivalent" rather than as modifications. A recovering
party who needs byte-identical files should check out with
`git -c core.autocrlf=false checkout -- .` or verify with
`git cat-file blob <rev>:<path>`.

The tool has been exercised against deliberate tampering: an altered sealed
deliverable, a rewritten sealed ledger line, a deleted sealed ledger entry and a
forged index row are each detected and produce exit code 1.

### 4.3 Recover from the canonical remote (primary procedure)

```
git clone https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git recovered-investigation
cd recovered-investigation
git checkout main
git fsck --full
python tools\verify-sealed-integrity.py   # working-tree, line-ending aware
python tools\verify-sealed-blobs.py       # canonical Git blob level
```

Expected: fsck reports no errors; both verifiers print `RESULT: PASS` and exit 0.
This is the procedure that was executed and verified by PRESERVE-01 (clone at
`f7e53c8`, plus five negative tamper tests, all detected).

### 4.4 The former bundle path (superseded)

The local `git bundle` transfer artefact was the recovery point **before** the
remote existed. It was removed after the GitHub clone demonstrated recoverability
and its tip (`6c148e7`) was confirmed an ancestor of `origin/main`. To rebuild a
bundle from the canonical remote instead:

```
git bundle create <path>\latticedb-storage-arch-inv-01.bundle --all
git bundle verify <path>\latticedb-storage-arch-inv-01.bundle
```

### 4.5 The earlier "attach and push" step â€” performed under PRESERVE-01

INV-01 did not attach a remote (publication was not then authorised). PRESERVE-01,
explicitly authorized, performed exactly this step once:

```
git remote add origin https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git
git branch -m evidence main        # ref move only; same commit 6444b11; no history rewritten
git push -u origin main            # sole branch on the remote; default branch main; private
```

Result: `git ls-remote` shows only `refs/heads/main`; the GitHub API reports
`private: true`, `default_branch: "main"`.

## 5. What is preserved by the canonical remote

| Layer | Preserved |
|---|---|
| Sealed evidence | D-01â€¦D-14, the sealed `machine-readable/evidence-manifest.json`, `LEDGER.md` entries L-001â€¦L-011, the inherited harness, fixtures and logs â€” **unmodified** (sealed commit `f589990` is an ancestor of `main`) |
| Decision transition | `docs/D-15-owner-decision-record.md`, ledger entries L-012â€¦L-017 |
| Preservation record | `docs/PRESERVE-01-terminal-report.md`, ledger entries L-018â€¦L-022, this file, `machine-readable/RECOVERY-POINT.json` |
| Receipts | `experiments/e-new-a-results.json`, `experiments/e-new-a-results.txt`, `experiments/confirm-decisive-matrix.py` |
| Verification tooling | `tools/verify-sealed-integrity.py`, `tools/verify-sealed-blobs.py` |
| Post-decision manifest | `machine-readable/evidence-manifest-2.json` (additive; the sealed manifest is never rewritten) |

## 6. Verification checklist for a recovering party

| # | Check | Expected |
|---|---|---|
| 1 | `git ls-remote <canonical-url>` | exactly one branch: `refs/heads/main` |
| 2 | `git fsck --full` | no errors |
| 3 | `python tools\verify-sealed-integrity.py` | `RESULT: PASS`, exit 0 â€” 49 immutable files match their sealed digest (line-ending aware); the two live ledgers show insertions only, 0 removed/modified |
| 4 | `python tools\verify-sealed-blobs.py` | `RESULT: PASS`, exit 0 â€” canonical-blob check: every sealed-manifest digest explained by the `f589990` blob (raw, or its CRLF form for inherited Windows text files); all 49 immutable blobs byte-identical `f589990`â†’HEAD |
| 5 | ledger twins | `LEDGER.md` index and `machine-readable/ledger.jsonl` agree; each JSONL line valid JSON; entries in order from L-001 |
| 6 | sealed commit present | `git rev-parse f589990^{tree}` = `d0e8733a479c184f236700f86f5ec91371f96711` |
| 7 | the three source repositories | untouched: `LatticeDBSharp` @ `7b90961`, recovery worktree @ `40fc5b4`, upstream @ `ce4d672`, each with a clean working tree |

Note on items 3â€“5: a naive per-file hash loop against the sealed manifest is **not**
the right check, because the two execution ledgers are append-only by design and
will not match their sealed digests after the owner-decision transition. Use the
verifiers, which distinguish "append-only extension" from "modification" and are
line-ending aware.
