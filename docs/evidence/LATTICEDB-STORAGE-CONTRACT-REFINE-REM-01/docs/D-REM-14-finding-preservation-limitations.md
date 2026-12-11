# D-REM-14 â€” Finding preservation and limitation register

**Commission:** LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01 Â· **Deliverable:** D-REM-14
**Principle:** No finding closed by this commission. All preserved without redefinition.

## 1. Preserved findings from INV-01

| Finding | Original source | Status | Notes |
|---|---|---|---|
| AR-01 | INV-01 D-14 Â§3 | PRESERVED | Silent loss after post-ack alteration |
| AR-02 | INV-01 D-14 Â§3 | PRESERVED | No positive newest-durable proof |
| AR-03 | INV-01 D-14 Â§3 | PRESERVED | Count lowered hides frames; U18 deletes surplus |
| AR-04 | INV-01 D-14 Â§3 | PRESERVED | History-dependent refusal (1-frame vs multi-frame) |
| AR-05 | INV-01 D-14 Â§3 | PRESERVED | Refused rw open mutates -journal mtime |
| AR-06 | INV-01 D-14 Â§3 | PRESERVED | Read-only semantics differ across revisions |
| AR-07 | INV-01 D-14 Â§3 | PRESERVED | P15 swallows redo failures |
| AR-08 | INV-01 D-14 Â§3 | PRESERVED | P15 data file can tear mid-flush |
| AR-09 | INV-01 D-14 Â§3 | PRESERVED | Unknown record type kills process |
| AR-10 | INV-01 D-14 Â§3 | PRESERVED | In-place log retirement, no atomic switch |
| AR-11 | INV-01 D-14 Â§3 | PRESERVED | Writable open destroys damage evidence |
| AR-12 | INV-01 D-14 Â§3 | PRESERVED | (Reserved) |

| SC-001..SC-026 | LatticeDBSharp FINDINGS-REGISTER | PRESERVED | All sealed |
| F-S64W-01 | INV-01 D-13/D-15 | OPEN | Definition not invented; refusal-before-mutation invariant preserved |
| R1-04 | INV-01 D-13/D-15 | OPEN | |
| H1 | INV-01 D-13/D-15 | OPEN | |

## 2. Preserved qualifications from prior commissions

| Qualification | Source | Status |
|---|---|---|
| Q-1: FC-4 not addressed | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-2: Power-loss environmental (E1â€“E3) | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-3: Legacy v3 cannot be certified | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-4: +1 fsync per commit | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-5: CRC32C unkeyed | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-6: Lock is cooperation protocol | CONTRACT-01, QUAL-01 | PRESERVED |
| Q-7: E-CTR-01 design-stage only | CONTRACT-01 | PRESERVED |
| Q-QUAL-1..8 | QUAL-01 D-14 | PRESERVED |
| Q-REF-1..6 | REFINE-01 D-14 | PRESERVED |

## 3. New limitations from this commission

| Limitation | Source | Status |
|---|---|---|
| Test harness shallow copy bug | D-REM-11 | DOCUMENTED (not design defect) |
| In-place ack flag update atomicity | D-REM-06 Â§7 | SPECIFICATION DEFECT |
| B3 directory fsync scope | D-REM-06 Â§7 | SPECIFICATION DEFECT |
| Batch acknowledgement indivisibility | D-REM-06 Â§7 | SPECIFICATION DEFECT |
| Query-by-token API | D-REM-06 Â§7 | NOT SPECIFIED |
| Checkpoint reader tracking | D-REM-07 Â§11 | NOT SPECIFIED |
| Atomic publication on Windows | D-REM-07 Â§11 | NOT SPECIFIED |
| Multiple LEGACY_BOUNDARY prevention | D-REM-08 Â§6 | NOT SPECIFIED |
| Legacy frame validation during migration | D-REM-08 Â§6 | NOT SPECIFIED |

## 4. Closure criteria

No finding may be closed by this commission. Closure requires:
- Independent qualification evidence (D-REM-15 oracles Q-R1..Q-C1)
- Implementation demonstrating the property
- Independent review

This commission produces design-stage analysis and executable specification with
test harness bugs â€” not closure evidence.