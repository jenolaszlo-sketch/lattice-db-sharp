# D-QUAL-11 â€” Error-contract assessment

**Commission:** LATTICEDB-STORAGE-CONTRACT-QUAL-01 Â· **Deliverable:** D-QUAL-11
**Basis:** Q07 results, INV-01 O-6, O-8, SC-020..022.

## 1. Tri-state commit outcomes (O-6)

| Outcome | Contract definition | Model behavior |
|---|---|---|
| **DURABLE_SUCCESS** | Both barriers (WAL fsync + evidence fsync) completed; recovery MUST preserve | Not directly modeled â€” model shows boundary advanced iff evidence fsync completed |
| **KNOWN_FAILURE** | Failure before evidence write; transaction MUST NOT appear | Crash at step 1â€“3 â†’ boundary not advanced â†’ correct |
| **UNKNOWN** | Failure after possible evidence write, outcome unknown; writer poisoned; query-by-token on fresh inspection | Crash at step 4â€“8 where evidence fsync outcome unknown â†’ linearization ambiguity (CE-Q2-1) |

## 2. Linearization ambiguity (CE-Q2-1)

The critical issue: **steps 6 and 8 have identical durable state**. If crash after
step 6 (evidence fsync) but before step 8 (return to caller), the durable
state has the new boundary, but the caller never received DURABLE_SUCCESS.
Recovery returns COMPLETE with the new boundary.

**This means:** a transaction can be recovered (appear in history) without ever
being acknowledged. The tri-state contract is **not faithfully implementable**
with the current barrier sequence.

## 3. Consumer distinguishability (O-8)

The model produces three independent verdicts:
- `readable`: family can be parsed (always true in model if headers valid)
- `consistent`: all frames `[0,B]` pass validation
- `complete`: boundary established from two-domain evidence

These are correctly separated in the model. A successful open (`COMPLETE`)
reports all three. The consumer can distinguish:
- Readable but inconsistent â†’ REFUSED `-20` (damage in `[0,B]`)
- Readable but unknown boundary â†’ REFUSED `-21` (domain disagreement)
- Readable, consistent, complete â†’ COMPLETE

## 4. Error code coverage

| Code | Meaning | Model produces? | Notes |
|---|---|---|---|
| `-20 DAMAGED` | Frame in `[0,B]` failed integrity | Yes | CRC, missing frame, size |
| `-21 UNKNOWN_BOUNDARY` | Domains disagree / evidence unreadable / gen mismatch | Yes | All cases |
| `-22 INVALID_RECORD` | Unknown record type | Yes | Frame discriminant validation |
| `-23 FOREIGN_MEMBER` | UUID mismatch | Not modeled | Design requirement |
| `-24 UNSUPPORTED_VERSION` | Format version outside admitted set | Not modeled | Design requirement |
| `-25 UNKNOWN_COMMIT` | Query about commit with UNKNOWN outcome | Not modeled | Requires query-by-token API |

## 5. UNKNOWN retry behavior

After UNKNOWN, writer poisoned. On reopen, fresh inspection runs `Recovery`:
- If evidence was durable: boundary includes txn â†’ COMPLETE
- If evidence was not durable: boundary excludes txn â†’ COMPLETE without it

The caller learns the true outcome. **No duplication or contradiction** â€” the
boundary is a pure function of durable state, which is deterministic.

## 6. Assessment

| Aspect | Status |
|---|---|
| Tri-state semantics | **AMBIGUOUS** (CE-Q2-1: linearization point not durable) |
| Verdict separation | PASS |
| Error code coverage | PASS (modeled codes); DESIGN REQUIREMENT for -23/-24/-25 |
| UNKNOWN retry | PASS (model deterministic) |
| Consumer distinguishability | PASS |

**Required refinement:** The linearization point for DURABLE_SUCCESS must be
made durable (e.g., evidence record includes `acknowledged: Bool` flag, or step
8 is part of durable state). Without this, O-6 cannot be satisfied.