# D-07 â€” Normative storage contract

**Commission:** LATTICEDB-STORAGE-CONTRACT-01 Â· **Deliverable:** D-07
**Conventions:** MUST / MUST NOT = absolute within the model; SHOULD = strong
default with stated exception; MAY = optional. Normative and
implementation-independent. Sources per D-02.

## 1. Storage entities

- A **store** is a UUID-bound family {data file `P`, WAL `P-wal`, evidence
  `P-wal.evidence` (v4), journal `P-journal`} (D-06 Â§1). All members MUST carry
  the store UUID; a member whose UUID differs MUST be rejected as foreign.
- A **generation** g is one incarnation of the WAL; the current generation is
  the header's `generation` field, cross-checked with the newest valid evidence
  record.
- A **transaction** has an application-visible receipt only at commit (D-09).
- A **committed boundary** B is the newest valid evidence record with
  `generation == header.generation`; B names {lsn, frame_number, txn_id}.

## 2. Transaction lifecycle

`RECEIVED â†’ STAGED â†’ COMMITTED(log) â†’ EVIDENCED(boundary) â†’ ACKNOWLEDGED â†’
CHECKPOINTED`. A transaction is *acknowledged* exactly when the engine returns
DURABLE_SUCCESS (D-09 Â§2). *Committed* (in the log) is not *acknowledged*.

## 3. Storage state machine (summary; full table in D-08)

`CLOSED â†’ OPENING(validate) â†’ {INSPECTING(read-only) | RECOVERING(writable)
| REFUSED} â†’ OPEN_READONLY | OPEN_WRITABLE â†’ CLOSING â†’ CLOSED`.
Legal transitions only (D-08 Â§2). `REFUSED` is terminal for that open and MUST
leave the family byte-identical (O-3).

## 4. Committed-boundary determination (O-1)

- The engine MUST determine B solely from the two-domain evidence: the newest
  valid evidence record in `P-wal.evidence` whose generation matches the WAL
  header (D-06 Â§3).
- The engine MUST NOT determine the scan bound from the declared `frame_count`,
  file length, mtime, or tail shape (AR-02/AR-03/CE-1/CE-5).
- If the two domains disagree (evidence missing while WAL present, generation
  mismatch, evidence header invalid), the boundary is **unknown** â†’ typed
  refusal per Â§8; the engine MUST NOT guess a shorter boundary.
- Checksums, lengths, timestamps and internally consistent metadata MUST NOT be
  used alone to establish historical completeness (D-03 Â§2).

## 5. Persistence ordering (summary; full sequence in D-09)

For each commit: append frame â†’ fsync WAL â†’ append evidence record â†’ fsync
evidence file â†’ then and only then return DURABLE_SUCCESS. Evidence MUST be
written after the frame it names. Two fsyncs per acknowledged commit.

## 6. Acknowledgement semantics (O-6)

Commit returns exactly one of: **DURABLE_SUCCESS** (both barriers completed;
recovery MUST preserve the transaction), **KNOWN_FAILURE** (no boundary
advanced; the transaction MUST NOT appear), **UNKNOWN** (barrier outcome
unknown after a possible evidence write; the writer is poisoned until a fresh
authoritative inspection; the outcome MUST be reported as unknown, never as
rolled back â€” SC-020â€¦SC-022). The engine MUST NOT infer rollback from a crash.

## 7. Safety invariants

- **INV-1 (R1):** after any DURABLE_SUCCESS, recovery under FC-1â€¦FC-3 MUST
  either return every acknowledged transaction (in order, each exactly once)
  or refuse with a typed error. Silent omission is a contract violation even if
  the store remains structurally readable.
- **INV-2:** the scan bound is always B's `frame_number`; frames beyond B are
  never acknowledged and MAY be ignored or reported; they MUST NOT be deleted
  silently (AR-03).
- **INV-3:** any frame in `[0, B]` that fails validation â‡’ typed refusal
  (Damaged); damage above B is ignorable.
- **INV-4:** the evidence chain is monotonic: `prev_digest` links records; a
  gap or regression â‡’ refusal.
- **INV-5:** no persistent mutation of any family member before the verdict
  (O-3): no byte, membership, mtime, or DB-managed metadata change; byte
  comparison alone is insufficient evidence of non-mutation (S-05).

## 8. Error taxonomy (typed, never a crash â€” AR-09/SC-003)

| Code | Meaning | Recovery action |
|---|---|---|
| `-20 DAMAGED` | a member in `[0, B]` failed integrity | refuse; do not repair in place |
| `-21 UNKNOWN_BOUNDARY` | domains disagree / evidence unreadable / generation mismatch | refuse; completeness cannot be established |
| `-22 INVALID_RECORD` | unknown record type or malformed frame | refuse |
| `-23 FOREIGN_MEMBER` | UUID mismatch | refuse |
| `-24 UNSUPPORTED_VERSION` | format version outside admitted set (D-11) | refuse with legacy guidance |
| `-25 UNKNOWN_COMMIT` | caller asks about a commit whose barrier outcome was unknown | report unknown; poison writer until fresh inspection |

Every error above is returned by the API; the process MUST NOT terminate on
storage-content faults.

## 9. Verdict model (O-8): readability â‰  consistency â‰  completeness

An open/inspection reports three independent verdicts:

1. **readable**: the family can be parsed (structural);
2. **consistent**: all members in `[0, B]` pass integrity (INV-3);
3. **complete**: B was established from two-domain evidence and covers every
   acknowledged transaction.

A successful open MUST report all three explicitly and MUST NOT let (1)+(2)
imply (3) (H1-P1: "open succeeded" never certifies historical completeness).

## 10. Admission and concurrency (S-09, O-4)

- Read-only admission: shared lock, non-mutating overlay (D-06 Â§5); read-only
  is an inspection with a verdict, not an audit shortcut (SC-002).
- Writable admission: exclusive lock, only after a validated verdict and
  explicit authorization consuming the live inspection ownership (S-07).
- One writer; any number of readers with tracked lifetimes; promotion to writer
  is exclusive. Lock bypass is outside the supported model (E5).

## 11. Guarantee classification and non-guarantees

- **Unconditional (within model):** INV-1â€¦INV-5, Â§8 taxonomy, Â§9 verdict
  separation, refusal-before-mutation â€” these hold at byte level with no
  barrier assumption.
- **Environmental (E1â€“E3, D-03 Â§3):** durability of DURABLE_SUCCESS under
  FC-1 power loss; atomic generation switch. These require device-level
  qualification (Q-DEV, D-13) which has never been run (SC-014) â€” until then,
  power-loss claims stay limited exactly as SC-014 limits them today.
- **Explicit non-guarantees:** FC-4 whole-family rollback detection (needs
  independently trusted external evidence â€” SC-017, CE-9); restoration of
  arbitrarily deleted bytes; total device/volume loss; adversaries with write
  access to all members (CRC32C is unkeyed); non-cooperating lock bypassers.

## 12. Wording rules (SC-005)

The contract and any API message MUST NOT use "durable" for anything short of
both barriers completed; "recovered" MUST be accompanied by the completeness
verdict; "rolled back" MUST NOT be asserted without a proof of non-commit.
