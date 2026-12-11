# D-09 â€” Recommended direction

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-09
**Disposition:** Option A of D-08 â€” **upstream-owned native boundary extension**,
with a conservative downstream outcome contract in the meantime.
**Status:** design proposal for owner review. Nothing in this document is
implemented, merged, submitted or authorised.

## 1. The one-sentence direction

> Give the native engine a way to state, in a unit that is not the one carrying the
> data, **which prefix of the log was durable when the last acknowledgement was
> made** â€” and make the engine act on that statement instead of guessing from the
> shape of the tail.

Everything else in this document is engineering consequence.

## 2. Why the current design cannot be repaired by parsing

The engine's open-time decision has two inputs: the declared frame count and the
integrity of the frames it can see. Neither can answer the question "was the newest
frame acknowledged?", because:

* the count is rewritten after every frame and is **recomputable** â€” a valid but
  lower count is indistinguishable from a correct one (P15 `wal.zig:423`, U18
  `wal.zig:571`);
* the frame's own checksum proves the frame is **intact**, not that it was
  **durable** â€” a durable frame and a never-synced frame have the same shape;
* U18's `synced_frames` is the closest existing thing to the missing fact, but it
  is a **lower bound written by the frame itself**, so it can never cover the frame
  that carries it (`wal.zig:772`). Making it cover itself would require a second
  write to the same frame â€” which is the same class of problem.

So the fix is not "validate more". It is "record the fact somewhere else".

## 3. Proposed design (WAL v4, upstream)

### 3.1 New artefacts

| Artefact | Purpose | Lifecycle |
|---|---|---|
| **Commit-evidence region** | a small, protected region that names the newest durable boundary | appended in generations; never overwritten in place within a generation |
| **Generation counter** | identifies which log incarnation is current | in the WAL header and in every frame and evidence record |

The evidence region is deliberately **separate from the WAL payload**. Its size is
fixed and small (a few hundred bytes), so it can be written and synced without
rewriting anything else, and so that a torn write to it cannot damage the log it
describes.

### 3.2 Commit protocol

```
1. append txn_commit to the current frame
2. flush the frame; write the header; file.sync()          â† existing barrier
3. append a commit-evidence record naming
      { lsn, frame_number, txn_id, generation, previous_evidence_digest }
   into the evidence region; file.sync()                    â† NEW barrier
4. return success
```

The acknowledgement follows step 3, so the evidence covers the commit. The
additional cost is **one fsync per acknowledged commit** and one small record per
commit â€” the same shape as PostgreSQL's control file, without a second file.

Ordering matters: step 3 must not be reordered before step 2, and the evidence
record must be written **after** the frame it describes, so that "evidence exists"
implies "the frame existed".

### 3.3 Recovery algorithm

```
read the WAL header; validate magic, version, UUID, header checksum
read the evidence region; validate its own checksum and its generation

if the evidence is unreadable or its generation disagrees with the header:
        typed refusal (Damaged) â€” never a guess

let B = the boundary named by the last valid evidence record

scan frames [0, B.frame_number]:
        every frame must classify as valid; a failure is corruption:
                typed refusal (Damaged)

frames after B are, by definition, never acknowledged:
        they may be ignored; they may also be truncated, but truncation is then
        an explicit, reportable action, not a silent repair

if a frame between 0 and B is missing:
        typed refusal (Damaged) â€” the acknowledged history is incomplete
```

### 3.4 What each current failure becomes

| Fault today | Behaviour under the proposal |
|---|---|
| F-D1 final frame cut mid-frame | the frame is beyond B â†’ ignored â†’ **but B itself is missing from the frame stream** â†’ the scan of `[0, B.frame_number]` finds the frame incomplete â†’ **typed refusal** (or: if the cut frame is *after* B, ignore). The distinction is made by the evidence, not by the shape of the tail. |
| F-D2 final frame removed | same as F-D1 |
| F-D3 count lowered, checksum recomputed | the count is advisory; the evidence names the boundary â†’ the engine checks the frame at `B.frame_number` â†’ the frame is present and valid â†’ the transaction is replayed â†’ **the acknowledged transaction is returned**; the surplus bytes are reported, not deleted |
| F-D4 WAL removed | the evidence region is also absent â†’ **typed refusal**, not a silent shorter history |
| F-D5 checksum damage in an early frame | the frame is below B â†’ **typed refusal** (already the behaviour in P15/U18 for multi-frame logs) |
| F-D6 middle-frame damage | refusal (unchanged) |
| F-D8 unknown record type | `InvalidRecord` â†’ refusal (N-5) |
| torn tail from a crash *before* the acknowledgement | no evidence record was written â†’ the frame is beyond B â†’ ignored â†’ correct, and now decided by evidence rather than by the tail's shape |
| checkpoint retirement | the new generation is published atomically; the old log is retired by a switch, not by an in-place truncation (N-3) |

The single most important change is in F-D3: **the boundary is named by data, so a
count that disagrees with it is detected** rather than obeyed.

### 3.5 Non-goals

* The proposal does not attempt to detect a coordinated rollback of the whole family
  (F-E, SC-017); that needs an external monotonic reference and is out of scope.
* It does not attempt to restore arbitrarily deleted bytes; that needs redundancy.
* It does not change the query, graph or transaction semantics, the page store, or
  the B+Tree layout. It changes the log's *evidence*, not its content.

## 4. The managed track (no format change)

The wrapper cannot fix the native defect and is forbidden from parsing the log. It
can, however, stop lying about the outcome. Concretely, and consistent with the
prior checkpoint's SC-020â€¦SC-022:

| Managed behaviour | Requirement |
|---|---|
| Commit outcome | three explicit outcomes: durable success, known failure, **unknown**. A commit that throws after the native commit may already be durable must be reported as unknown, and the transaction must not be reported as rolled back when it was not. |
| Open outcome | "the store opened and this is the state it recovered to" â€” never "your acknowledged history is intact". |
| Destructive-path warning | a consumer that opens a family read-write after damage will destroy the evidence; the wrapper must say so, and the recommended workflow is to copy the family first. |
| Inspection | on a build with the U18 overlay read-only path, the read-only open is the preferred inspection path; on 0.3.0 there is none, and the wrapper must say that too rather than offering a read-only open as an audit. |

## 5. What would falsify this direction

| Observation | Consequence |
|---|---|
| The extra fsync per commit is unacceptable for the intended workload | the evidence could be batched â€” the cost is then "the boundary is coarser", which must be stated in the contract rather than hidden |
| Upstream refuses a WAL v4 | the fallback is Option B of D-08 (scoped downstream fork), with the same design |
| The estate cannot run device-level fault injection | the format change can still be qualified at byte level (the class of fault that matters here), but the power-loss claim must stay limited, exactly as SC-014 limits it today |
| A reviewer shows that a valid evidence record can itself be forged or rolled back | the design needs a monotonic anchor outside the family (an external high-water mark) â€” which moves F-E into scope and is a larger project |

## 6. Relation to the previously rejected designs

* **DUAL** (dual-slot WAL v4, `42f3eb7`, rejected by `40fc5b4`) failed because both
  slots shared one physical 4 KiB unit: 21 of 59 supported combinations silently
  lost. The proposal here does **not** use two slots in one unit; the evidence
  region is a separate, independently checksummed unit, and the atomic switch at
  retirement is a generation change, not a slot choice.
* **FULL** (full-image reference protocol) is not re-proposed: its cost profile
  (SC-018) is disproportionate, and the defect it was designed for is a *boundary*
  problem, not a *volume* problem.
