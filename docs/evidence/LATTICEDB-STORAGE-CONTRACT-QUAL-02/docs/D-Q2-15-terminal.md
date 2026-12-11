# D-Q2-15 Â· Sealed independent qualification report
**Disposition C â€” CONTRACT REJECTED; MATERIAL COUNTEREXAMPLE ESTABLISHED.**

Qualification target: <owner-handle>-sketch/latticedb-storage-contract-refine-rem-01-evidence, commit d62755ba6af54ce83f270bd1bdd19704d1fcfb4a, tree 8117ea6c317763b6493fb07f6edb62509b615cb7.

**Decisive result.** At B2, save the valid provisional evidence member for one transaction. Allow B3 to complete and the caller to observe success. Restore only the saved evidence member. The WAL, data and journal remain current. Both header counts still equal one. Generation and digest checks pass. The sealed candidate reports COMPLETE, completeness TRUE, boundary âˆ’1 and an empty replay. This violates R1, INV-1, O-1/O-2/O-8 and S-02 under FC-3. No collision, device fault, native implementation behavior or coordinated rollback is needed. A second execution that stops intact at B2 has exactly the same synthetic durable member bytes. Refusing both fails the intact process-kill progress obligation. [Independent evidence authority analysis](D-Q2-05-authority.md) Â· [Byte witness](../evidence/byte-witness.json)

**Evidence decision.** All five commissioned commits and trees recovered from their private origins. The candidate's historical PASS reproduced. Its negative controls do not score weakened results, and parts of its completion ledger contradict the documents it purports to seal. Some historical result files and asserted completion deliverables are absent. The exact R1, failure class, commit steps and boundary rule are recoverable and sufficient to demonstrate the violation. No missing clause was reconstructed. [Admission](D-Q2-01-admission.md)

**Scope of the result.** The 16 families produced 491 machine-readable observations, including audit entries, conditional models and overlapping search cases. The bounded traversal examined 82 states and 156 attempted transitions. All eight independent mutation controls were detected. Both positive checks and remaining proof gaps are listed in the [coverage matrix](D-Q2-12-coverage.md). No platform power-loss or native engine benchmark was performed.

**Preservation.** The three protected source checkouts and five historical checkouts matched their before/after snapshots, including pre-existing deviations in QUAL-01 and REFINE-01. Model identities, fixtures, raw historical stdout, traces, ledgers, terminal verification and content manifest accompany this report. Git identifies the enclosing seal without a self-referential digest. The final recovered commit/tree are recorded in the external verification receipt and owner handoff.

**Production implementation remains WITHHELD.** Commission stopped for owner review.
