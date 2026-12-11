# D-15 â€” Owner decision record (decision transition)

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01
**Nature of this document:** an **append-only transition** recording an owner
decision taken after the sealed terminal record D-14. It does not amend, correct or
reopen D-01â€¦D-14, the sealed evidence manifest, or any ledger entry. Where this
document and D-14 could be read as differing, D-14 stands as sealed and this
document records only what happened after it.

**Decision accepted:** the sealed terminal disposition of LATTICEDB-STORAGE-ARCH-INV-01.
**Selected disposition:** **A â€” upstream-owned native boundary extension** (labels
A/B/C/D as defined in D-14 Â§4; the prior checkpoint's "Option C" corresponds to A).
**Binding determination:** the **R1 no-silent-loss obligation is binding**.
**Stated ground:** "Silent omission of acknowledged transactions under the declared
storage failure model is unacceptable."

## 1. Binding obligations carried forward

These obligations are **mandatory** for any future LatticeDB persistence work. They
are properties of the delivered system, not of a particular implementation, and they
are recorded here so that they survive the closure of this commission.

| Id | Obligation | Addresses | Origin in this investigation |
|---|---|---|---|
| **O-1** | **Authoritative committed-boundary determination.** The engine must establish, from evidence inside the store, which prefix of the log was committed and durable â€” not infer it from the shape of the tail. | AR-01, AR-02, AR-03 | D-01 Â§6.3; D-03 P-1, P-3; D-09 Â§3 |
| **O-2** | **Explicit refusal when recovery cannot establish integrity.** If the committed boundary cannot be established, the engine refuses with a typed, distinguishable error. A shorter history is never returned as success. | AR-01, AR-04 | D-03 P-3; D-10 A-4, A-5 |
| **O-3** | **Refusal before persistent mutation.** No persistent byte, membership or modification time of the store may change before the verdict is known. | AR-05 | D-06 Â§3; D-09 Â§3.3 |
| **O-4** | **Non-mutating read-only inspection.** An inspection reports the recovered logical state without writing the family, and states whether the history is complete or only readable. | AR-06 | D-06 Â§2; D-03 P-5 |
| **O-5** | **Atomic or otherwise protected transition from validation to writable recovery.** The move from "validated" to "repairing in place" must be atomic or protected by independent evidence, so that a crash during the transition leaves a recoverable authority or an explicit damage report. | AR-10, AR-11 | D-01 Â§5; D-04 Â§4; D-09 Â§3.3 (generation switch) |
| **O-6** | **Tri-state commit outcome.** A commit reports durable success, known failure, or unknown â€” never an inferred rollback. | SC-020, SC-021 | D-09 Â§4; D-10 Â§3 |
| **O-7** | **Explicit legacy-format capability limitations.** Where a store predates the boundary evidence, the engine states that the committed boundary is unknown; it must not present readability as completeness. | AR-02 | D-09 Â§3.3; D-10 Â§2.3 |
| **O-8** | **Separation of readability from historical completeness.** Two distinct verdicts, reported separately: "this store can be read" and "this store's acknowledged history is complete". | AR-01, AR-04, AR-06 | D-03 P-2, P-5; D-13 H1-P1 |

O-1, O-2, O-3 and O-5 are the irreducible core of disposition A. O-4, O-6, O-7 and
O-8 are the observable contract that a consumer can rely on.

## 2. Failure classes that must be distinguished

The owner requires that the following four classes be kept distinct in every future
statement, receipt and contract clause. The engine's behaviour differs by class, and
a verdict valid for one class is invalid for another.

| Class | Definition | What may be claimed | What must **not** be claimed |
|---|---|---|---|
| **FC-1 Crash consistency** | the process, OS or machine stops; the media keeps its bytes | after an acknowledgement with a completed barrier, the commit is on stable storage; recovery yields at least the acknowledged prefix | that a barrierless acknowledgement is durable; that the log was written in order |
| **FC-2 Accidental corruption** | bytes are damaged without a coordinated change of the family's history (media fault, bit rot, a partial write) | damage below the established boundary is detected and refused; damage above it may be an ignorable tail | that the damage is repaired without evidence; that the surviving prefix is complete |
| **FC-3 Partial external modification** | a legitimate external action alters part of the family (a backup that omits the sidecar, a restore of one member, a truncated copy) | the engine refuses or reports an unknown boundary; it never returns a shorter history as success | that the modification is distinguishable from a never-acknowledged tail without new evidence |
| **FC-4 Adversarial rollback** | a coordinated, consistent rollback of the family to an earlier state | nothing, from inside the engine | **any claim of detection of an arbitrary whole-family rollback** |

### 2.1 The rollback limit, stated positively

> **No claim is made, and none may be made, that the engine detects an arbitrary
> whole-family rollback.** Detection of a coordinated rollback requires
> **independently trusted evidence** â€” a monotonic high-water mark held outside the
> family â€” and such evidence does not exist in this estate. Until it does, a
> consistent older family is indistinguishable from a current one. This limitation
> is stated in D-03 Â§7 and D-09 Â§5, is consistent with the sealed prior finding
> SC-017, and is binding on every future claim made on behalf of LatticeDB
> persistence.

Where a future design introduces an external anchor, the detection claim applies
only to the rollback class that anchor covers, and the anchor's own trust basis must
be stated with the same rigour as the storage claim.

## 3. Identifier status â€” all three remain open

| Identifier | Status after this decision | Notes |
|---|---|---|
| **F-S64W-01** | **OPEN.** The missing original definition is **not inferred**. | No authoritative definition was located in any accessible source (D-13 Â§1). The evidence gap is preserved as an evidence gap. |
| **R1-04** | **OPEN.** | Andirit S6.4 re-entry gate item; not closable by this commission (D-13 Â§2). |
| **H1** | **OPEN.** | Andirit fixture/control set; out of scope (D-13 Â§3). |

### 3.1 The refusal-before-mutation invariant attached to F-S64W-01

The owner records that F-S64W-01 carries a **known refusal-before-mutation
invariant**, and requires that it be preserved. It is preserved here as follows:

1. **The invariant is binding for any future work touching this area** and is the
   same property as obligation **O-3**. A refusal must be decided before any
   persistent mutation of the family.
2. **The invariant is preserved as a requirement, not as a claim about current
   behaviour.** The current behaviour of the two revisions in scope differs, and
   the difference is recorded rather than smoothed over:
   * the published 0.3.0 baseline refuses a damaged log with `-3` and leaves the
     family content-, length- and mtime-identical (E-NEW-A `single checksum rw`);
   * upstream v0.18.1 refuses a damaged log with `-3` but the refusal path has
     already advanced the `-journal` member's modification time, because journal
     recovery runs before the WAL is opened (AR-05; D-06 Â§3).
   Therefore the invariant is **not satisfied** by the v0.18.1 writable path today,
   and O-3 is precisely the obligation that closes the gap.
3. **The invariant is not derived from, and is not evidence for, the unknown
   definition of F-S64W-01.** It is retained on the owner's authority, alongside an
   explicit statement that the identifier's meaning remains unknown.

## 4. Standing constraints for the next step

| Constraint | Source |
|---|---|
| The next intended commission is **`LATTICEDB-STORAGE-CONTRACT-01`**, which **requires separate authorisation**. It is **not** begun, scoped or implied by this document. | owner instruction |
| **No modification of the source repositories** â€” `LatticeDBSharp` (`main` @ `7b90961`), the recovery worktree (`qual-design` @ `40fc5b4`) and the upstream checkout (`v0.18.1` @ `ce4d672`) remain untouched. | owner instruction; verified clean at the decision transition |
| **No implementation** of the proposed storage extension. | owner instruction |
| **No permanent fork** of the native engine. | owner instruction; D-08 Â§3 |
| **No resumption of Andirit** work. D-13's constraints are information for the Andirit owner, not an instruction to act. | owner instruction |
| **No publication, submission, package release or consumer migration** is authorised by this decision. | standing commission constraint |
| The sealed evidence â€” D-01â€¦D-14, the sealed manifest, and ledger entries L-001â€¦L-011 â€” is **preserved without rewriting**. | owner instruction |

## 5. What this decision changes, and what it does not

**Changes.** Disposition A is now the accepted direction rather than a proposal. The
R1 obligation is binding, so D-08 Â§7's condition "if R1 is not binding â†’ D (defer)"
no longer applies, and the roadmap's Phase 0.5 decision is answered.

**Does not change.** The technical content of D-01â€¦D-14, the twelve commission
findings AR-01â€¦AR-12, the failure model, the contract propositions, the crash-point
matrix, the experiment receipts, the challenge register, and the recorded evidence
gap on F-S64W-01. It also does not authorise the native work: the roadmap's Phase 1
steps still require their own authorisation, and the upstream report package remains
prepared but unsent.

## 6. Statement of record

The owner decision of this document is recorded in the execution ledger as the
append-only transition **L-012 â€¦ L-016**, with the machine-readable twin in
`machine-readable/ledger.jsonl`. The recovery point for remote durability is stated
in `RECOVERY.md` and `machine-readable/RECOVERY-POINT.json`.
