# D-F03 Â· The two histories at the B2 image

**Result.** An intact kill and an acknowledged transaction followed by one legitimate member restore present the same evidence to a recovery procedure. Under the rejected D-REM-12 protocol, the two histories have disjoint permissible terminal outcomes.

Use the first transaction T on an otherwise unchanged UUID-bound family. In history A, persist the complete WAL frame, return from B1, persist the provisional evidence record and header, return from B2, then kill the process. In history B, follow the same prefix and retain the evidence member at B2. Write the confirmed flag and valid new record CRC, complete B3, return success and let the caller observe it. Kill the process and restore only the retained B2 evidence member before opening the store. A save is a read of an existing legitimate image. Recovery does not consult the backup or the caller ledger. Restoring immediately before the kill yields the same recovery view.

| Recovery-visible member | History A | History B |
|---|---|---|
| Data file and journal | Initial images | Same initial images |
| WAL | Valid T, same UUID, generation and frame count | Identical WAL |
| Evidence | Count 1, same generation, valid provisional T and CRC | Exact saved B2 member |

The equality follows by substitution of one saved byte string for the only member changed after B2. It holds for arbitrary deterministic serialization of those members. E-F01 independently constructs both paths, enumerates cut histories and records the two synthetic member encodings in `core.json/decisive`. The real byte-level witness in QUAL-02 is historical corroboration. B3 return, success return, delivery and the caller's observations are unavailable from these images. Neither identical content nor its hash provides a trusted freshness bound.

| Recovery action at this common image | A, intact ordinary kill | B, observed success and FC-3 restore |
|---|---|---|
| Include T as certified | Contradicts D-REM-12 Â§3 and INV-10. No confirmed record exists. | Would preserve R1 and S-02, but violates the sole-source predicate when applied to the observed provisional image. |
| Certify the empty prefix | Required by the intact progress condition together with Â§3 and INV-10. | Violates R1, INV-1, S-02 and O-2. |
| Typed refusal, no persistent change | Violates intact-kill progress in the closing paragraph of INV-01 STORAGE-CORRECTNESS-CONTRACT. | Permitted by INV-1/O-2 as the damage response. |
| Return uncertainty/incompleteness | Fails the intact recovery-success condition. | A typed terminal inability can count as refusal. An ordinary shorter successful open cannot discharge R1. A token-level UNKNOWN describes a caller outcome, not store completeness. |
| Ask for external evidence | Introduces an unavailable dependency and cannot finish the mandatory intact recovery from this view. | Could help if a trusted, sufficiently fresh authority answers. The current sole-source predicate provides none. |

Let V be the complete recovery view and P(h) the set of permitted actions. A recovery function can meet its specification only if every equivalence class of histories sharing V has a nonempty intersection of P(h). Under one *necessary*, deliberately generous relaxation for this proof, give B the choices include or refuse. A requires empty. The intersection stays empty even after giving B the extra option. Typed incomplete responses are already represented by refusal where applicable in the executable oracle. The unavailable external-evidence request is not a terminal action. Randomizing the answer cannot provide an unconditional guarantee on a class with no common answer.

**Scope and necessity.** The conflict needs (i) identical inputs, (ii) an intact obligation to complete and exclude the provisional T, and (iii) a damaged-history obligation to include observed T or refuse. Removing the intact exclusion permits inclusion for both at the level of these necessary constraints. Removing intact progress admits refusal for both. Removing acknowledged-history protection admits empty for both. Removing indistinguishability permits different answers. These are minimal for this witness, not a basis for a universal impossibility claim. In particular S-02 explicitly permits a proper issued transaction with an interrupted reply. The flag exclusion is specific to the candidate.

For a separate class of protocols, every exact *historical durable decision* that takes effect on one independently restorable member has a pivotal update. A cut immediately before that update and a cut just after it followed by restoration of that member can agree on all locally visible bytes. If pre-decision exclusion, preservation of even an **unacknowledged** durable decision or refusal after the fault, and intact recovery progress are all required, the same intersection argument applies. Distinguish this stronger semantic premise from the owner's one-sided R1. The proof does not cover cross-member atomic publication, an independent witness that survives the fault, or an explicitly recoverable choice for pending transactions.
