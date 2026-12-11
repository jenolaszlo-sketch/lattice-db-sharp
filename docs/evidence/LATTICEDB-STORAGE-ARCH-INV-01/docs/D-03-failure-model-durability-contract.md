# D-03 â€” Failure model and durability contract

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-03
**Inputs:** D-01 (architecture), D-02 (applicability), the sealed prior checkpoint
(`LatticeDBSharp/docs/latticedbsharp-refresh-strategic-checkpoint-01/FINDINGS-REGISTER.md`),
the draft contract `STORAGE-CORRECTNESS-CONTRACT.md` (S-01â€¦S-09, owner acceptance
still open), and the receipts of E-NEW-A.

## 1. Failure model

The classes below are **not** interchangeable. Each has a different oracle, and the
engine's behaviour differs by class. The prior campaign's `checksum` case damages an
early frame; `half`/`frame`/`count`/`absent` damage or hide the newest frame. Any
statement that does not name its class is unusable.

| Class | Fault | What is guaranteed | Oracle |
|---|---|---|---|
| **F-A** Process kill | the process dies at an arbitrary instruction; the OS keeps the file system | everything the process wrote is in the OS page cache and survives the process; nothing is lost | reopen must return a state at least as new as the acknowledged frontier, or refuse |
| **F-B** OS crash | the OS dies; the file system survives but the page cache does not | only what reached the device survives; write ordering within the device is not guaranteed | same as F-A, with device barriers honoured |
| **F-C** Power loss | the device loses its write cache | only what a device barrier confirmed survives | same as F-B |
| **F-D** Media alteration after acknowledgement | bytes are changed, truncated, removed, reordered or hidden **after** the acknowledgement | nothing â€” the engine is told a different history than the one that was acknowledged | the engine must either return the complete acknowledged history or **refuse**; it must never return a shorter history with success |
| **F-E** Whole-artefact rollback | an older copy of the family is restored | the engine sees a consistent but older history | undetectable without an external monotonic reference (SC-017) |
| **F-F** Concurrent access | a second process opens the same family | the writer's exclusive file lock excludes it | the second open is refused while the writer holds the file |
| **F-G** Environment change | a different build, format or option opens the family | version and UUID checks apply | typed refusal (`VersionTooNew`, `UuidMismatch`) |
| **F-H** Malformed content | a record with an undefined type, or a payload that does not decode | none | typed refusal, never a process termination |

**The contract boundary.** F-Aâ€¦F-C are *durability* faults: the engine's barrier
discipline decides what survives. F-Dâ€¦F-H are *integrity* faults: the engine's
verification decides whether it can still trust what it reads. The sealed prior
checkpoint already drew this line: the 0.3.0 process-kill/hard-kill qualification
was **not** contradicted by SC-001, because SC-001 is an F-D fault; the proposed
R1 no-silent-loss contract **was** contradicted.

P15 satisfies F-Aâ€¦F-C for an ordinary process kill (commit barriers the log before
acknowledging, and the log is replayed on the next writable open). Neither P15 nor
U18 satisfies F-D. U18 satisfies most of F-H for *malformed payloads* but not for an
unknown record type (SC-003/U-2).

## 2. Durability contract

The contract below is the commission's proposal. It refines the draft S-01â€¦S-09 into
individually testable propositions; the mapping to the draft is given so that the
owner can accept or reject proposition by proposition. Nothing here is authorised as
an implementation.

| Id | Proposition | Testable success condition | P15 | U18 |
|---|---|---|---|---|
| **P-1** | An acknowledgement means the commit record is on stable storage, in a unit whose durability is independently recorded. | After `commit` returns success, the newest durable boundary covers the commit's LSN. | **Fails** â€” no boundary is recorded (F-14). | **Fails** â€” the statement excludes the carrying frame (`wal.zig:772`). |
| **P-2** | Recovery returns a serial committed prefix at least as new as the acknowledged frontier, each transaction exactly once. | Reopen returns every acknowledged transaction, in order, exactly once. | Holds for intact storage; **fails after F-D damage** (SC-001). | Holds for intact storage; **fails after F-D damage** (SC-011). |
| **P-3** | A proved incomplete, unpublished tail may be ignored; anything else is a typed refusal. | The engine distinguishes "never acknowledged" from "acknowledged and then damaged". | **Fails** â€” the tail rule cannot tell them apart (patch lines 30-43). | **Fails** â€” the synced statement is a lower bound that excludes the newest frame. |
| **P-4** | An integrity error never certifies rollback; refusal precedes repair. | A refusal leaves the family unchanged and does not authorise a shorter history. | Partly: refusal leaves the family unchanged; a **successful** open does rewrite it (SC-008). | **Fails in part** â€” a refused writable open still touches `-journal` (F-07). |
| **P-5** | The authoritative inspection is a pinned logical snapshot including applicable committed WAL, or a typed inability. | A read-only inspection shows the acknowledged history. | **Fails** â€” read-only never replays (F-01). | Holds â€” overlay replay, files untouched. |
| **P-6** | Before authorisation, inspection preserves membership, length, content and modification time of every family member. | Byte comparison plus mtime comparison of all members, before and after. | Holds for read-only; a writable open rewrites the log by design. | Holds for read-only; a refused **writable** open advances `-journal`'s mtime (F-07). |
| **P-7** | A commit's outcome is explicit: durable success, known failure, or unknown â€” never inferred. | The wrapper reports the three outcomes separately. | **Fails** â€” `Commit` can throw after the commit is durable and leaves the transaction active (SC-020). | Same managed surface. |
| **P-8** | Exactly one cooperative owner per local store; one writer; tracked reader lifetimes; exclusive admission for promotion. | A second open is refused while a writer holds the file. | Holds (`page_manager.zig:118-124`). | Holds. |
| **P-9** | Storage mode, format version, flush policy and locking are configured and enforced, or the operation is rejected. | The engine refuses a configuration it cannot honour. | Partly â€” no sync mode exists; `lock=false` is accepted silently. | Holds â€” `sync_mode` is explicit, `lock=false` is still accepted. |
| **P-10** | A durable acknowledgement survives every F-Aâ€¦F-C fault; an F-D fault yields either the complete history or a refusal. | The matrix of D-04. | F-Aâ€¦F-C hold; **F-D fails**. | F-Aâ€¦F-C hold; **F-D fails**. |

## 3. Why P-1 and P-3 fail in both revisions

The engine's log is a sequence of frames plus a header that counts them. An
acknowledgement is "the commit record was written and the log was fsynced". The
durable fact that must survive is *"the frame containing this commit was on stable
storage"*. Neither revision writes that fact anywhere except inside the frame that
carries it â€” and inside a frame, a fact cannot vouch for the frame that contains it.

* **P15** has no such field at all. The only surviving trace of "the log was
  fsynced" is the *absence* of a torn tail, which is exactly what a damaged tail
  also looks like. The patched open path (`patch lines 30-43`) resolves the ambiguity
  in favour of "torn tail": it truncates the newest declared frame and lowers the
  count, regardless of whether that frame was acknowledged.
* **U18** adds `synced_frames`, which is a genuine improvement: it lets the engine
  refuse damage that happened **below** a proven-synced boundary (mid-log corruption
  â†’ `-3`). But the statement is written by the frame itself and counts the frames
  synced *before* it (`wal.zig:772`), so the newest frame never carries a statement
  about itself. The boundary that the open-time scan derives (`wal.zig:580-583`)
  therefore always sits **below** the newest frame, and damage to the newest frame
  is classified as an unsynced tail and silently trimmed (`wal.zig:591-601`).

Two further properties make the ambiguity unavoidable in the current format:

1. **The header count is the scan bound** (`wal.zig:423` B15, `wal.zig:571` U18).
   A count that is valid but lower than the frames present is indistinguishable from
   a correctly closed log; U18 responds by deleting the surplus frames
   (`wal.zig:528-531`).
2. **The commit frame is written before the header that counts it**
   (`wal.zig:608-614`, `wal.zig:787-793`). So the pair (frame present, count stale)
   is a legitimate post-crash state, and the format has no way to record "the count
   was stale, and the frame was synced".

## 4. The contract the evidence supports today

Stated positively, and scoped to what the evidence proves:

> **Contract C-BASELINE (holds today).** After an acknowledged commit, a subsequent
> writable open of an **unaltered** family returns a state at least as new as the
> acknowledged frontier, each acknowledged transaction present exactly once, in order.
> The acknowledgement is preceded by a WAL fsync (P15 unconditionally; U18 in `.full`
> mode). A concurrent second open is refused while a writer holds the file.

> **Contract C-INTEGRITY (does not hold today).** After an acknowledged commit,
> **any** alteration of the family's bytes â€” truncation, removal, reordering,
> duplication, hiding behind a valid but lower count â€” must yield either the
> complete acknowledged history or a typed refusal. Neither revision meets this.

The gap between C-BASELINE and C-INTEGRITY is exactly the space in which the
architectural decision of D-08/D-09 has to be made: it is not a matter of parsing
more strictly, it is a matter of the format carrying a fact it currently does not
carry.

## 5. What would close the gap

Minimal necessary properties, each independently checkable, in decreasing cost:

| # | Property | Effect if added |
|---|---|---|
| **N-1** | A commit's durability is recorded in a **separate** unit from the commit record (for example a fixed-size "commit evidence" record written and synced after the frame, carrying LSN, frame number, transaction id and a log generation). | The newest durable boundary becomes a *positive* fact. Damage above it is an unsynced tail; damage below it is corruption and refuses. |
| **N-2** | The evidence unit is protected by its own checksum and is never overwritten in place; it is appended. | Evidence cannot be silently edited. |
| **N-3** | The log carries a monotonically increasing **generation** number, and the switch to a new generation is atomic (the header names the generation and the frames carry it). | A truncated or rolled-back log is detected; checkpoint retirement becomes atomic instead of an in-place truncation. |
| **N-4** | The declared frame count is advisory. Bytes past the declared end are **reported**, not truncated; a count that disagrees with the evidence is a typed refusal. | Kills F-03 (silent hiding) and the evidence-destroying truncation in U18 (`wal.zig:528-531`). |
| **N-5** | The record-type discriminant is validated at parse time; an unknown type is `InvalidRecord`. | Kills F-04/H (process termination on malformed content). |
| **N-6** | Redo failures are fatal to the open (already true in U18). | Kills F-09. |
| **N-7** | A read-only inspection replays committed WAL in memory (already true in U18). | Kills F-01. |
| **N-8** | A refusal is side-effect free: no journal creation, no truncation, no header rewrite before the verdict is known. | Kills F-07. |

N-1 and N-2 are the irreducible minimum for P-1/P-3; N-3 and N-4 are what make
checkpoint retirement and count handling safe. The cost profile of implementing
them is analysed in D-08; the prior commission's rejected designs are the reference
points (SC-015 dual-slot: 21 of 59 supported combinations silently lost; SC-016â€¦019
full-image: model-passed but disproportionate â€” a 1 KiB update in a 1 GiB database
writes about 1 GiB).

## 6. Relation to the draft S-01â€¦S-09

| Draft | Corresponding propositions here | Note |
|---|---|---|
| S-01 | P-1, P-7 | S-01's "durable success follows stable payload and stable publication evidence" is P-1; the engine has no publication evidence. |
| S-02 | P-2 | S-02's oracle (serial committed prefix at least as new as the frontier) is exactly what F-D damage breaks. |
| S-03 | P-3, P-4 | "Recovery and detection have distinct oracles" is violated wherever an F-D fault is silently repaired. |
| S-04 | P-5 | Read-only inspection is an authoritative snapshot only in U18. |
| S-05 | P-6 | The mtime clause is what catches F-07; a byte comparison alone would have missed it. |
| S-06 | P-6 | â€” |
| S-07 | P-5 | Authorisation must consume the same ownership object. |
| S-08 | P-3, P-4 | "No destructive reuse until a stable, verified checkpoint independently covers all certified deltas" â€” the current checkpoint cannot certify the boundary. |
| S-09 | P-8, P-9 | "Configure and enforce storage mode, format version, durable flush and locking or reject the operation" â€” `lock=false` is currently accepted silently. |

## 7. Residual limits that no design in this investigation removes

- **Coordinated rollback of every authority** (F-E) cannot be detected inside the
  engine; it needs a separately trusted high-water mark (SC-017). Any disposition
  that claims otherwise is wrong.
- **Restoration of arbitrarily deleted bytes** needs redundancy, not a format.
- **Physical power loss and bare-metal platforms** were not exercised in this
  commission or in the inherited evidence (SC-014); the receipts are Windows
  process-level and byte-level, not device-level.
