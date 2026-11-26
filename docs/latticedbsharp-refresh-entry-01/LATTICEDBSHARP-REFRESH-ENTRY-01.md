# LATTICEDBSHARP-REFRESH-ENTRY-01

**26 November 2026 · B — ENTRY CONDITIONALLY READY**

Authorize only the bounded recovery and contract feasibility successor after owner review. It can build isolated candidate experiments, exercise the current corruption/refusal oracle and design the migration contract. Production native pin, patch retirement and wrapper API implementation are gated on that disposition. Independent qualification precedes a release decision.

## Reviewed baseline and target

- **Wrapper** LatticeDbSharp 0.3.0 on published `main`, commit `6a07c06a3f4177d6b6b4f132ab400bb0dffae042`, tree `bbbbe1281ab3b4dafdb3b6ce1775d5c6f4007c2a`. The published nuspec names the same revision. GitHub baseline CI and NuGet publication succeeded. The initial local feature checkout at `2a63b0b63865617b4e3ebb975a4007fc9680bdb7` had a separate unstaged roadmap edit. [Baseline](BASELINE-INVENTORY.md) · [Published CI](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/34744642249) · [NuGet](https://www.nuget.org/packages/LatticeDbSharp/0.3.0)
- **Native** Patched LatticeDB v0.15.0, base `9800159e22e200f2b6888c7c6be1810adb695506`, with one tracked durable-recovery patch and three released RIDs. Local Windows ran 13 unit and 43 native tests with 0 failures and 0 skips. The released DLL also passed the small Windows .NET 8 and 10 consumer probes. [Payloads](evidence/inventory.json) · [Tests](evidence/baseline-tests.json)
- **Candidate** LatticeDB v0.18.1 at `ce4d672ed3996931f2bd00c36238203502a7360c`, independently verified as the latest stable upstream release. It includes 461 commits since the native base and substantial format, commit/recovery, query, graph, vector and platform improvements. [Upstream release](https://github.com/jeffhajewski/latticedb/releases/tag/v0.18.1) · [Delta](UPSTREAM-DELTA.md)

## Findings and release position

- **Patch reconciliation.** Upstream now persists the initial tree baseline and repairs a physically shortened final frame. The full-size final checksum case is a material regression against the downstream refusal guarantee. With deliberately damaged fixtures, target returned fewer acknowledged rows where the patched baseline returned corruption. Resolve that behavior and commit-outcome signaling before replacing the native pin. [Patch register](NATIVE-PATCH-RECONCILIATION.md)
- **API and ABI.** All 84 imported functions resolve in the baseline and target Windows DLLs. The base declarations are retained, 11 C functions are added and the measured v4/value layouts agree. V5 marshaling, errors -17 through -19, handle transitions and strict ownership need candidate verification across shipped RIDs. Observable null, graph deletion, and vector errors change. [C API matrix](C-API-ABI-COVERAGE.md) · [Managed assessment](MANAGED-API-ASSESSMENT.md)
- **Storage.** A clean legacy fixture and an intact old WAL were read successfully. The old engine refused the fixture after the target wrote in its default mode. Plan a verified copy-and-cutover with restoration of the original file family. Performance and rich-data, failure and migration matrices require qualification. [Storage assessment](STORAGE-COMPATIBILITY.md)
- **Consumer.** Andirit's reports and source show lifecycle and identity-map causes for duplicate and retained physical mirror nodes. Generic direct C and released managed probes preserve the number of explicitly created nodes over reopen. The target has no active interrupt C API. Consumer publication correctness and active-commit durability require the separate gated replay. [Consumer findings](CONSUMER-FINDINGS.md)
- **Version.** Recommend **1.0.0** for default replacement because the repository classifies a storage break as major. A separately approved opt-in compatible lane could support a minor release model. The evidence does not support a drop-in 0.4.0 release. [Roadmap](REFRESH-ROADMAP.md)

## Sequence and owner decisions

1. Authorize R0 to resolve WAL refusal, typed I/O failure, commit-outcome and rollback boundaries. Preserve existing guarantees unless the owner explicitly approves a changed public contract.
2. After R0 acceptance, freeze the engine and ABI, implement the managed compatibility changes, then prove migration and consumer contracts against exact artifacts.
3. Commission release qualification on shipped RIDs and both consumer runtimes. Decide target package version and any optional expanded platform support after the recorded compatibility gates.

The owner needs to select the accepted full-frame recovery and durability policy, approve migration and restore boundaries, and decide managed null/delete behavior. Further authorization covers any consumer upgrade or release.

[Findings register](FINDINGS-REGISTER.md) · [Qualification plan](QUALIFICATION-PLAN.md) · [Evidence and replay commands](EVIDENCE-MANIFEST.md)

The publishable scope of this assessment is the report and its text-based supporting evidence. The repo baseline and release checks refer to the exact source identified above. Any docs publication and its hosted run are tracked separately from qualification and from the existing 0.3.0 package release.
