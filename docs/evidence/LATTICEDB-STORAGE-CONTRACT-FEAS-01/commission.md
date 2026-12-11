# LATTICEDB-STORAGE-CONTRACT-FEAS-01

## Storage Contract Satisfiability, Recovery Semantics and Authority Feasibility Investigation

### 1. Commission authorization

Perform an independent, first-principles investigation into the feasibility of the LatticeDB storage and recovery contract following the rejection recorded in `LATTICEDB-STORAGE-CONTRACT-QUAL-02`.

This commission authorizes research, formal reasoning, executable modelling, isolated experiments and architectural comparison.

It does **not** authorize:

- Production implementation.
- Modification of canonical LatticeDB or LatticeDbSharp source repositories.
- Adoption of WAL v4 or another persistent format.
- Modification of existing public API guarantees.
- Closure of previously established findings.
- Package publication.
- Silent relaxation of any admitted requirement.

Production implementation remains withheld.

Do not treat this commission as another remediation of the rejected protocol. Establish whether the problem is solvable before designing another solution.

An independently supported impossibility result is an acceptable and valuable outcome.

### 2. Evidence admission

Recover the complete historical evidence chain from the private GitHub repositories under `<owner-handle>-sketch`.

Use the following immutable identities:

| Commission | Admitted commit |
|---|---|
| STORAGE-ARCH-INV-01 | `71c91043b5bf26937217c290cee754bb081be39d` |
| STORAGE-CONTRACT-01 | `9e0c4d891892b98ca7d187b438a34292a8f2f929` |
| STORAGE-CONTRACT-QUAL-01 | `9b6cc3507fd972595ebaddfb215febc7e0a989ea` |
| STORAGE-CONTRACT-REFINE-01 | `c7fa5b03ddc4ae46adbd93ecb12a3b674fe75662` |
| STORAGE-CONTRACT-REFINE-REM-01 | `d62755ba6af54ce83f270bd1bdd19704d1fcfb4a` |
| STORAGE-CONTRACT-QUAL-02 | `d54b190b7009f21ea4a93289e074d415e01b2435` |

The latest qualification evidence is located at:

https://github.com/<owner-handle>-sketch/latticedb-storage-contract-qual-02-evidence

Expected tree:

`c8fcd2a74295fead7becd2e0e49aa68658e8e703`

Use the QUAL-02 admission report to establish the exact historical repository identities.

At minimum, admit and examine:

- Original storage investigation and finding register.
- Original requirements and failure-class definitions.
- Both independent qualification reports.
- Refined normative contracts.
- Previous architectural alternatives.
- Existing executable models.
- Counterexamples and byte witnesses.
- Requirement-to-evidence traceability.
- Evidence admission discrepancies.
- Outstanding obligations and previously rejected assumptions.

Verify repository identities, commits, trees and applicable evidence manifests.

Preserve all known historical discrepancies. Reconstructed evidence must be explicitly distinguished from originally preserved evidence.

Do not reconstruct missing normative requirements by inference.

### 3. Central research question

Determine whether a practical storage architecture can simultaneously provide:

1. Preservation of all successfully acknowledged transactions within the admitted failure model.
2. Successful recovery after ordinary intact process crashes.
3. Detection or safe refusal when required committed state cannot be established.
4. Correct handling of valid but stale persistent members.
5. Accurate reporting of completeness independently of structural readability and consistency.
6. Crash-safe checkpointing, generation transitions and migration.
7. Idempotent repeated recovery.
8. Operationally acceptable persistence, synchronization and storage overhead.

Recover the exact normative definitions before assigning these properties to requirement identifiers.

Determine whether any incompatibility is:

- Fundamental to the requirements.
- Specific to the admitted failure model.
- Specific to the rejected protocol.
- Specific to the chosen authority representation.
- Specific to an implementation or environmental assumption.

Do not generalize a protocol-specific counterexample into a universal impossibility claim without sufficient proof.

### 4. Reproduce and formalize the decisive counterexample

Independently reproduce QUAL-02 finding Q2-F01.

Construct two histories:

**History A â€” intact ordinary crash**

- Persist the transaction and WAL state at B1.
- Persist provisional evidence at B2.
- Terminate the process before B3.
- Recover from the resulting persistent state.

**History B â€” acknowledged transaction followed by stale-member restoration**

- Persist the transaction and WAL state at B1.
- Persist provisional evidence at B2.
- Preserve the legitimate B2 evidence member.
- Complete B3.
- Allow the caller to observe durable success.
- Restore only the previously preserved evidence member.
- Recover from the resulting persistent state.

Establish whether the recovery-visible persistent images are identical.

Explicitly enumerate the consequences of:

- Including the transaction.
- Excluding the transaction.
- Refusing recovery.
- Returning an uncertain or incomplete verdict.
- Requesting additional external evidence.

For every outcome, identify the exact obligation satisfied or violated.

Produce a formal indistinguishability argument identifying:

- The information available to recovery.
- The information unavailable to recovery.
- The histories that are observationally equivalent.
- The different outcomes demanded by the contract.
- The assumptions necessary for the contradiction.

Preserve the minimal counterexample independently of subsequent architectural proposals.

### 5. Requirement satisfiability analysis

Construct a complete normative requirement inventory.

For every requirement, document:

- Original source and exact identifier.
- Binding normative text.
- Safety or liveness classification.
- Required environmental assumptions.
- Relevant failure classes.
- Observable recovery information.
- Dependencies on other requirements.
- Potential conflicts.

Investigate the interaction between:

- Acknowledged-transaction preservation.
- Exclusion of provisional transactions.
- Intact-crash recovery progress.
- Valid stale-member restoration.
- Absence of an independently trusted freshness authority.
- Exact committed-boundary reconstruction.
- Recovery completeness certification.

Identify minimal conflicting requirement sets where possible.

Distinguish between:

- Requirements that are logically incompatible.
- Requirements that are compatible but require a different architecture.
- Requirements that are compatible only under stronger environmental assumptions.
- Requirements that cannot yet be classified.

Use explicit reasoning, executable counterexamples and bounded state exploration.

A bounded search that finds no counterexample is not, by itself, a proof of satisfiability.

### 6. Transaction semantics investigation

Independently analyze the following events:

1. Transaction received.
2. Transaction staged.
3. Transaction prepared.
4. Commit decision established.
5. Commit decision durably persisted.
6. Engine response initiated.
7. Engine response returned.
8. Caller observes the response.
9. Caller independently persists knowledge of the response.

Determine which events can legitimately define a recoverable transaction boundary.

Investigate the unavoidable uncertainty interval between durable commitment and caller-observed acknowledgement.

Compare at least these semantic alternatives:

**SEM-1 â€” Strict acknowledgement boundary**

Only transactions satisfying the currently specified acknowledgement predicate may appear in the recovered committed history.

**SEM-2 â€” Durable commitment boundary**

Transactions are committed according to a durable commit decision. Caller acknowledgement communicates the decision but does not create it.

**SEM-3 â€” Unknown-outcome transaction semantics**

Acknowledged successes must survive, while transactions whose outcomes were not observed may legitimately be recovered as committed or uncommitted according to the durable decision.

**SEM-4 â€” Externally witnessed acknowledgement**

Caller-observed acknowledgement is represented through an additional independently maintained receipt or authority.

For each alternative, establish:

- Safety guarantees.
- Liveness guarantees.
- Recovery ambiguity.
- Application-visible consequences.
- Retry and idempotency requirements.
- Query-by-token feasibility.
- Compatibility with existing LatticeDB semantics.
- Compatibility with existing LatticeDbSharp semantics.
- Required contract amendments.

Investigate whether the contract is incorrectly requiring durable storage to reconstruct an event occurring outside the storage engine.

Do not silently replace the existing transaction semantics with conventional database semantics.

Any proposed semantic amendment must be explicitly identified as requiring owner authorization.

### 7. Storage authority architecture alternatives

Investigate at least the following architectural families without selecting a preferred solution in advance.

#### ALT-F1 â€” Existing two-domain authority

Use the rejected WAL-plus-evidence architecture as a control.

Identify precisely why its existing authority representation fails and whether any variant remains feasible under unchanged requirements.

#### ALT-F2 â€” Symmetric redundant commitment witnesses

Investigate commitment information distributed across multiple persistent members.

Evaluate whether independently recoverable witnesses can:

- Preserve knowledge of a durable commitment.
- Detect valid stale-member restoration.
- Support intact-crash recovery.
- Avoid introducing equivalent ambiguity at another persistence boundary.

Evaluate both agreement-based and monotonic authority representations.

Do not assume that replication alone establishes freshness.

#### ALT-F3 â€” Quorum-based local authority

Investigate three or more independently persisted authority members.

Determine the minimum number of members required under each admitted failure assumption, if such a minimum can be established.

Analyze:

- Partial quorum publication.
- Single-member restoration.
- Interrupted commitment publication.
- Stale but internally valid generations.
- Repeated recovery.
- Quorum disagreement.
- Checkpoint and authority garbage collection.
- Common-mode failures.

Do not assume that ordinary crash interruption and member restoration are mutually exclusive unless the admitted failure model establishes this.

#### ALT-F4 â€” Self-contained authoritative storage

Investigate consolidating commitment authority and associated transaction information into one authoritative persistent member.

Evaluate:

- Atomic root publication.
- Copy-on-write structures.
- Shadow paging.
- Append-only transaction structures.
- Embedded commit metadata.
- Generation-based root selection.
- Interaction with journals and auxiliary files.

Determine whether eliminating an independently restorable authority member solves the underlying problem or merely changes the failure classification.

Do not redefine single-member rollback as an excluded whole-store rollback without explicitly documenting the resulting change in guarantees.

#### ALT-F5 â€” External freshness authority

Investigate authority maintained outside the independently restorable database file family.

Possible mechanisms include:

- Independently persisted monotonic counters.
- External commit receipts.
- Trusted generation records.
- Separate durable services.
- Storage-layer snapshot coordination.
- Explicit caller-maintained transaction tokens.

Evaluate portability, deployment complexity, failure dependencies and whether the resulting architecture remains appropriate for an embedded storage engine.

#### ALT-F6 â€” Conventional durability contract

Investigate whether established database transaction semantics combined with an explicit, narrower restoration model would satisfy the actual consumer needs.

This is a contract alternative, not authorization to weaken the existing contract.

Every excluded failure mode and relaxed requirement must be documented prominently.

#### ALT-F7 â€” Additional architectures

Identify other credible architectural families arising from the investigation.

Do not artificially constrain the research to the alternatives listed above.

### 8. Prior art and source archaeology

Investigate established storage-engine approaches to the relevant problems.

Potential subjects include:

- SQLite rollback journals and WAL recovery.
- PostgreSQL WAL and commit records.
- LMDB and memory-mapped copy-on-write storage.
- RocksDB and persistent manifest lifecycle.
- Shadow paging and atomic root publication.
- Crash consistency.
- Durable linearizability.
- Transaction outcome uncertainty.
- Rollback detection and trusted freshness witnesses.
- Crash recovery under correlated and independent storage failures.

Prefer primary documentation, source code and published research.

Record exact versions, revisions or publication identities where available.

For every cited mechanism, distinguish:

- What it actually guarantees.
- Its environmental assumptions.
- The failures explicitly outside its contract.
- Whether it addresses the same problem as LatticeDB.
- What could be transferred into an embedded storage architecture.

Do not infer that a mature database solves the admitted FC-3 problem simply because it provides ACID transactions.

### 9. Executable feasibility modelling

Build a new, isolated executable model.

Do not reuse the previous candidate's recovery predicate or expected-result calculation as the independent oracle.

The model must maintain separate representations of:

- Logical transaction history.
- Actual transaction commitment.
- Engine response history.
- Caller-observed responses.
- Volatile storage state.
- Durable storage state.
- Historical member snapshots.
- Restored member images.
- Recovery-visible information.

Model the distinction between:

- Writes being issued.
- Writes becoming durable.
- Persistence barriers being invoked.
- Persistence barriers completing.
- Caller acknowledgement.
- Process termination.
- Member restoration.

The recovery algorithm must not access the oracle's knowledge of historical events unless the proposed architecture explicitly persists that information.

Generate observational equivalence classes from recovery-visible state.

For each class, determine the intersection of recovery outcomes permitted by all contributing histories.

An empty intersection constitutes a counterexample for the corresponding architecture and requirement set.

Retain minimal reproducible witnesses.

Where practical, employ exhaustive bounded state exploration, property-based testing or a small formal specification.

Report exploration bounds, state counts, attempted transitions, symmetry reductions and unexamined state space.

### 10. Mandatory experiment families

Execute at least the following experiment families.

| Experiment | Objective |
|---|---|
| E-F01 | Independent reproduction of Q2-F01 |
| E-F02 | Requirement conflict and indistinguishability analysis |
| E-F03 | Durable commitment versus caller acknowledgement |
| E-F04 | Crash interruption at every persistence boundary |
| E-F05 | Valid single-member restoration across admitted histories |
| E-F06 | Combined crash and restoration sequences permitted by the failure model |
| E-F07 | Two-domain redundant authority |
| E-F08 | Three-member and quorum-based authority |
| E-F09 | Self-contained authoritative storage |
| E-F10 | External freshness authority |
| E-F11 | Checkpoint and generation transition ambiguity |
| E-F12 | Repeated recovery and interruption of recovery |
| E-F13 | Transaction retries, duplicates and unknown outcomes |
| E-F14 | Migration and uncertified historical boundaries |
| E-F15 | Persistence and storage cost comparison |
| E-F16 | Independent oracle and negative-control qualification |
| E-F17 | Minimal sufficient authority investigation |
| E-F18 | Cross-architecture requirement satisfiability comparison |

Extend the experiment inventory where new counterexamples or significant uncertainties emerge.

Do not report an experiment as passing when its intended scenario was not actually exercised.

### 11. Negative controls and qualification integrity

The investigation must explicitly address weaknesses identified during QUAL-02.

At minimum, introduce mutations that:

1. Silently omit an acknowledged transaction.
2. Incorrectly include a transaction prohibited by the selected semantics.
3. Treat valid checksums as proof of freshness.
4. Accept stale authoritative state.
5. Lose authority during a generation transition.
6. Infer commitment from file length or record count.
7. Refuse all ambiguous cases while violating ordinary recovery progress.
8. Perform persistent mutation before establishing the required recovery verdict.
9. Derive expected results from surviving evidence rather than the independent historical oracle.
10. Calculate negative-control outcomes without scoring them.

Every negative control must have a recorded expected result, observed result and detection verdict.

A negative control that is not detected invalidates the corresponding affirmative experiment claim.

Ensure that:

- Every declared experiment maps to an actual execution.
- Every execution produces retained evidence.
- Every expected result has a documented derivation.
- Every failure remains visible.
- Human-readable and machine-readable ledgers agree.
- All claimed deliverables exist.
- Terminal dispositions agree across all reports and ledgers.

Do not allow aggregate PASS counts to conceal counterexamples.

### 12. Operational feasibility

For each surviving architecture, estimate or measure:

- Persistence barriers per transaction.
- Additional writes per transaction.
- Write amplification.
- Storage amplification.
- Group commit opportunities.
- Recovery complexity.
- Checkpoint cost.
- Authority compaction requirements.
- Additional files and deployment dependencies.
- Concurrency implications.
- Migration complexity.
- Native implementation complexity.
- Managed interoperability implications.
- Windows and Linux portability.

Distinguish analytical estimates from measured results.

Use isolated prototypes only where they materially reduce uncertainty.

Do not report platform durability guarantees based solely on simulated persistence.

Determine whether a feasible architecture is proportionate to LatticeDB's intended role as an embedded storage engine.

A theoretically correct but operationally unsuitable architecture must be identified as such.

### 13. Minimum viable guarantee analysis

If the existing requirements are incompatible or operationally unreasonable, derive explicit alternative contract profiles.

For each profile, document:

- Guarantees retained.
- Guarantees changed.
- Guarantees removed.
- Additional environmental assumptions.
- Failure classes supported.
- Failure classes excluded.
- Caller responsibilities.
- Recovery verdict semantics.
- Impact on native and managed consumers.
- Implementation and operational costs.

Investigate whether there is a minimal contract amendment that resolves the established contradiction while preserving the original consumer protection objective.

Do not assume that the strongest conceivable guarantee is necessarily the appropriate product guarantee.

Preserve the distinction between:

- A readable database.
- A structurally consistent database.
- A recoverable database.
- A database containing every required committed transaction.
- A database whose history can be certified complete.

### 14. Required deliverables

Produce and retain:

- D-F01 â€” Evidence admission and integrity report.
- D-F02 â€” Historical finding and obligation inventory.
- D-F03 â€” Formal counterexample and indistinguishability analysis.
- D-F04 â€” Normative requirement satisfiability matrix.
- D-F05 â€” Transaction commitment and acknowledgement semantics.
- D-F06 â€” Prior-art and source archaeology report.
- D-F07 â€” Architectural alternative specifications.
- D-F08 â€” Failure-domain and authority sufficiency analysis.
- D-F09 â€” Independent executable feasibility model.
- D-F10 â€” Experiment results and raw execution evidence.
- D-F11 â€” Negative-control qualification report.
- D-F12 â€” Checkpoint, migration and repeated recovery analysis.
- D-F13 â€” Operational feasibility and cost comparison.
- D-F14 â€” Alternative contract profiles and amendment register.
- D-F15 â€” Minimum sufficient architecture and remaining proof obligations.
- D-F16 â€” Independent next-stage qualification specification.
- D-F17 â€” Machine-readable requirement-to-evidence traceability.
- D-F18 â€” Sealed terminal report.

Maintain insertion-only research and finding ledgers.

Record unresolved questions and alternative explanations alongside affirmative results.

### 15. Decision criteria

Assign exactly one terminal disposition.

**A â€” Original contract shown feasible under admitted assumptions**

At least one architectural family is supported by a coherent satisfiability argument, executable evidence and explicit environmental assumptions without requiring normative contract amendments.

**B â€” Feasible subject to explicit contract or environmental amendments**

At least one practical architectural family is supported, but requires identified changes to transaction semantics, authority assumptions, recovery obligations or failure-model guarantees.

No amendment is adopted automatically.

**C â€” Original contract established incompatible or infeasible within a precisely defined architecture class**

A rigorous contradiction or impossibility argument establishes that the relevant obligations cannot coexist within the stated assumptions and scope.

Identify any alternative profiles that may remain feasible.

Do not claim universal impossibility when only a bounded architectural class has been examined.

**D â€” Feasibility unresolved**

The available evidence is insufficient to support feasibility or an appropriately scoped impossibility result.

Identify the smallest additional research commission necessary to resolve the uncertainty.

For every disposition, distinguish between mathematical reasoning, bounded model evidence, empirical evidence and unresolved assumptions.

Production implementation remains withheld under all four dispositions.

### 16. Repository and workstation discipline

Use a dedicated research workspace.

Prefer D: for experimental workspaces and retained artifacts where available.

Use the established workstation toolkit for bounded execution, registration, preflight, sealing and reconciliation where applicable.

Avoid unnecessary repository duplication, excessive build artifacts and uncontrolled resource consumption.

Respect all existing Git identity, repository protection and workstation safety policies.

Before beginning, snapshot the protected canonical source repositories and relevant historical workspaces.

Verify their unchanged state at terminal sealing, including preservation of pre-existing modifications.

Do not perform destructive cleanup or dispose of evidence automatically.

Preserve the commission in a dedicated private GitHub repository:

`<owner-handle>-sketch/latticedb-storage-contract-feas-01-evidence`

Use `main` as the canonical evidence branch.

Verify remote recoverability through an isolated fetch or clone of the final sealed commit.

Record:

- Repository identity and visibility.
- Final commit and tree.
- Evidence manifest verification.
- Git integrity verification.
- Protected repository before-and-after verification.
- Retained workspace and scratch artifact inventory.
- Workstation execution and reconciliation receipts.

Do not use AI attribution trailers or change global Git identity settings.

### 17. Execution priorities

Follow this order:

1. Recover and admit historical evidence.
2. Independently reproduce the decisive counterexample.
3. Establish exact requirement semantics.
4. Investigate requirement satisfiability.
5. Investigate transaction commitment semantics.
6. Evaluate architectural alternatives.
7. Construct and qualify independent executable models.
8. Compare operational feasibility.
9. Identify the minimum sufficient architecture or contract amendment.
10. Seal and preserve the evidence.
11. Stop for owner review.

Do not proceed into detailed persistent-format design unless necessary to establish a specific feasibility claim.

If a fundamental contradiction is established early, redirect the remaining investigation toward identifying the minimum necessary change rather than attempting to satisfy a contradictory requirement set.

### 18. Terminal reporting

The terminal report must directly answer:

1. Is the original storage contract satisfiable under its admitted assumptions?
2. Which specific requirements create the decisive difficulty?
3. Is the difficulty fundamental or architecture-specific?
4. Can conventional durable transaction semantics resolve it?
5. What minimum independent commitment authority is necessary?
6. Can a practical solution remain entirely local and embedded?
7. Which architectural alternatives survived investigation?
8. Which alternatives were rejected, and why?
9. What guarantees would consumers actually receive?
10. What explicit owner decisions are required?
11. What remains unproven?
12. Is further research justified?
13. What is the recommended next commission, if any?

Do not recommend implementation merely because a model passes.

The primary objective is to establish what is possible, under which assumptions, at what cost, and with what externally observable guarantees.

Seal the evidence, issue the terminal disposition and stop for owner review.