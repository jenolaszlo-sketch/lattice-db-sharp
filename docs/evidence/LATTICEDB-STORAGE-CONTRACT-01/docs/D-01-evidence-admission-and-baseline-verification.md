# D-01 â€” Evidence admission and baseline verification

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-01
**Status:** executed before any design work, as the commission requires.

## 1. Authorized evidence source

| Property | Value |
|---|---|
| Canonical URL | `https://github.com/<owner-handle>-sketch/latticedb-storage-arch-inv-01-evidence` |
| Declared baseline | branch `main`, commit `71c91043b5bf26937217c290cee754bb081be39d`, tree `dca20a8210f417e2554f875bd8c2fa8a820fd921` |
| Visibility | private (verified via GitHub API in PRESERVE-01) |

## 2. Recovery and verification performed

The repository was cloned from the canonical URL into a disposable scratch area
(`C:\Windows\Temp\opencode\contract-01\evidence-clone`). Verification results:

| Check | Result |
|---|---|
| Cloned branch | `main` |
| Cloned commit | `71c91043b5bf26937217c290cee754bb081be39d` â€” **matches** the declared baseline |
| Cloned tree | `dca20a8210f417e2554f875bd8c2fa8a820fd921` â€” **matches** the declared baseline |
| `git fsck --full` | clean, exit 0 |
| Commit count | 12 |
| Verifier 1 â€” `tools/verify-sealed-integrity.py` (working-tree, line-ending aware) | `RESULT: PASS`, exit 0. 49 immutable sealed files match their sealed digest (24 byte-exact, 25 line-ending-equivalent under `core.autocrlf=true`); `LEDGER.md` and `machine-readable/ledger.jsonl` are insertion-only vs the sealed `f589990` baseline (265 and 11 lines inserted, 0 removed/modified); ledger order L-001â€¦L-022; index/JSONL twins consistent (L-000 is the index-only prior row); post-decision manifest 58 entries, 0 mismatches |
| Verifier 2 â€” `tools/verify-sealed-blobs.py` (canonical Git blob level) | `RESULT: PASS`, exit 0. Sealed tree identity `d0e8733aâ€¦` matches; all 49 sealed-manifest digests are explained by the `f589990` blob (33 raw blob digests, 16 CRLF-checkout forms of the LF blob â€” the sealed manifest was generated over the working tree); all 49 immutable blobs byte-identical between `f589990` and HEAD, so PRESERVE-01 rewrote no historical content; ledgers insertion-only |
| Local canonical INV-01 copy cross-check | `<solo>\LATTICEDB-STORAGE-ARCH-INV-01` is on `main` @ the same commit and tree, tracking the canonical remote â€” the scratch clone and the local canonical copy agree |

**Both evidence integrity verifiers were executed and passed before any design
work commenced.** No design statement in D-02â€¦D-16 rests on unverified evidence.

## 3. Evidence admitted (read in full or in cited part)

From the verified clone:

- INV-01 deliverables `docs/D-01`â€¦`docs/D-14` and `docs/D-15-owner-decision-record.md`
  (sha256 `a19a5da6â€¦`), `docs/PRESERVE-01-terminal-report.md`;
- `STORAGE-CORRECTNESS-CONTRACT.md` (draft S-01â€¦S-09, sha256 `e766d68dâ€¦`);
- `RECOVERY.md`, `machine-readable/RECOVERY-POINT.json` (sha256 `0bf308afâ€¦`),
  `machine-readable/ledger.jsonl`, `machine-readable/evidence-manifest.json`,
  `machine-readable/evidence-manifest-2.json`, `machine-readable/bundle-receipt.json`;
- `experiments/e-new-a-results.json` / `.txt`, `experiments/confirm-decisive-matrix.py`;
- `harness/campaign.py` (damage semantics), `fixtures/oracle.json`.

From the canonical `LatticeDBSharp` checkout (read-only, `main` @ `7b90961`):

- `docs/latticedbsharp-refresh-strategic-checkpoint-01/FINDINGS-REGISTER.md` â€”
  SC-001â€¦SC-026, the sealed prior findings (including SC-015 dual-slot, SC-016â€¦SC-019
  full-image, SC-012 strict-mode, SC-017 rollback limit, SC-014 platform limits,
  SC-020â€¦SC-022 managed outcome ambiguity, SC-002/SC-003/SC-008/SC-009/SC-011).

Read-only source inspection (upstream v0.18.1 @ `ce4d672`, `<temp>\latticedbsharp-recovery-01\upstream`)
for on-disk layout constants used by the design: `wal.zig` `FRAME_SIZE = 4096`,
4096-byte `WalHeader` block, 32-byte `WalFrameHeader`, WAL format v3 (v2 when
empty), page size 4096.

## 4. Admission decision

The evidence at the declared baseline is **admitted as authoritative** for this
commission. All requirements, obligations, findings and exclusions cited in D-02
are traced to these admitted sources. Nothing was reconstructed by inference; where
the evidence is silent (notably the definition of F-S64W-01), the silence is
recorded, not filled.

## 5. Constraints carried into this commission

No changes to canonical source repositories; no native storage implementation; no
production format changes; no upstream fork or submission; no package
publication; no Andirit remediation. Read-only source inspection and isolated,
bounded analytical experiments only, with budgets declared before execution (see
ledger L-005). This commission produces design documents; a successful design
disposition is not implementation authorization, independent qualification, or
finding closure.
