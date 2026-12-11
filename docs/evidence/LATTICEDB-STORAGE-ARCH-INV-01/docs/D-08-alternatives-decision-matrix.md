# D-08 â€” Alternatives decision matrix

**Commission:** LATTICEDB-STORAGE-ARCH-INV-01 Â· **Work package:** WP-08
**Purpose:** compare the candidate architectural directions for LatticeDB persistence
and select one.

**Label warning.** The sealed prior checkpoint used the label "Option C" for an
upstream-owned boundary. This document's labels are its own; the mapping is stated
in the table below so that the two documents cannot be confused.

| Label here | Label in the prior checkpoint | Direction |
|---|---|---|
| **A** | "Option C" (upstream-owned boundary) | Fix the format in the native engine upstream; the downstream wrapper holds a conservative outcome contract until an upstream release is qualified. |
| **B** | "downstream fork" | Maintain a downstream fork of the native engine with a downstream format. |
| **C** | â€” | Replace the persistence substrate with another embedded engine. |
| **D** | â€” | Defer: keep the published baseline, carry the contract as a documented limit, manage risk in the wrapper. |

## 1. Evaluation criteria

Derived from the contract of D-03 and the constraints of the commission.

| # | Criterion | Source |
|---|---|---|
| K-1 | No silent loss after an acknowledged commit under F-D | D-03 P-2, P-3 |
| K-2 | The wrapper never parses or repairs the WAL | commission constraint |
| K-3 | No change to any canonical repository in this commission | commission constraint |
| K-4 | Cost proportionate to the defect | SC-018 (full-image disproportion) |
| K-5 | Works for the consumers already in the estate (LatticeDbSharp 0.3.0, Andirit on 0.2.0) | D-02 Â§4 |
| K-6 | Does not fork the native engine unless nothing else can work | maintenance/ownership |
| K-7 | Preserves the read-only inspection semantics and makes refusal side-effect free | D-06 |
| K-8 | Remains implementable and verifiable by this estate | prior qualification practice |

## 2. Matrix

| Criterion | **A** upstream-native boundary | **B** downstream fork | **C** replace the engine | **D** defer + wrapper policy |
|---|---|---|---|---|
| K-1 no silent loss | **met**, if the design implements N-1â€¦N-4 (D-03 Â§5) | met, same design work | met by the chosen engine's own model â€” but only if the chosen engine has an equivalent boundary (PostgreSQL-like; SQLite-like engines do **not** have it at the media level) | **not met**; the defect is carried and documented |
| K-2 no wrapper WAL parsing | met â€” the format knowledge stays native | met | met | met, but the wrapper can only *report* the loss, not prevent it |
| K-3 no canonical change now | met â€” this commission produces a proposal, not a change | met â€” the fork lives outside the canonical repo | met â€” but a replacement is an implementation project | met |
| K-4 proportionate cost | moderate: one new record type, header fields, a recovery rule, one extra fsync at commit | same engine cost **plus** a permanent fork and merge burden | very high: new ABI, new query path, new packaging, new qualification | zero cost now, unbounded cost later |
| K-5 covers existing consumers | fixes future releases for everyone; existing 0.2.0/0.3.0 consumers stay exposed until they upgrade | fixes only consumers who adopt the fork; Andirit would have to move | requires every consumer to move at once | no consumer is helped |
| K-6 no fork | met | **violated** | n/a | met |
| K-7 read-only and refusal semantics | can be specified (refusal on the read-only path; verdict surfaced by the engine) | same | new engine's own semantics | the wrapper can use U18's read-only path where available; on 0.3.0 there is none |
| K-8 implementable by this estate | the estate has already produced native qualifications and upstream reports | same, but indefinitely | very large; a new engine is a multi-commission programme | trivial |
| Principal risk | upstream may not accept or schedule the change; the estate then has no fix on its own timeline | divergence, security maintenance, upstream drift, double qualification effort | large-bang replacement risk; no partial benefit; loses the graph-specific storage work | the defect stays live in every published artifact; consumers keep building on a false "durable" reading (SC-005) |
| Reversibility | high â€” the proposal can be withdrawn | low â€” a fork cannot be unwound cheaply | low | high |

## 3. Why not B

A downstream fork would carry the same engine work as A and add: a permanent
maintenance burden, a divergence from upstream that must be re-qualified on every
upstream release, an obligation to track upstream security fixes, and a second
identity for the same product. The prior checkpoint's owner actions already
express the preference: "if R1 is binding for future production engines; if yes,
prefer an upstream-owned boundary (Option C) over a downstream fork". A fork is
justified only if upstream is unavailable **and** the estate needs the fix now.
Neither condition is established: the commission has produced a precise,
implementation-ready design (D-03 Â§5, D-04) and a prepared upstream-report
channel exists (the U-1/U-2 reports are already written and unauthorised).

## 4. Why not C

The comparative assessment (D-07) shows that most embedded engines do **not** have
a positive newest-durable-boundary proof at the media level either: SQLite loses a
WAL tail silently; RocksDB truncates the replay at the first bad record. Only a
server-class engine with a separate control file (PostgreSQL) has the property LatticeDB needs, and adopting it would replace a local, embedded, in-process store with a server â€” changing the deployment model, the packaging, the ABI and every consumer's operational assumptions. The cost is disproportionate to the defect (K-4), and it would discard the graph-specific storage work for no additional guarantee at the media level.

## 5. Why not D alone

Deferring is legitimate as a *bridge*, not as a terminal answer:

- The published 0.3.0 artifact is affected (SC-001) and its wording invites a
  post-acknowledgement integrity reading (SC-005). The erratum and wording
  correction are the correct immediate actions â€” they are already identified and do
  not need this commission.
- But deferral alone leaves every consumer to discover the defect at runtime. The
  measured consequence is that a **successful open after damage is not proof of a
  complete acknowledged history**, and a writable open destroys the evidence
  (SC-008). No wrapper policy can repair that; it can only warn.

## 6. Selected direction

**Option A â€” upstream-owned native boundary extension, with a conservative
downstream outcome contract in the meantime.**

Concretely, the two tracks:

**Track 1 (native, upstream).** A WAL v4 proposal carrying the properties N-1â€¦N-4
of D-03 Â§5 and N-5 of D-08 Â§5:

1. a **commit-evidence unit** that names the newest durable boundary (LSN, frame
   number, transaction id, generation) and is written and fsynced **after** the
   commit frame, in its own protected unit;
2. **monotonic generations** and an **atomic switch** at checkpoint retirement, so
   that the log is never retired by an in-place truncation;
3. the declared frame count demoted to **advisory**, with bytes past the declared
   end **reported** rather than deleted;
4. the record-type discriminant **validated** at parse time (unknown type â†’
   `InvalidRecord`, never a process termination);
5. a **verdict** returned to the caller: `complete`, `proved-unacknowledged-tail`,
   `damaged`, so that the wrapper never has to parse the log.

**Track 2 (managed, downstream, no format change).** The conservative outcome
contract of SC-020â€¦SC-022: commit outcomes reported as durable-success /
known-failure / unknown; a successful open reported as "state recovered", never as
"acknowledged history intact"; consumers advised to copy the family before any
writable open.

**Why this composition satisfies the criteria:** K-1 and K-2 are met by the native
design; K-3, K-4 and K-6 are met because the estate contributes a design and a
report, not a fork; K-5 is served by the format being upstream-owned, so every
consumer benefits on upgrade; K-7 is met by requiring the refusal to be produced on
a path that has not written.

## 7. Conditions that would change the selection

| Condition | New selection |
|---|---|
| Upstream declines or defers the v4 design beyond a stated window, **and** a consumer has a binding R1 obligation now | **B** â€” a scoped downstream fork carrying exactly the N-1â€¦N-4 design, with the merge burden accepted explicitly |
| The estate adopts a server-class store as a platform decision (not a storage decision) | **C** becomes moot for this estate |
| The owner decides R1 is not binding for LatticeDB | **D** with the erratum and wording correction only |
| A new upstream release ships a positive durable-boundary proof that satisfies P-1 and P-3 | **A** becomes "upgrade and qualify" â€” the fastest path to the same outcome |
