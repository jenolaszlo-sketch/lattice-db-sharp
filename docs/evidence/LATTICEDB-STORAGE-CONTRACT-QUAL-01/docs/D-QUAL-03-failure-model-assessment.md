# D-QUAL-03 â€” Failure-model assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-03
**Basis:** INV-01 D-03 (F-A..F-H), D-14 Â§2 (FC-1..FC-4), D-15 Â§2, D-QUAL-02.

## 1. Fault classes (owner-mandated, kept distinct)

| Class | INV-01 F-classes | Definition | Boundary with ALT-2 |
|---|---|---|---|
| **FC-1 Crash consistency** | F-A (barrier completed), F-B (barrier lost), F-C (no barrier) | Process/OS/machine stops at arbitrary instruction; media keeps bytes | ALT-2 claims: ack after both barriers â†’ prefix preserved under E1â€“E3. Barrierless ack â†’ no claim. |
| **FC-2 Accidental corruption** | F-D (byte-level alteration after ack) | Bytes damaged without coordinated history change: bit rot, media fault, torn block | ALT-2 claims: damage inside `[0,B]` â†’ typed refusal; beyond B â†’ ignorable. Two-domain evidence survives single-member loss. |
| **FC-3 Partial external modification** | F-D (backup/restore omitting sidecar, truncated copy) | Legitimate external action alters part of family | ALT-2 claims: missing WAL or evidence â†’ domain disagreement â†’ refusal `-21`; never shorter-as-success. |
| **FC-4 Adversarial rollback** | F-E (coordinated whole-family rollback) | Coordinated internally-consistent replacement by earlier state | **Explicitly excluded** (X1). No detection claim without external anchor. |

INV-01 F-F (concurrency) settled by advisory lock (E5). F-G (version change) â†’ typed refusal `-24`. F-H (malformed content) â†’ typed refusal `-22` (AR-09 fixed).

## 2. Independence claims vs evidence (Q04 scope)

CONTRACT-01 A1 claims "two independently checksummed units" provide failure-domain
independence. This commission must determine precisely what independence is
actually provided:

| Independence dimension | Claimed | Evidence required |
|---|---|---|
| **Logical corruption** | Evidence file CRC independent of WAL frame CRCs | Trivial: separate CRC32C per file. Does not protect against correlated bit flips. |
| **Filesystem persistence ordering** | WAL fsync â†’ evidence fsync ordering preserved | Requires E2/E3; not guaranteed by separate files alone (both on same volume). |
| **Physical storage independence** | Separate files = separate failure domains | **False on same volume/device.** Same device fault affects both files. Same sector corruption can hit both. |
| **Correlated device failure** | Not addressed | Whole-device loss destroys both domains simultaneously â†’ FC-4-class outcome. |
| **Whole-family rollback** | Not claimed (X1) | Correctly excluded. |

**Assessment:** Two separate files on the same filesystem/device provide **logical
corruption independence** (separate CRCs) and **persistence ordering** (if
barriers respected), but **not physical storage independence**. The failure
domain for FC-2/FC-3 is "single-file corruption/loss", not "independent device
failure". This is sufficient for the stated FC-2/FC-3 model but must be stated
precisely â€” not presented as physical independence.

## 3. What "completeness" means in this model

Per INV-01 D-03 Â§2 and D-QUAL-02: completeness is established **only** by a
recorded, monotonic, cross-domain boundary fact â€” a fact whose content names the
acknowledged prefix, whose chain is monotonic, and whose survival does not
depend on the payload unit. Checksums, lengths, timestamps, and internally
consistent metadata alone never establish completeness.

ALT-2's evidence record `{generation, frame_number, lsn, txn_id, prev_digest}`
with monotonic `prev_digest` chain across generations is the proposed boundary
fact. Its survival does not depend on the WAL frame it names (separate file).
This satisfies the INV-01 requirement **if** the evidence record is durable
before the acknowledgement (A2, A3).

## 4. Guarantee classification (from INV-01 D-03 Â§4, D-QUAL-02)

| Class | Guarantees | Basis |
|---|---|---|
| **Unconditional** (no barrier assumption) | INV-1 (R1 under FC-2/FC-3): complete history or typed refusal; INV-2: scan bound = B; INV-3: damage in `[0,B]` â†’ refusal; INV-4: evidence chain monotonic; INV-5: refusal before mutation; error taxonomy; verdict separation | Boundary evidence + verdict rules; hold at byte level |
| **Environmental** (E1â€“E3) | DURABLE_SUCCESS durability under FC-1; atomic generation switch; journal-protected data images | Barrier ordering + two-domain evidence; requires device qualification (never run, D8) |
| **Explicit non-guarantees** | FC-4 rollback detection; arbitrary byte restoration; total device loss; unkeyed CRC adversaries; lock bypassers | Stated as X1..X6 |

## 5. Admitted damage traces (INV-01 E-NEW-A receipts)

The E-NEW-A traces are the canonical FC-2/FC-3 traces and must be satisfied by
any qualified design:

| Trace | Operation | Expected under R1 |
|---|---|---|
| `intact` | none | complete history |
| `half` | final frame cut mid-frame | if frame > B: complete; if frame â‰¤ B: refusal `-20` |
| `frame` | final frame removed at boundary | if frame â‰¤ B: refusal `-20` (missing boundary frame); if frame > B: complete |
| `count` | header count lowered, CRC recomputed | complete (count advisory; scan to B) |
| `absent` | WAL file removed | refusal `-21` (domain disagreement) |
| `checksum` | bit flip in frame 0 record type | refusal `-20` (if â‰¤ B) or `-22` (unknown type); never silent |

Additional traces defined by this commission for the new artefacts:
- Evidence file half/torn/absent/generation-mismatch
- Both domains present but mutually stale
- Evidence truncation followed by subsequent commits