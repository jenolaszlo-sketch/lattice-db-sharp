# D-05 â€” Counterexamples and rejected alternatives

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-05
**Method:** each candidate is attacked with concrete failure sequences drawn from
the admitted E-NEW-A traces (`experiments/e-new-a-results.json`: `intact`, `half`,
`frame`, `count`, `absent`, `checksum`) plus additional traces defined here. A
design is rejected when any trace produces *silent loss of an acknowledged
transaction* or *a verdict that depends on tail shape*.

## 1. Counterexamples against apparently-sufficient designs

### CE-1 â€” "a valid checksum on the header is enough" (defeats ALT-1, and any design that trusts the declared count)

Trace `count`: lower `frame_count` in the WAL header, recompute the header CRC.
The file is then **internally consistent and checksum-valid**. ALT-1 scans only
`[0, count)`, so every frame above the lowered count â€” including acknowledged
commits â€” vanishes, and the open succeeds. This is exactly AR-03/E-NEW-A `count`.
*Lesson:* internal consistency + checksums establish **integrity**, never
**completeness** (D-03 Â§2). The boundary must name a frame position, and the
engine must check the *named frame*, not a declared count.

### CE-2 â€” "the WAL file alone carries the truth" (defeats ALT-1 under FC-3)

Trace `absent`: remove `<path>-wal`. ALT-1 has no boundary evidence outside the
WAL, so it opens the data file and returns a shorter history as success â€”
AR-01/E-NEW-A `absent rw`. ALT-2 refuses: the evidence file still exists, its
generation disagrees with the (missing) header, verdict = `UnknownBoundary` â†’
refusal before any mutation.

### CE-3 â€” "two slots in one 4 KiB block are two domains" (defeats ALT-3)

A single torn 4 KiB write can damage both slots simultaneously; the DUAL
experiment measured 21/59 supported damage combinations silently losing the
newest commit (SC-015). *Lesson:* failure-domain independence is a property of
**separate files/units**, not of offsets within one block. ALT-2 therefore puts
the evidence in its own file with its own CRC.

### CE-4 â€” "the boundary field can be made self-describing" (defeats the naive fix of extending `synced_frames`)

On U18, `synced_frames` is a lower bound that by construction excludes the frame
carrying it (AR-02, `wal.zig:772`): a record cannot durably vouch for a frame
that contains the record itself. Any single-file self-reference has this
problem; that is why ALT-2 moves the vouching record to a different unit
(ALT-2's evidence file), where it *can* name its own frame position durably.

### CE-5 â€” "recovery can just replay everything it can validate" (defeats tail-shape replay)

Tail-shape replay makes the verdict depend on how many frames happen to exist
(AR-04: the same bit flip is fatal in a multi-frame log and silently accepted in
a one-frame log on U18). Under ALT-2 the verdict is a function of the named
boundary B and the integrity of frames `[0, B]` only â€” identical regardless of
what lies beyond B.

### CE-6 â€” "a full-image copy per commit is the safest" (qualifies ALT-4)

FULL is *sufficient* (nothing is ever lost) but SC-018 measured ~1 GiB written
per 1 KiB update and 3 barriers per transaction: correct, but operationally
prohibitive, and it converts every crash into a full-image rebuild. Sufficiency
without proportionality is not a recommendation (D-04 Â§2).

### CE-7 â€” "the wrapper can detect the loss after the fact" (defeats ALT-5 as sole mechanism)

A managed outcome contract can report `unknown` honestly (SC-020â€¦SC-022), but it
cannot make the native open *return* the acknowledged transaction or *refuse*;
the silent loss has already happened inside the native store. ALT-5 is
therefore a wording layer, never an R1 mechanism.

### CE-8 â€” "checkpointing makes the boundary question moot" (rejected)

S-01 (admitted draft) already notes a checkpoint is unnecessary for
acknowledgement; conversely a checkpoint *cannot* certify the WAL boundary â€”
the checkpoint is derived from the log, so it inherits whatever the log's
boundary ambiguity was. ALT-2 keeps checkpoint as a compaction mechanism (D-06 Â§6)
with its own generation switch, not as evidence.

### CE-9 â€” "FC-4 rollback is detectable with a higher counter inside the family" (rejected)

Any counter inside the family is rolled back with it (SC-017). Only an anchor
outside the family's trust domain (ALT-6) works, and that needs independently
trusted external evidence â€” explicitly outside this commission (D-03 Â§4,
D-14 R-EXT). **No FC-4 detection claim is made anywhere in this contract.**

### CE-10 â€” "refusal can happen after a quick look at the files" (defeats AR-05-type mutation)

On the P15 baseline a *refused* read-write open still updated the `-journal`
file's mtime (AR-05): the verdict path itself mutated the family. Any design
whose validation opens a member read-write is excluded. ALT-2 validates through
a read-only overlay staged in memory (D-06 Â§5, D-10 Â§4); Q-M1 in D-13 verifies
bytes, membership, mtimes and metadata are unchanged after a refusal.

## 2. Rejected-alternative register

| Alt | Rejected by | Primary counterexample |
|---|---|---|
| ALT-1 single-domain boundary | AR-01, AR-02, AR-03; E-NEW-A `count`/`absent` | CE-1, CE-2, CE-4 |
| ALT-3 dual-slot in one unit | SC-015 (21/59 silent loss) | CE-3 |
| ALT-4 full-image protocol | SC-016â€¦SC-019 (cost, 3 barriers/txn) | CE-6 |
| ALT-5 managed-only | R1 impossible without native evidence | CE-7 |
| ALT-6 external anchor (for this commission) | SC-017 + commission Â§2 (no external-evidence claim) | CE-9 |
| Tail-shape replay | AR-04 | CE-5 |
| Checkpoint-as-evidence | CE-8 | CE-8 |
| Post-hoc refusal after mutation | AR-05 | CE-10 |

## 3. What survives all counterexamples

ALT-2 (selected in D-04) is the only candidate that, for every admitted trace,
either returns the complete acknowledged history or issues a typed refusal
before any persistent mutation, with a verdict independent of tail shape, at
one extra fsync per commit. Its residual limits (FC-4, device-level assumptions,
legacy completeness) are carried as explicit qualifications in D-03 Â§4 and D-14 â€”
not hidden.
