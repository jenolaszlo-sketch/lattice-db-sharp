# LatticeDbSharp — repository governance (permanent)

Canonical repository: **https://github.com/jenolaszlo-sketch/lattice-db-sharp** (public product repository).
Canonical local checkout: `C:\Users\Laszlos\source\repos\LatticeDBSharp` (registered in the workstation toolkit
governance registry; canonical identity is resolved from Git facts — common directory + remote — never from
directory names).

These rules are binding for every LatticeDbSharp commission (established by
LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01, including Owner Amendment 01 for native CDC research).

## Binding rules

1. **One product, one canonical GitHub repository.** All product-specific engineering work, architecture
   decisions, research, qualification evidence and implementation history are organized around the canonical
   repository. Standalone evidence, research, qualification or commission repositories are prohibited by default.
2. **One canonical local checkout.** Do not create additional clones, linked Git worktrees or redundant
   repository copies without an exceptional, recorded owner authorization. Existing worktrees are protected:
   never remove, prune, move or re-create them.
3. **No standalone evidence repositories.** Do not create standalone evidence, research, qualification or
   commission repositories without explicit owner authorization.
4. **No worktrees/clones without exceptional authorization.** If isolation is genuinely required, stop and
   request authorization instead of creating another copy.
5. **Publishable evidence lives in the canonical repository.** Durable, publishable product-specific evidence is
   stored under `docs/evidence/<commission-id>/` (see `docs/evidence/README.md` for the canonical index),
   architecture decisions under `docs/adr/`, reusable engineering tooling under `eng/`, maintained executable
   qualification tests under `tests/`.
6. **Large generated artifacts stay outside Git.** Keep them under controlled lifecycle management (registered
   commission workspaces with resource admission), not in the repository.
7. **Restricted evidence stays private.** Confidential/personal data, credentials, sensitive workstation details,
   third-party-licensed source and sealed raw evidence are preserved outside the public repository under
   verified custody, referenced from the canonical index by SHA-256. No private content is published without a
   completed disclosure review; sanitized derivatives carry explicit provenance (`PROVENANCE.md` per entry).
8. **Commit coherent changes and reconcile remote publication at every commission boundary.** A missing
   configured local remote is NOT proof that no canonical GitHub repository exists — search for and reconcile
   with existing canonical repositories before creating any replacement repository.
9. **No workstation-only accumulation.** Accepted work must not accumulate exclusively on the workstation;
   reconcile its publication state (or record an explicit owner hold) at every commission boundary.
10. **No destructive cleanup.** No `clean`, `reset --hard`, history rewriting, force-pushing, `gc`-based history
    expiry or repository retirement/archival without separate owner authorization after verified preservation.
11. **Establish canonical identity first.** Every commission records its canonical repository, local checkout,
    branch and remote identity before execution.
12. **Register material execution.** Builds, mutation campaigns, restores and other storage-intensive operations
    run under workstation-toolkit registration with resource admission; do not lower or self-reclassify
    admission thresholds.
13. **Experimental research exception (Owner Amendment 01).** Native CDC research is an explicitly
    owner-authorized exception: the separate private repository `latticedb-native-cdc-research` is its home
    (research status cross-referenced from `docs/roadmap.md`). No additional standalone CDC evidence
    repositories may be created; experimental CDC modifications are not integrated into canonical product code
    before an independently qualified, controlled integration commission; production storage remediation stays
    independent of CDC research; CDC research is never a blocker for unrelated development.
14. **Evidence layout convention (Gagamba model).** `docs/evidence/<commission-id>/` + per-entry `PROVENANCE.md`
    (original repository, original commit, sanitization record, custody references), `docs/research/`,
    `docs/adr/`, `eng/`, `tests/`. Preserve original repository and commit identities, evidence manifests and
    hashes, commission identifiers, historical findings and counterexamples, failed experiments and rejected
    approaches, terminal dispositions, owner decisions, reproduction instructions and evidence-to-source
    revision bindings. Never silently modify sealed evidence or invalidate original hashes.

## Enforcement

- Repository admission check: every commission manifest's `canonicalRepository` must resolve, via Git facts, to
  a registered repository (toolkit governance registry); a checkout that is a worktree of another product
  repository is admitted only with an owner authorization reference.
- Evidence-location validation: new durable evidence commits must land under `docs/evidence/<commission-id>/`
  (or the documented `docs/research/`, `docs/adr/`, `eng/`, `tests/` layout); ad-hoc top-level evidence
  directories are rejected at review.
- Retirement gate: a redundant repository may be retired only after (a) full-history bundle preservation verified
  with `git bundle verify`, (b) SHA-256 manifest of original contents, (c) remote identity verification, and
  (d) explicit owner authorization recorded in the retirement register.