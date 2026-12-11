# D-07 â€” Comparative engine assessment

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-07
**Verification status.** Everything in this document is **documentation-level**: the
published format specifications and well-known implementation behaviour of the
reference engines. No reference engine was built, run or fault-injected in this
commission, and no claim here is backed by a receipt of this commission. Where a
statement depends on an implementation detail rather than a published format rule,
it is marked *(implementation)*.

The purpose is not to select a replacement engine but to answer one question per
reference design: **how does it avoid, or fail to avoid, the silent-loss class this
commission characterised?**

## 1. The question each design answers differently

> After an acknowledged commit, the bytes that carried it are altered. How does the
> engine distinguish "this was never acknowledged" from "this was acknowledged and
> then damaged"?

| Design | Mechanism | Newest-durable proof | Mid-log damage | Newest-frame damage | Count authority | Atomic switch |
|---|---|---|---|---|---|---|
| **LatticeDB P15** | frame count in the header; per-frame CRC32C over data | **none** | refused (patched) | **silently trimmed** | authoritative for the scan; not protected against lowering | none |
| **LatticeDB U18** | per-frame CRC32C over header+data; `synced_frames` lower bound | **lower bound only** (excludes the carrying frame) | refused | **silently trimmed** | advisory; surplus bytes deleted | none |
| **SQLite (WAL)** | WAL header with two random salts and a checksum over the header; per-frame salt + **cumulative** checksum chain; WAL-index holds the last valid frame | via the WAL-index and the commit frame of the last transaction | **detected** (chain mismatch) | tail frames beyond the valid commit are ignored; a *damaged* tail is indistinguishable from an absent one at the media level | header frame count is protected by the header checksum | WAL reset by rewriting the header with new salts; the old WAL is left in place |
| **PostgreSQL** | per-record CRC in the WAL; LSN per page; **separate control file** holds the checkpoint's redo pointer and is fsynced independently | **yes** â€” the control file is the evidence unit | detected (record CRC / page LSN) | WAL beyond the redo pointer is treated as unreplayed; a missing tail is not distinguished from a damaged tail | control file, not the WAL header | checkpoint + WAL segment recycling, driven by the control file |
| **LMDB** | single file, copy-on-write B+tree, **two meta pages** with checksums and a monotonic transaction id; per-page checksums | meta page txnid | detected (page checksum) | n/a â€” the file is one atomic image | meta pages | **yes** â€” the reader takes the valid meta page with the higher txnid |
| **RocksDB** | per-record CRC in the WAL; sequence numbers; WAL recycling | sequence numbers bound the replay | detected (CRC) | a damaged tail truncates the replay at the first bad record | manifest | manifest-driven rotation |
| **LiteFS** | replicates a SQLite database and its WAL to a litestream | inherited from SQLite | inherited | inherited | inherited | inherited |
| **DUAL (prior design `42f3eb7`)** | two WAL slots, WAL v4 | slot copy | â€” | â€” | â€” | two slots, **one physical 4 KiB unit** |
| **FULL (prior alternative)** | full-image protocol with two receipt units and three barriers per transaction | receipt units | â€” | â€” | â€” | model-passed, disproportionate cost |

## 2. What each design contributes to LatticeDB

### SQLite â€” a checksum *chain* and a protected count

Two properties are directly transferable and are absent from both LatticeDB
revisions:

1. **Cumulative frame checksums.** Each frame's checksum includes the previous
   frame's checksum, so removing, duplicating or reordering a frame in the middle
   invalidates every frame after it. LatticeDB P15 checks `frame_number` only
   inside the patched open path (`patch lines 47-49`), and U18 does not check it at
   all â€” which is why U18 inherits the prior SC-009/U-1 result.
2. **The header's own checksum covers the fields that steer recovery.** LatticeDB
   also protects `frame_count` with a header CRC32C (`wal.zig:4092`), so a *torn*
   count is detectable â€” and both revisions act on it: P15 patched refuses
   (`WalError.ChecksumMismatch`), U18 recomputes the count from the file length
   (`wal.zig:510-519`). The gap is not the checksum; it is that a **valid**
   recomputed count (the `count` case) is indistinguishable from a correct one.

SQLite does **not** solve the media-loss class either: a WAL whose tail is missing
is simply a shorter WAL. That is a documented limitation of every log-based engine
in this table, and it is the reason the contract of D-03 is stated as
"complete history **or** typed refusal", not "complete history".

### PostgreSQL â€” the separate evidence unit

PostgreSQL is the closest existing answer to the problem this commission
characterised: the checkpoint's redo pointer is written to a **separate control
file** and fsynced, independently of the WAL bytes, and recovery starts from the
control file's pointer. That is exactly property **N-1** of D-03 Â§5: the durable
fact lives in a unit that is not the unit that carries the payload.

Cost: an extra fsynced file, an extra control-file format, and the invariant that
the control file and the WAL agree â€” which is a new consistency obligation, not a
free lunch. But it converts "the newest frame is missing" from *silent* to
*detectable*, because the control file's pointer names a position that the WAL must
contain.

### LMDB â€” an atomic switch and a monotonic identity

LMDB's two meta pages, each with a checksum and a monotonic transaction id, give
an **atomic** switch between two complete states of the file, and the reader picks
the valid meta page with the higher id. This is the pattern the rejected LatticeDB
dual-slot design was reaching for. The prior qualification (SC-015) found that the
design as drawn put both slots in **one physical 4 KiB unit**, so a single sector
loss destroyed both â€” 21 of 59 supported combinations silently lost. LMDB's own
mitigation is structural: the two meta pages are at different offsets in a file
that is written by copy-on-write, so a torn write cannot damage a page that was
not being written.

The transferable lesson is not "use two slots" but "**the switch must be a single
atomic write to a unit that is not shared with the thing it switches over**".

### RocksDB / LiteFS â€” the mainstream default

RocksDB's WAL (per-record CRC + sequence numbers) gives mid-log detection and a
clear replay boundary, but its durability boundary is expressed by the *manifest*,
not by a per-commit evidence unit; the same newest-tail ambiguity exists. LiteFS
inherits SQLite's properties and adds replication, not a new durability argument.
Neither resolves the class characterised in D-03.

### The two prior LatticeDB designs

* **DUAL** (dual-slot WAL v4): disqualified by independent qualification
  (SC-015). The failure was physical: both slots in one 4 KiB unit. It is retained
  as comparison evidence and is **not** re-proposed here.
* **FULL** (full-image reference protocol): model-passed with zero supported losses
  (SC-016) but writes approximately the whole image plus two receipt units and
  requires three barriers per changed transaction â€” a 1 KiB update in a 1 GiB
  database writes about 1 GiB (SC-018). Also unqualified as production (SC-019).

## 3. Synthesis: the three properties a LatticeDB fix needs

| Property | Held by | Missing in LatticeDB |
|---|---|---|
| **P-a** Evidence of the newest durable boundary lives in a unit separate from the payload | PostgreSQL (control file), LMDB (meta page) | **both revisions** |
| **P-b** The evidence is monotonic and never overwritten in place, so it cannot be edited downwards | PostgreSQL (checkpoint pointer advances), LMDB (txnid advances) | **both revisions** â€” a recomputed lower count is accepted and acted upon |
| **P-c** The switch between two complete states is one atomic write to a unit not shared with the other state | LMDB | **both revisions** â€” the log is retired by in-place truncation |

All three are cheap to state and expensive to retrofit. They are the reason the
recommended direction in D-09 is *upstream-native and format-level* rather than a
wrapper-side measure: a wrapper cannot create any of the three without parsing and
rewriting the log, which the commission constraints forbid and which would not be
trustworthy anyway.

## 4. Comparative cost and risk (documentation-level)

| Option | New persistent artefacts | Extra barriers per commit | Engine work | Consumer-visible change |
|---|---|---|---|---|
| Commit-evidence unit (N-1/N-2) | one small file or region | one extra fsync at commit | moderate â€” new record type, new header fields, new recovery rule | none, if the verdict is surfaced through the existing error codes |
| Generation + atomic switch (N-3/N-4) | generation field, possibly a second slot | none extra at commit | high â€” retirement becomes a switch, recovery must handle two generations | format version bump |
| Full-image protocol (prior FULL) | receipt units | three per transaction | very high | substantial |
| Replace the engine | whole engine | n/a | very high â€” new ABI, new query path, new packaging | total |
