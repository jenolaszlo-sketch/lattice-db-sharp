# D-14 â€” Residual findings, qualifications and implementation prerequisites

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-14
**Rule (commission Â§6):** no existing finding is closed by this design. The four
categories are distinguished explicitly: addressed-by-design / demonstrated-by-
implementation / independently-qualified / eligible-for-closure. **Nothing in
this commission is demonstrated by implementation or eligible for closure** â€”
this is a design commission; there is no implementation.

## 1. Existing findings â€” status preserved

AR-01â€¦AR-12 (INV-01 D-14 Â§3), SC-001â€¦SC-026 (FINDINGS-REGISTER), and the open
identifiers **F-S64W-01, R1-04, H1** all remain exactly as recorded. In
particular:

- **F-S64W-01 remains OPEN and its definition is still not invented.** Its
  refusal-before-mutation invariant is preserved as requirement O-3 and is
  carried by D-07 INV-5 / D-10 Â§3 / Q-M1.
- **R1-04 and H1 remain OPEN** (INV-01 D-13, D-15 Â§3).
- No finding was closed, narrowed, or re-scoped by this contract. Each AR/SC
  finding is *addressed by the design* where D-02 Â§4 says so; "addressed" is not
  "closed" â€” closure requires the D-13 qualification evidence, independently
  produced.

## 2. Qualifications attached to the recommended contract

| Id | Qualification | Source |
|---|---|---|
| Q-1 | **FC-4 is not addressed**: no detection of arbitrary whole-family rollback is claimed; doing so requires independently trusted external evidence (an out-of-family anchor, ALT-6) | SC-017, CE-9, commission Â§2 |
| Q-2 | Power-loss durability claims are **environmental (E1â€“E3)** and have never been validated by device-level fault injection on this estate; until Q-DEV runs, claims stay exactly as limited as SC-014 | SC-014, D-03 Â§4 |
| Q-3 | Legacy (v2/v3) families cannot be certified complete (`CANNOT-CERTIFY`); migration marks the legacy prefix uncertified until the first v4 commit | AR-02, D-11 |
| Q-4 | One extra fsync per commit (or a reported, coarser boundary if batched) | D-09 Â§4/Â§5, D-12 |
| Q-5 | CRC32C is unkeyed: adversaries with write access to all members are outside the model | D-03 Â§4 |
| Q-6 | The lock is a cooperation protocol (E5), not a security boundary | D-03 Â§3 |
| Q-7 | E-CTR-01 validated the *verdict model* on 12 fixed cases; it is a design-stage analytical check, not qualification of any implementation | ledger L-005/L-006 |

## 3. Implementation prerequisites (before any implementation commission)

1. Upstream review and acceptance of a WAL v4 + evidence-file change
   (disposition A; Q-C1 gate). Fallback if refused: INV-01 D-08 Option B
   (scoped downstream fork) with the same contract.
2. Q-DEV device-level fault injection capability (SC-014 gap).
3. Independent oracles O-LEDGER / O-REPLAY / O-BOUNDARY / O-MUTATION built as
   separate code (D-13 Â§1) â€” not derived from production code.
4. Legitimate-state corpus fixed before judging strictness (SC-012 lesson).
5. Backup/restore runbooks updated to include `P-wal.evidence` (D-11 Â§5).
6. Managed-track tri-state outcome wording (ALT-5 layer, O-6) regardless of
   the native change.

## 4. What this commission did NOT do

No implementation, no production format change, no upstream fork or submission,
no package publication, no Andirit remediation, no changes to any canonical
source repository (verified: LatticeDBSharp `7b90961`, recovery worktree
`40fc5b4`, upstream `ce4d672`, all clean). One bounded analytical experiment
(E-CTR-01) was executed under a pre-declared budget. No finding was closed.
