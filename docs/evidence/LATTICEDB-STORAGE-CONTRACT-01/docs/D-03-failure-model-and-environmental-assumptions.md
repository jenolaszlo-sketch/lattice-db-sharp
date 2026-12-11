# D-03 â€” Storage failure model and environmental assumptions

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-03
**Basis:** INV-01 D-03 (failure classes F-Aâ€¦F-H, contract C-BASELINE / C-INTEGRITY),
owner decision record D-15 Â§2 (FC-1â€¦FC-4), FINDINGS-REGISTER (SC-014, SC-017),
commission text Â§3.

## 1. Failure model

The model has **four fault classes** (owner-mandated, kept distinct) and **two
actors**: the *system* (process, OS, device, media) and *external agents*
(backups, restores, copies, adversaries).

| Class | Definition | Example traces |
|---|---|---|
| **FC-1 Crash consistency** | process, OS or machine stops at an arbitrary instruction; media keeps its bytes | process kill, OS panic, VM pause+kill, power loss **without** device write-cache loss |
| **FC-2 Accidental corruption** | bytes damaged without a coordinated change of the family's history | bit rot, media fault, partial sector write, torn block write |
| **FC-3 Partial external modification** | a legitimate external action alters part of the family | backup/restore that omits `<path>-wal`; restore of only `<path>`; truncated copy; single-member replacement by an older copy |
| **FC-4 Adversarial rollback** | coordinated, internally consistent replacement of the whole family by an earlier state | attacker or operator restores every member from an older snapshot |

Mapping to INV-01's F-classes: F-Aâ€¦F-C âŠ‚ FC-1 (barriers decide), F-D âŠ‚ FC-2+FC-3
(byte-level alteration after acknowledgement â€” exactly what E-NEW-A exercised:
`half`, `frame`, `count`, `absent`, `checksum`), F-E = FC-4, F-F concurrency (settled
by the lock), F-G version change (typed refusal), F-H malformed content (must be a
typed refusal, not a crash â€” AR-09/SC-003).

**Contract boundary.** FC-1 is a *durability* fault (barrier discipline decides what
survives). FC-2/FC-3 are *integrity* faults (verification decides whether the
engine can trust what it reads). FC-4 is *outside* the engine's authority.

## 2. What may NOT be used as evidence of completeness

Per the commission text: filesystem timestamps, file lengths, checksums and
internally consistent metadata **alone** never establish historical completeness.

- A checksum proves *integrity* of a unit, not *durability* or *acknowledgement*
  (INV-01 D-09 Â§2: a durable frame and a never-synced frame have the same shape).
- A file length or declared count is recomputable and can be lowered with a valid
  checksum (AR-03, the `count` case).
- mtimes are excluded from correctness decisions (and are evidence of *writes*,
  not of history â€” S-05 uses them only to prove absence of writes).
- Internal consistency of a rolled-back family is exactly what makes FC-4
  undetectable (SC-017).

Completeness is established **only** by a recorded, monotonic, cross-domain
boundary fact (D-06 Â§3) â€” a fact whose *content* names the acknowledged prefix,
whose *chain* is monotonic, and whose *survival* does not depend on the unit that
carries the payload.

## 3. Environmental assumptions (the contract is conditional on these)

| Id | Assumption | If violated |
|---|---|---|
| **E1** | `fsync`/file-sync persists flushed bytes to non-volatile storage and returns only after that is true (or reports failure) | Durability claims under FC-1 power loss fail; the contract degrades to "no promise without barrier" â€” never to silent loss |
| **E2** | File-creation, rename and unlink are atomic with respect to crash, and durable after the containing directory is fsynced | Generation-switch cleanup may leave stale files; recovery must tolerate stale, generation-mismatched files (it does â€” D-10 Â§3); a lost rename may leave two candidate generations â†’ tie rule refuses |
| **E3** | The device does not reorder writes across an fsync barrier | Same degradation as E1 |
| **E4** | Writes of one 4096-byte block may tear, but are never silently corrupted; CRC32C detects FC-2 damage with the stated (astronomical) false-negative probability | Undetected corruption is outside the model; it is FC-4-class adversarial, not accidental |
| **E5** | All cooperating writers respect the advisory file lock (single writer, shared readers) | A non-cooperating writer is outside the supported model (adversarial); the lock is a cooperation protocol, not a security boundary |
| **E6** | The family resides on one storage volume; "domains" in D-06 are *file-level* failure domains (separate files), not separate devices | Device-level loss is outside the model (see Â§4) |
| **E7** | Clocks and mtimes are never consulted for correctness | n/a (by construction) |

**Never assumed:** that a backup includes every family member; that a restore is
complete; that the newest-looking file is the newest; that a valid checksum implies
an acknowledged transaction.

## 4. Guarantee classification

| Class | Guarantees | Basis |
|---|---|---|
| **Unconditional** (within the model, independent of E1â€“E3) | No acknowledged transaction is silently lost under FC-2/FC-3: recovery returns the complete acknowledged history or a typed refusal (R1). Refusal precedes any persistent mutation (O-3). Tri-state commit outcomes (O-6). Read-only inspection never mutates (O-4). Readability and completeness are reported separately (O-8). | Boundary evidence + verdict rules (D-06, D-10); these hold at byte level without any barrier assumption |
| **Environmental** (require E1â€“E3) | After a DURABLE_SUCCESS acknowledgement, recovery under FC-1 (incl. power loss) returns at least the acknowledged prefix. Atomic generation switch at checkpoint. Journal-protected data-file images. | Barrier ordering (D-09); device qualification Q-DEV (D-13) â€” never yet run (SC-014) |
| **Outside the supported model (explicit non-guarantees)** | Detection of arbitrary whole-family rollback (FC-4) â€” requires independently trusted external evidence (SC-017); restoration of arbitrarily deleted bytes (needs redundancy); total device/volume loss; adversaries with write access to all members (CRC32C is unkeyed); non-cooperating lock bypassers; physical destruction | Stated as non-guarantees in D-07 Â§11, D-14 |

## 5. Failure traces used throughout this commission

The E-NEW-A damage cases (admitted receipts `experiments/e-new-a-results.json`)
are the canonical FC-2/FC-3 traces and are reused verbatim in D-05/D-10/D-13:

| Trace | Operation on the family |
|---|---|
| `intact` | none |
| `half` | final frame cut to half its length |
| `frame` | final frame removed at a boundary |
| `count` | header frame_count lowered, header CRC recomputed (valid checksum) |
| `absent` | WAL file removed |
| `checksum` | one bit flipped in frame 0's record-type byte |

Plus new traces defined by this contract for the new artefacts (D-13): header-slot
tear, boundary disagreement across domains, stale generation file, journal damage.
