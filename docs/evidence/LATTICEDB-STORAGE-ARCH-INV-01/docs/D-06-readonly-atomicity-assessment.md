# D-06 â€” Read-only, atomicity and side-effect assessment

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-06
**Question:** what does an inspection of a store actually do, and what can a consumer
rely on after it returns?

## 1. The three open modes that exist

| Mode | WAL | Journal | Writes to the family | Sees pending WAL | Basis |
|---|---|---|---|---|---|
| `ro` (read-only, WAL enabled) | opened | applied (read-only) | **none** | P15: no. U18: **yes** | P15 `database.zig:997`; U18 `database.zig:1319-1380` |
| `ro-off` (read-only, WAL disabled) | not opened | applied (read-only) | none | no | same gate |
| `rw` (read-write) | opened and **written** | applied and **written** | yes | yes | â€” |

## 2. Read-only behaviour, per revision

### P15 (published baseline)

`database.zig:997` â€” `if (options.config.enable_wal and !options.read_only)`. A
read-only open therefore **never opens the log**:

- Pending acknowledged transactions are invisible. The read-only view is the data
  file as of the last checkpoint (E-NEW-A `single intact ro` â†’ `[10]` where the
  acknowledged set was `[10,21]`).
- A damaged log is invisible: `single checksum ro` opens successfully and returns
  `[10]`, while the same family in `rw` is refused with `-3`. A consumer that
  inspects read-only cannot detect damage that the writable path refuses.
- The family is preserved: content, length and modification time of every member
  are unchanged in every read-only trial of E-NEW-A (12 of 12 rows).

Consequence: **a read-only open on P15 is not an audit path.** It is a view of the
checkpoint, nothing more. Any consumer workflow that treats a successful read-only
open as evidence of a healthy store is wrong on this revision.

### U18 (upstream v0.18.1)

`database.zig:1319-1380`: a read-only open with pending WAL work opens a writable
database **over an in-memory `OverlayVfs`** (`storage/overlay_vfs.zig`), so recovery
runs, WAL replay happens and the repaired/rewritten images stay in memory:

- The read-only view **includes committed WAL state** (E-NEW-A `single intact ro`
  â†’ `[10,21]`; `multi intact ro` â†’ `[10,21,32]`).
- The family is preserved: every read-only trial leaves content, length and mtime
  unchanged, including the trials that end in refusal (`multi checksum ro` â†’ `-3`,
  unchanged).
- The engine's own repairs (journal replay, WAL header rewrite, tail trim) happen
  **inside the overlay**, so they are invisible on disk.

Consequence: **a read-only open on U18 is an authoritative logical inspection**
provided the caller understands that the answer is "the state this family would
recover to", not "the state this family currently stores".

### The gap between them

The same call, the same family, the same acknowledged set, two different answers.
A consumer that migrates from 0.3.0 to a U18-based build silently changes the
meaning of its read-only path. This belongs in the compatibility matrix of any
consumer documentation.

## 3. Atomicity of the writable path

| Property | P15 | U18 |
|---|---|---|
| Multi-page flush atomicity | **none** â€” pages are written in place; a crash mid-flush leaves a mixture of old and new pages | double-write journal; the file is always a whole image (`journal.zig:1-16`) |
| WAL retirement atomicity | in-place truncation, no generation | in-place truncation, no generation |
| Atomic switch between log generations | **none** | **none** |
| Redo idempotence | best-effort; failures swallowed (`recovery.zig:396,403,410`) | assignment semantics; any failure refuses the open (`recovery.zig:445,481`) |
| Evidence preservation on refusal | family unchanged | **family touched**: `-journal` mtime advances before the verdict is known |
| Evidence destruction on success | the log is trimmed, truncated, checkpointed and rewritten (SC-008) | same, plus the surplus bytes past a lowered count are deleted (`wal.zig:528-531`) |

### The refusal is not side-effect free on U18

Order of operations on a writable open:

1. `page_manager` opens the database file and takes the lock
   (`page_manager.zig:118-124`);
2. the **journal is recovered** (`page_manager.zig:164-177`) â€” a complete journal is
   applied and truncated to zero and synced (`journal.zig:199-204`);
3. only then is the WAL opened (`database.zig:1571`) and recovery run.

A corrupt WAL is detected at step 3, long after step 2 has already modified the
family. E-NEW-A measured it: on the `multi checksum rw` trial the `-journal`
member's modification time advanced by 6.458 s while its bytes stayed zero-length.
A byte comparison alone would have called this "unchanged"; only the modification
time shows it. This is exactly the distinction the draft contract draws in S-05
("preserve â€¦ modification time â€¦ A byte comparison alone does not prove absence of
transient writes").

**Implication for the contract:** a refusal must be produced by a path that has not
yet touched the family, or the refusal must be produced by an inspection that does
not write at all. On U18 the second option is already available (the overlay), so
the recommendation in D-09 keeps the refusal on the read-only path.

## 4. The ownership and authorisation model that follows

The engine's own locking already provides the primitive the draft contract asks for
(S-07, S-08): an OS advisory lock on the database file, exclusive for writers and
shared for readers, held for the lifetime of the handle (`page_manager.zig:118-124`,
`page_manager.zig:153-162`). What the engine does **not** provide:

1. **A capability that combines ownership, the view and the authorisation.** The
   draft contract wants one live, single-use native ownership object that produced
   the view and can later be consumed for authorisation (S-07). The C ABI exposes
   an open handle and a transaction; it does not expose a pinned snapshot identity
   (namespace, publication generation, family identity) that can be presented back.
2. **A pinned snapshot.** After the read-only open, the caller has rows; it does not
   have a statement of *which* state those rows came from, and it cannot prove that
   the family did not change underneath it between the inspection and the
   authorisation.
3. **A side-effect-free diagnostic on the writable path.** Checkpoint-only
   diagnostics are requested separately from authoritative inspection (S-04); the
   engine currently has no mode that reports checkpoint status without writing.

## 5. Assessment against the draft contract (S-04â€¦S-07)

| Draft | P15 | U18 | Comment |
|---|---|---|---|
| S-04 authoritative inspection returns a pinned logical snapshot including applicable committed WAL, or a typed inability | **Fails** â€” no WAL replay at all | **Partly** â€” the logical snapshot is right, the *pin* is missing | the pin must come from the wrapper's ownership object; it cannot come from the file family |
| S-05 preserve membership, length, content and mtime of every member before authorisation | Holds for read-only; a writable open rewrites by design | Holds for read-only; **fails on the refused writable path** (journal mtime) | mtime must be part of the evidence, not just the bytes |
| S-06 refusal, timeout, exception and disposal all release ownership without checkpoint or native write | Holds | Holds for the read-only path | disposal releases the OS lock (`page_manager.zig:153-162`) |
| S-07 authorisation consumes the same live single-use ownership object | **Fails** â€” no such object exists | **Fails** â€” same | this is a managed-surface change, not a native format change |

## 6. Required behaviours for any future LatticeDB persistence direction

| # | Requirement | Where it must live |
|---|---|---|
| R-1 | A read-only inspection that includes committed WAL and never writes the family | native (U18 already satisfies it; P15 does not) |
| R-2 | A refusal that is produced before any write, or by a path that never writes | native: do the journal/WAL repair work inside the overlay until the verdict is known |
| R-3 | A verdict that distinguishes "complete", "proved unacknowledged tail" and "damaged" | native: only the engine can classify the log; the wrapper must not parse the WAL (commission constraint) |
| R-4 | A pinned snapshot identity (family UUID, namespace, publication generation, boundary LSN) returned with the inspection | native (values) + managed (capability object) |
| R-5 | A single-use authorisation token derived from that ownership object | managed |
| R-6 | A checkpoint-only diagnostic that has no authority | native |
| R-7 | Preservation evidence including modification times, recorded by the consumer | managed |

R-3 is the load-bearing one: the wrapper is forbidden from parsing the WAL, so the
native engine must expose the verdict. That is an ABI question, taken up in D-10.
