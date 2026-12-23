# OCA-D15 — Parking and Resumption Handbook

## Parking Safety Confirmation

The candidate and all unique evidence do **not** depend on:
- An active coding-agent session
- Uncommitted changes
- An undocumented local directory
- A temporary native build
- An unpushed commit
- An unrecorded environment variable
- An expiring hosted artifact without documented recovery evidence
- The continued availability of this conversation

All dependencies have been eliminated or documented.

## Resumption Procedure

### Step 1: Recover the Parked Workspace
```bash
# Clone or fetch the canonical repository
git clone https://github.com/jenolaszlo-sketch/lattice-db-sharp.git
cd lattice-db-sharp

# Checkout the commission branch
git checkout commission/latticedbsharp-cdc-native-contract-adaptation-01

# Verify remote revision matches local
git rev-parse HEAD  # Should be 029d6d5
git ls-remote origin commission/latticedbsharp-cdc-native-contract-adaptation-01
```

### Step 2: Verify Parking Evidence Seal
Verify the evidence seal by recomputing SHA-256 hashes of all files under:
`docs/evidence/LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01/`

Compare against `evidence-hashes.json` and `SHA256SUMS.txt`.

### Step 3: Recover the Immutable Qualified Candidate
- Native: Clone https://github.com/jenolaszlo-sketch/latticedb.git, checkout tag v0.19.0-cdc-enrollment-fix → 461d4e5b1b2f4ffe40026e836589932d6994a627
- Managed: Clone https://github.com/jenolaszlo-sketch/lattice-db-sharp.git, checkout bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b

### Step 4: Verify Candidate Has Not Drifted
- Verify native tag resolves to 461d4e5b1b2f4ffe40026e836589932d6994a627
- Verify managed commit bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b matches remote
- Verify commission branch HEAD is 029d6d5

### Step 5: Resume macOS ARM64 Qualification
**Trigger:** Suitable macOS ARM64 runner available on GitHub Actions or owner-approved equivalent environment.

```bash
gh workflow run cdc-qualification.yml --repo jenolaszlo-sketch/lattice-db-sharp --ref commission/latticedbsharp-cdc-native-contract-adaptation-01
```
Execute against exact preserved candidate unless an explicitly authorized successor candidate has been established.

### Step 6: Open Existing-Database Compatibility Commission
Proposed commission ID: LATTICEDBSHARP-EXISTING-DATABASE-COMPATIBILITY-AND-MIGRATION-QUALIFICATION-01
This commission is NOT authorized under the present amendment.

### Step 7: Reconcile Upstream Native Changes
Resolve maintainer feedback through separately authorized upstream contribution workflow. Any change to the qualified native revision must trigger an evidence-derived dependency impact assessment and appropriate requalification.

### Step 8: Complete Deferred Reproducibility/Toolchain Integrity Remediation
Address any OCA-F-04 type findings through a bounded successor commission where required.

### Step 9: Perform Successor Independent Assurance
Execute MGT-2/G18 obligations on all platforms where runner is available.

### Step 10: Prepare Future Formal Acceptance Decision
Upon completion of all outstanding obligations, re-evaluate for Disposition A.

### Step 11: Prepare Future Canonical Integration and Publication Authorization Request
Only after all outstanding obligations satisfied may a future commission consider canonical integration and publication.

## Outstanding Obligations Summary

| ID | Obligation | Status | Trigger Condition | Owner Authorization |
|----|-----------|--------|-------------------|-------------------|
| OCA-OB-01 | Linux x64 pairing qualification | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-02 | macOS ARM64 pairing qualification | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-03 | Full regression linux-x64 | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-04 | Full regression macOS-arm64 | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-05 | G18 win-x64 | OPEN | Explicit owner approval | Explicit owner approval |
| OCA-OB-06 | G18 linux-x64 | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-07 | G18 macOS-arm64 | OPEN | Runner availability | Explicit owner approval |
| OCA-OB-08 | Existing-database compatibility | NOT ESTABLISHED | Separate commission | Separate commission |
| OCA-OB-09 | Migration and reverse migration | NOT ESTABLISHED | Separate commission | Separate commission |
| OCA-OB-10 | Upstream contribution coordination | UNKNOWN | Explicit owner approval | Explicit owner approval |

## Gate Obligations Addressed
OCA-G15 (resumption handbook complete): SATISFIED — all resumption procedures documented with trigger conditions
