# PRESERVE-01 â€” Terminal report: evidence preservation and repository consolidation

**Commission:** LATTICEDB-STORAGE-ARCH-PRESERVE-01
**Authorized:** 2026-12-02, by the owner, as a bounded evidence-preservation and
repository-consolidation commission over the closed LATTICEDB-STORAGE-ARCH-INV-01.
**Terminal disposition:** **A â€” EVIDENCE PRESERVED; REMOTE RECOVERABILITY VERIFIED.**
**Status:** closed. Nothing further is implemented, submitted or published by this
commission.

This commission changed **no finding, no obligation and no open identifier** of
INV-01. Consolidation is a preservation act, not a remediation: every result of
INV-01 remains exactly as sealed, and no finding is closed by having been copied.

## 1. Objectives and results

| # | Objective | Result |
|---|---|---|
| 1 | Dedicated private GitHub repository under `<owner-handle>-sketch` | **Done.** `<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence`, `private: true` (verified via the GitHub API). |
| 2 | Preserve complete history, sealed evidence, append-only ledgers, owner decision, recovery docs, verification tooling | **Done.** All 11 commits pushed; sealed manifest, both ledgers (L-001â€¦L-017), D-01â€¦D-15, `RECOVERY.md`, `RECOVERY-POINT.json`, both verifiers and all receipts are in the remote tree. |
| 3 | Consolidate onto `main` as the sole canonical local and remote branch, without rewriting historical commits | **Done.** `git branch -m evidence main` moved the ref only: `evidence` @ `6444b11` became `main` @ `6444b11`. `git ls-remote` shows exactly one branch, `refs/heads/main`; the remote default branch is `main`. Local repo has exactly one branch, `main`, tracking `origin/main`. No commit was amended, rebased or rewritten. |
| 4 | Verify sealed immutable evidence directly against canonical Git blobs, separately from line-ending-aware working-tree verification | **Done.** New `tools/verify-sealed-blobs.py` (canonical blob check) vs the existing `tools/verify-sealed-integrity.py` (line-ending-aware working-tree check). Both PASS. See Â§4 for the line-ending finding. |
| 5 | Verify append-only ledger transitions against sealed historical baselines | **Done.** Blob-level: `LEDGER.md` and `machine-readable/ledger.jsonl` at HEAD are insertion-only vs their `f589990` blobs (148 and 6 lines inserted, **0 removed or modified**). |
| 6 | Fresh clone from GitHub; demonstrate remote recoverability incl. Git integrity, evidence integrity, negative tamper tests | **Done.** Clone of the remote at `f7e53c8`: `git fsck --full` clean; both verifiers PASS; five negative tamper tests all detected (exit 1) and the clone restored to PASS. See Â§5. |
| 7 | Record canonical URL, commit identity, tree identity, recovery verification results | **Done.** Â§3 below and `machine-readable/RECOVERY-POINT.json`. |
| 8 | Remove redundant clones, bundles and scratch artifacts only after remote recoverability was demonstrated and contents confirmed recoverable | **Done.** See Â§6. |

## 2. What was preserved (unchanged)

- Complete Git history: 11 commits, `da0657d` (baseline) â†’ `f589990` (sealed
  evidence) â†’ owner-decision transition â†’ preservation commits. Commit count
  identical locally and on the remote (11 = 11).
- Sealed evidence: `machine-readable/evidence-manifest.json` (51 files) â€” **not
  rewritten**; the sealed commit `f589990` and its tree `d0e8733aâ€¦` are intact
  ancestors of `main`.
- Append-only ledgers: `LEDGER.md` and `machine-readable/ledger.jsonl`, entries
  L-001â€¦L-017 (L-018â€¦L-022 appended by this commission, insertion-only).
- Owner decision: `docs/D-15-owner-decision-record.md` â€” disposition A accepted,
  R1 binding, obligations O-1â€¦O-8, failure classes FC-1â€¦FC-4, identifiers open.
- Recovery documentation and tooling: `RECOVERY.md`,
  `machine-readable/RECOVERY-POINT.json`, `machine-readable/bundle-receipt.json`,
  `tools/verify-sealed-integrity.py`, `tools/verify-sealed-blobs.py`.
- All receipts, harness, fixtures and logs of INV-01 and of the inherited campaign.

## 3. Canonical repository identity

| Property | Value |
|---|---|
| Canonical URL | `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git` |
| Visibility | private (API-verified) |
| Canonical branch | `main` â€” sole local branch and sole remote branch; remote default branch |
| Canonical local working copy | `<solo>\LATTICEDB-STORAGE-ARCH-INV-01` (branch `main`, tracking `origin/main`, clean tree) |
| Clone-verified remote commit | `f7e53c8373d316521097eb756e539eb3f82fa9ae`, tree `7007ea6cf65907af20344ad4e7cfa47f9c97479c` (11 commits) |
| Sealed evidence commit | `f589990003488a8c98962e1d362c67f994245291`, tree `d0e8733a479c184f236700f86f5ec91371f96711` |
| Baseline commit | `da0657d35e6fa92e5b2c6aa8dfedfda42ea129ec` |
| Live HEAD after this report is pushed | identify with `git ls-remote https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git refs/heads/main` (recorded in `machine-readable/RECOVERY-POINT.json`; a commit cannot contain its own hash) |

**Branch consolidation without history rewrite.** The pre-consolidation branch was
`evidence` @ `6444b11fecec1abcb705c461ef03081a0ace39f3`. `git branch -m evidence
main` produced `main` @ the **same** `6444b11â€¦`. Every historical commit â€” including
the `inv <inv@local>` commits made before the remote existed â€” is byte-identical
and present on the remote.

**Git identity policy (discovered, respected).** Once a remote matching
`github.com/<owner-handle>-sketch/**` is attached, a managed hook
(`~/.codex/git-identity/hooks`) requires new commits to use the approved identity
`jenol <<owner-handle>-sketch@users.noreply.github.com>` and rejects AI-agent
identities. All commits made by this commission use that identity. Historical
commits are grandfathered (`historical-exceptions.txt`) and were **not** rewritten,
per the owner's instruction.

## 4. Verification results

### 4.1 Blob-level (canonical Git blobs) â€” `tools/verify-sealed-blobs.py`

- Sealed tree identity: recorded `d0e8733aâ€¦` == actual `d0e8733aâ€¦`.
- **49 immutable sealed files**: every sealed-manifest digest is explained by the
  canonical `f589990` blob â€” **33** match the raw blob digest (LF-native files),
  **16** match the **CRLF-checkout form of the LF blob** (the inherited Windows
  text files: `logs/*`, `fixtures/*/results.json`, `harness/abi.py`,
  `machine-readable/baseline.json`, `experiments/e-new-a-results.*`). This is
  expected and now documented: the sealed manifest was generated over the
  **working tree** (CRLF for inherited files), while Git stores the LF-normalized
  blob. Both forms are canonical Git-preserved content; the verifier accepts
  exactly one form per file and records which.
- **All 49 immutable blobs are byte-identical between `f589990` and HEAD** â€”
  consolidation rewrote no historical content.
- Live ledgers at HEAD vs their `f589990` blobs: insertion-only, 0 removed/modified.

### 4.2 Working-tree (line-ending aware) â€” `tools/verify-sealed-integrity.py`

PASS: 49 immutable files match (24 byte-exact, 25 line-ending-equivalent in a
CRLF checkout); ledger order L-001â€¦L-017; ledger twins consistent (L-000 is the
index-only prior row); post-decision manifest 56 entries, 0 mismatches.

### 4.3 Fresh clone from GitHub (objective 6)

Cloned `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git`
into a disposable directory at remote commit `f7e53c8`:

| Check | Result |
|---|---|
| `git fsck --full` | clean, exit 0 |
| `tools/verify-sealed-integrity.py` | RESULT: PASS, exit 0 |
| `tools/verify-sealed-blobs.py` | RESULT: PASS, exit 0 |
| Negative test T1: altered sealed deliverable `docs/D-01â€¦` in the clone | detected â€” `MODIFIED docs/D-01â€¦`, exit 1 |
| Negative test T2: rewritten sealed ledger line | detected â€” `sealed lines â€¦ are replace`, exit 1 |
| Negative test T3: forged `LEDGER.md` index row with no JSONL twin | detected â€” `LEDGER TWINS â€¦ INCONSISTENT`, exit 1 |
| Negative test T4: committed rewrite of an immutable file (clone-local commit) | detected â€” blob-level `REWRITTEN docs/D-02â€¦`, exit 1 |
| Negative test T5: tampered sealed manifest digest | detected â€” `MANIFEST-MISMATCH`, exit 1 |
| After restoring the clone | both verifiers PASS again, exit 0, clean tree at `f7e53c8` |

## 5. Recovery procedure (now remote-first)

```
git clone https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence.git
cd latticedb-storage-arch-inv-01-evidence
git checkout main
git fsck --full
python tools\verify-sealed-integrity.py   # working-tree, line-ending aware
python tools\verify-sealed-blobs.py       # canonical blob level
```

Expected: fsck clean; both verifiers `RESULT: PASS` with exit code 0. The remote
is now the primary recovery point; the local transfer bundle was removed (see Â§6).
`RECOVERY.md` and `machine-readable/RECOVERY-POINT.json` carry the same procedure.

## 6. Cleanup record (objective 8)

Performed **only after** remote recoverability was demonstrated (fresh clone at
`f7e53c8`, fsck + both verifiers + negative tests) and recoverability of contents
was **confirmed**: the bundle tip `6c148e7`, the sealed commit `f589990` and the
baseline `da0657d` are all ancestors of `origin/main`, and local and remote commit
counts are identical (11 = 11).

| Removed | When | Why safe |
|---|---|---|
| `C:\Windows\Temp\opencode\storage-arch-01\latticedb-storage-arch-inv-01.bundle` (226,710 B, sha256 `a4028ff2â€¦`) | after the confirmed clone | its tip `6c148e7` is an ancestor of remote `main`; every commit it carried is on GitHub |
| `â€¦\remote-clone-1` (verification clone) | after its verification | a clone of the remote; redundant once the remote itself was verified |
| verification clone(s) created during this commission | after each verification | same reason |

**Retained deliberately:** `<solo>\.tmp\storage-arch-01`
(prior-session scratch, ~39 MB: a `native/` copy of the upstream tree and five
`storage-investigation-*` run directories). It is **outside** this evidence
repository, so its redundancy against the remote could not be confirmed file by
file; the owner's rule permits removal only of artifacts whose recoverability is
confirmed. It is therefore retained and recorded here rather than deleted. The
canonical upstream checkout remains at `<temp>\latticedbsharp-recovery-01\upstream`
(@ `ce4d672`) and is untouched.

**One canonical local working copy is maintained:**
`<solo>\LATTICEDB-STORAGE-ARCH-INV-01` (branch `main`,
tracking `origin/main`). No other clone of this repository is kept.

## 7. Binding constraints carried forward â€” nothing closed by consolidation

- **INV-01 terminal disposition A stands unchanged** (upstream-owned native boundary
  extension; R1 no-silent-loss obligation binding). Consolidation did not alter it.
- **Obligations O-1â€¦O-8 remain binding** on any future LatticeDB persistence work:
  authoritative committed-boundary determination; explicit refusal when integrity
  cannot be established; refusal before persistent mutation; non-mutating read-only
  inspection; atomic/protected validationâ†’writable-recovery transition; tri-state
  commit outcome; explicit legacy-format capability limitations; separation of
  readability from historical completeness.
- **Failure classes FC-1â€¦FC-4 remain distinguished**: crash consistency, accidental
  corruption, partial external modification, adversarial rollback. **No claim of
  detecting an arbitrary whole-family rollback** may be made without independently
  trusted evidence outside the family; none exists in this estate.
- **Findings AR-01â€¦AR-12 of INV-01 remain as recorded** (D-14 Â§3). They are
  consequences of the native engine's log-open path and are **not** closed,
  mitigated or re-qualified by this preservation.
- **F-S64W-01, R1-04 and H1 remain OPEN.** The missing original definition of
  F-S64W-01 is still not inferred; its refusal-before-mutation invariant is
  preserved as requirement O-3, not as a claim about current behaviour.
- **LATTICEDB-STORAGE-CONTRACT-01 remains a separate future commission** requiring
  explicit owner authorization. It has not begun.
- No implementation, no upstream submission, no package publication, no storage
  contract design, no Andirit work â€” none authorized, none performed.

## 8. Source repositories untouched

| Repository | HEAD | Working tree |
|---|---|---|
| `LatticeDBSharp` (canonical) | `7b90961` | clean |
| `LatticeDBSharp-recovery-01` (research worktree) | `40fc5b4` | clean |
| upstream LatticeDB | `ce4d672` | clean |

Verified at the close of this commission. The private evidence repository contains
only INV-01 material; no source repository content was added to or changed through it.

## 9. Terminal disposition

| Label | Meaning |
|---|---|
| **A** | Evidence preserved; remote recoverability verified. |
| **B** | Evidence preserved with explicit recovery qualifications. |
| **C** | Preservation incomplete; local evidence retained. |

### **TERMINAL DISPOSITION: A â€” EVIDENCE PRESERVED; REMOTE RECOVERABILITY VERIFIED.**

All eight objectives were met; the fresh GitHub clone passed Git integrity, both
evidence-integrity verifiers and all five negative tamper tests; the canonical
identity is recorded in Â§3; redundant artifacts were removed only after their
contents were confirmed recoverable from the remote. No qualification is required,
so disposition B does not apply; preservation is complete on the remote, so
disposition C does not apply.

**This commission stops here.**
