# FAIQ-D00 — Commission Registration and Admission

## Commission Identification

- **Commission:** LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01
- **Workspace:** D:\temp\LDBS-CDC-FAIQ01
- **Toolkit registration:** LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01 (state: Prepared)
- **Toolkit registration path:** D:\workstation-ops\workstation-toolkit\state\LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01.json
- **Evidence directory:** D:\workstation-ops\workstation-toolkit\state\receipts\LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01
- **Canonical repository:** C:\Users\Laszlos\source\repos\LatticeDBSharp (jenolaszlo-sketch/lattice-db-sharp)
- **Agent model:** nemotron-3.5-super-vl-120b-a12b
- **Commencement:** 2026-12-23

## Governance Recovery

### AGENTS.md Instructions Recovered

The LatticeDbSharp repository AGENTS.md establishes binding rules:

1. **One product, one canonical GitHub repository:** https://github.com/jenolaszlo-sketch/lattice-db-sharp
2. **One canonical local checkout:** C:\Users\Laszlos\source\repos\LatticeDBSharp
3. **No standalone evidence repositories:** Evidence lives under docs/evidence/<commission-id>/ in the canonical repository
4. **No worktrees/clones without exceptional authorization**
5. **Publishable evidence lives in the canonical repository**
6. **Large generated artifacts stay outside Git**
7. **Restricted evidence stays private**
8. **Commit coherent changes and reconcile remote publication at every commission boundary**
9. **No workstation-only accumulation**
10. **No destructive cleanup:** No clean, reset --hard, history rewriting, force-pushing, gc, retirement/archival
11. **Establish canonical identity first:** Every commission records canonical repository, local checkout, branch and remote identity
12. **Register material execution:** Builds, mutation campaigns, restores run under workstation-toolkit registration
13. **Experimental research exception:** Native CDC research is in latticedb-native-cdc-research (private repository)

## Toolkit Registration Status

| Field | Value |
|---|---|
| ID | LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01 |
| State | Prepared |
| Type | Consumer |
| Canonical repository | C:\Users\Laszlos\source\repos\LatticeDBSharp |
| Workspace | D:\temp\LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01 |
| Budget class | Ordinary |
| Peak C: bytes | 2,147,483,648 (2 GiB) |
| Peak D: bytes | 10,737,418,240 (10 GiB) |
| Physical bytes | 1,073,741,824 (1 GiB) |
| Commit bytes | 1,073,741,824 (1 GiB) |
| Max processes | 6 |
| Timeout seconds | 7,200 |
| Workers | 4 |

## Preflight Result

| Field | Value |
|---|---|
| Policy | Restrict |
| Preflight allowed | false |
| Failure reason | Physical RAM headroom |
| C: free | ~23.2 GB (floor: 15 GiB — satisfied) |
| D: free | ~115 GB (reserve: 80 GiB — satisfied) |
| Physical RAM free | ~1.2 GB (below heavy-work admission floor) |
| Commit | ~7.1 GB |
| Active foreign workloads | Multiple dotnet processes (not contended) |

**Admission determination:** Local heavy execution (full .NET builds, native Zig builds, cross-platform qualification) is NOT admitted by the toolkit due to insufficient physical RAM headroom. Lightweight operations (git operations, evidence reading, verification of sealed artifacts) remain within the registered budget. Heavy workloads must be deferred or executed via sanctioned hosted execution.
