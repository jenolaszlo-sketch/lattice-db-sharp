# Baseline inventory

Reviewed 26 November 2026. Published `main`, NuGet 0.3.0 and the reviewed source agree on wrapper commit `6a07c06a3f4177d6b6b4f132ab400bb0dffae042`, tree `bbbbe1281ab3b4dafdb3b6ce1775d5c6f4007c2a`. The native pin is **patched v0.15.0** at base commit `9800159e22e200f2b6888c7c6be1810adb695506`, built with Zig 0.16.0. [Published source](https://github.com/jenolaszlo-sketch/lattice-db-sharp/commit/6a07c06a3f4177d6b6b4f132ab400bb0dffae042) · [NuGet](https://www.nuget.org/packages/LatticeDbSharp/0.3.0) · [Native pin](../../native/upstream.json)

## Repository and releases

The canonical remote is `https://github.com/jenolaszlo-sketch/lattice-db-sharp.git`, default branch `main`. The initial local checkout was `feature/0-2-0-retrieval` at `2a63b0b63865617b4e3ebb975a4007fc9680bdb7`, with 13 unstaged added lines in `docs/roadmap.md` and an empty staged diff. Initial local `main` and the cached remote-tracking ref were both `2d62668002f8c2efc43255983948d26ca3b86fba`. A fetch refreshed tracking and an isolated worktree used the exact published commit. All reviewed source and test results refer to that commit unless explicitly labeled. The canonical feature checkout and its roadmap edit were preserved.

| NuGet version | Source commit from the downloaded nuspec | Packaged native RIDs |
| --- | --- | --- |
| 0.3.0 | `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` | linux-x64, win-x64, osx-arm64 |
| 0.2.0 | `40bc81ce8806602d09017037ed3e13c39d342109` | linux-x64, win-x64, osx-arm64 |
| 0.1.1 | `2d62668002f8c2efc43255983948d26ca3b86fba` | linux-x64, win-x64, osx-arm64 |
| 0.1.0 | `1afb0252643c41f1e7b756e395ae358a32a315a0` | linux-x64, win-x64, osx-arm64 |
| 0.1.0-preview.1 | `ae5b05a8f47c977e7a98139f4d270a0ebf8e216a` | linux-x64, win-x64 |

The GitHub Releases list was empty. Remote annotated tags `v0.1.0` and `v0.1.1` peel to the respective nuspec revisions. The 0.3.0 publish run was dispatched on main. Package presence establishes payload presence for 0.1.0, which has a recorded symbol mismatch. The archive inventory contains package and managed assembly hashes for every listed version. [NuGet flat-container version index](https://api.nuget.org/v3-flatcontainer/latticedbsharp/index.json) · [Payload inventory](evidence/inventory.json) · [Publish run](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/34746192518)

## Native payload in 0.3.0

| RID | File | SHA-256 of published package member |
| --- | --- | --- |
| linux-x64 | liblattice.so | `1a1d692ee3a60be9e72b0e11d25b373354a7564beb6c1d97fc41117f779f5c25` |
| win-x64 | lattice.dll | `edb4493c9e8ded4d830a9baef5db4fc50cf0c6154a8a30c763919e60e14a6914` |
| osx-arm64 | liblattice.dylib | `93aaaa0baac3d26c15b3719450de8a3a4c71032bfd4eb8743d76e54d7695c267` |

All three sizes and hashes match the packaged asset manifests, each records the above upstream commit, and each claims 84 verified imports. The Windows DLL reports 0.15.0 when loaded. The source-mode manifests record `upstream-plus-patches` and the same effective-source digest `55d9ad7fd417592aa95e7c72d266f8a1717579e26b8996c834136ca094b99920`. The wrapper is Apache-2.0 and carries the upstream MIT license and third-party notices. The archived C header digest in the pin is `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e`. The package SHA-256 is `714a712fcce6694e471cf3970bc1a7fb31f62735627f19f2afb86c8bc880bef0`. [Inventory](evidence/inventory.json) · [Patch reconciliation](NATIVE-PATCH-RECONCILIATION.md)

The package has one managed asset under `lib/net8.0` and no NuGet runtime dependency group members. SDK 10 builds the net8.0 wrapper. Hosted workflows install .NET 8 and 10, with tests targeting net8.0. The local packaged-DLL probe reports its actual runtime separately for .NET 8 and .NET 10. The released project enables `IsAotCompatible`, uses source-generated interop, and has a passing Linux x64 net8.0 NativeAOT smoke job on published main. That smoke exercises a bounded subset. [Project](../../src/LatticeDbSharp/LatticeDbSharp.csproj) · [Managed output](evidence/managed-probe.jsonl) · [Baseline CI](https://github.com/jenolaszlo-sketch/lattice-db-sharp/actions/runs/34744642249)

## API and release controls

- Synchronous API for file and memory databases, explicit and callback-scoped transactions, native version diagnostics, node/label/property mutations, edge traversal and property operations, prepared Cypher, detached values/rows, batch vector ingest, retrieval and index management, hash embeddings and copied database snapshots. See the shipped and unshipped analyzer files and the [managed assessment](MANAGED-API-ASSESSMENT.md). [Shipped API](../../src/LatticeDbSharp/PublicAPI.Shipped.txt) · [Unshipped API file](../../src/LatticeDbSharp/PublicAPI.Unshipped.txt)
- `eng/Build-Native.ps1` verifies the source pin and ordered patch inputs, stages an exact Zig build, checks exports and emits per-RID ABI and asset receipts. `eng/Verify-UpstreamManifest.ps1` checks the pinned contract. `eng/Verify-NuGetPackage.ps1` and its negative controls inspect package content, binaries, licensing and provenance, and `eng/Test-NuGetConsumer.ps1` performs package install/load smoke tests. [Build](../../eng/Build-Native.ps1) · [Verification](../../eng/Verify-NuGetPackage.ps1)
- CI builds and formats managed code, runs native tests on the three shipped RIDs, runs Linux x64 NativeAOT, packs and tests package installation across three OS jobs. NuGet publish uses a distinct tag or manual workflow, runs the package gates and uses trusted publishing for the package and symbol upload. Old feature and staging artifacts are retained as historical inputs. [CI](../../.github/workflows/ci.yml) · [Publish](../../.github/workflows/publish.yml)
- Local Windows checks at the published source ran 13 unit tests and 43 native tests with 0 failures and 0 skips. The native suite used the public 0.3.0 DLL and ABI manifest. Existing coverage includes process kill/reopen, locking, a bounded repair-or-refusal tail case, ownership, repeated lifecycles, retrieval and hash embeddings. The accepted limits cover one-writer use, restricted Cypher, explicit disposal, optional native tests and target/power-loss qualification gaps. [Test receipt](evidence/baseline-tests.json) · [Integration tests](../../tests/LatticeDbSharp.IntegrationTests/NativeFeasibilityTests.cs)

## Reconciliation and technical debt

| Evidence discrepancy | Assessment |
| --- | --- |
| `native/upstream.json` lists macOS ARM64 as candidate. Pack, README, CI and public archive contain and exercise it. | Released RID set is the three above. Align the pin, verifier and documentation as part of the next delivery. RFE-007. |
| The historical `compatibility.md` release table ends at 0.1.1 and says 0.1.0 predates macOS. The public 0.1.0 archive contains a macOS ARM64 member and agrees with its tag commit. | Preserve the recorded symbol mismatch. Update the table to separate archive contents and qualified use. RFE-007. |
| `capabilities.json` repeats two property-index keys, marks native streams supported, and cites a 22-test Windows receipt. | Stream functions are absent from managed imports. The document conflates engine presence and wrapper support. Align the schema and reject duplicate keys before using it for qualification. RFE-007. |
| Managed analyzer `Unshipped` file and roadmap still describe work already sold in 0.2.0 and 0.3.0. | Derive compatibility from the released assembly and exact public source. Rebase the policy documents with the next authorized release. RFE-007. |
| Compatibility testing largely exercises a single pinned combination. | Freeze both managed package and native bytes. Existing evidence has no independent refresh sign-off, cross-version migration matrix, native-interrupt contract, multi-process writer guarantee or six-RID qualification. [Qualification plan](QUALIFICATION-PLAN.md) |
