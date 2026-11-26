# Evidence manifest

This assessment binds the canonical wrapper tree at `6a07c06a3f4177d6b6b4f132ab400bb0dffae042` to the public NuGet 0.3.0 payload and the upstream comparison `9800159e22e200f2b6888c7c6be1810adb695506..ce4d672ed3996931f2bd00c36238203502a7360c`. All newly executed tests used disposable Windows x64 files. SDK 10.0.401, .NET 8.0.31 and 10.0.12, Python 3.14 and Zig 0.16.0 are the local tools. Git payloads include only documents, scripts and compact text receipts. Paths in the commands are relative to a fresh disposable directory or the reviewed wrapper checkout as indicated. Retain raw TRX and database families out of Git.

| Input or receipt | Identity and scope |
| --- | --- |
| Published packages | [Inventory](evidence/inventory.json) lists nuspec source refs and hashes for five packages plus each managed and native DLL. The older local 0.3.0 nupkg has SHA-256 `22e8fd577a653c0bba1f2f6ec33e2438c20c6c29eedee4eec2994b8776771483`. Its bytes were excluded from tests. |
| Upstream release | [API response](evidence/upstream-release.json), [release checksum list](evidence/upstream-SHA256SUMS.txt), [461 commit subjects and SHAs](evidence/upstream-commits.txt), [479-file diff stat](evidence/upstream-files.txt). Release archive inspected in full on Windows x64. The remaining published SHA-256 archive values came from GitHub metadata and the checksum list. |
| Headers and license | Git blob and archived wrapper base header both hash to `07fcb3900435130ab239d01274b4ef714cfb0bda6041bcca0b439fcc768bee5e`. Target Git blob and archive header both hash to `ea098bcfdfd7d3f6010e837ef7664f6ba65f080d2dfdd84fc417a68f65291355`. Target and bundled upstream MIT license bytes hash to `9da5f0a8ddfd1943298c80f3dbd090da064c8200a39deb954dc468cc0d77ea39`. |
| Native source build | Fresh v0.18.1 checkout, Zig 0.16.0 Windows x64, `zig build shared -Doptimize=ReleaseFast --prefix <scratch>/target-build`. `bin/lattice.dll` is 3,740,672 bytes, SHA-256 `4ba471a79f081859f9764d3bf7dead0c97b6cdc4fec5300fe53df77acb48a64c`, export `lattice_version` returned 0.18.1. The direct C probe produced the same normalized outcomes with that DLL and the release DLL (`6e752adf300c8337848fec0111a5158e5499f6856411a0a2c93f9b437e2e05b0`) after excluding fixture hashes. Backup and restore use the release CLI. |
| API/ABI and packaging | [Matrix](evidence/api-coverage.csv), [reproducible census](evidence/inventory.py), [Windows C layout](evidence/abi-win-x64.txt), [v5 C probe](evidence/v5-layout.c). The inventory also compares packaged native SHA-256 and lengths to their asset receipts. |
| Tests and hosted qualification | [Local 56-test receipts](evidence/baseline-tests.json), [exact-revision hosted CI and release jobs](evidence/baseline-hosted.json), [released consumer and target refusal](evidence/managed-probe.jsonl), [managed probe source](evidence/managed/Program.cs). |
| Recovery and storage | [Native direct C probe](evidence/native-probe.py), [direct C observations](evidence/native-probe.json), [backup](evidence/backup-probe.json) and [replication restore](evidence/replication-probe.json). The native fixture receipt records original DB/WAL/journal hashes before recovery. UUIDs and time-dependent fields vary across replays. Validate row sets, declared formats, local error codes and unchanged-input booleans. |
| Consumer inputs | Published Andirit main `99b04c0ebb5dfa43065581bb6489fe2468d9a5aa`, S6.4 reviewed assessment `dda4358bc2588368efc6ab6a7bd774857d998026`. See [consumer findings](CONSUMER-FINDINGS.md) for observations and attribution. |

## Reproduce source and package identity

Start in an empty disposable directory with Git, GitHub CLI, Python and PowerShell. These commands fetch public materials and create isolated checkouts. Preserve any already-existing workspace and use a new path for the data fixtures.

```powershell
$baseline = '6a07c06a3f4177d6b6b4f132ab400bb0dffae042'
$base = 'v0.15.0'
$target = 'v0.18.1'
git clone https://github.com/jenolaszlo-sketch/lattice-db-sharp.git wrapper
git -C wrapper show -s --format='%H %T' $baseline
git clone https://github.com/jeffhajewski/latticedb.git upstream
git -C upstream checkout --detach $target
git -C upstream rev-parse "$base^{commit}" "$target^{commit}"
git -C upstream log --format='%H %s' "$base..$target"
git -C upstream diff --stat $base $target
git -C upstream diff $base $target -- include/lattice.h
git -C upstream apply --check (Resolve-Path 'wrapper/native/patches/latticedb-v0.15.0-durable-recovery.patch').Path
gh release view -R jeffhajewski/latticedb --json tagName,isDraft,isPrerelease,publishedAt,url,assets
gh run view 34744642249 -R jenolaszlo-sketch/lattice-db-sharp --json headSha,conclusion,jobs,url
gh run view 34746192518 -R jenolaszlo-sketch/lattice-db-sharp --json headSha,conclusion,jobs,url
New-Item -ItemType Directory inputs
$versions = (Invoke-RestMethod 'https://api.nuget.org/v3-flatcontainer/latticedbsharp/index.json').versions
foreach ($version in $versions) {
    $package = "latticedbsharp.$version.nupkg"
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/latticedbsharp/$version/$package" -OutFile "inputs/$package"
}
python -m zipfile -e inputs/latticedbsharp.0.3.0.nupkg inputs/package-030
gh release download $target -R jeffhajewski/latticedb -p '*x86_64-windows*' -p SHA256SUMS -D inputs
Get-FileHash inputs/*.zip,inputs/SHA256SUMS
Expand-Archive inputs/latticedb-0.18.1-x86_64-windows-gnu.zip -DestinationPath inputs/target-win
```

Use the assessment checkout for the evidence harness. The dossier commit descends from the exact baseline and includes only assessment paths, so the wrapper and test sources are identical to that baseline. Check `git diff $baseline HEAD -- src tests eng native .github` before replay. The native package and test commands from the assessment checkout use reproducible absolute paths.

```powershell
$evidence = 'wrapper/docs/latticedbsharp-refresh-entry-01/evidence'
$oldDll = 'inputs/package-030/runtimes/win-x64/native/lattice.dll'
$newDll = 'inputs/target-win/latticedb-0.18.1/lib/lattice.dll'
$env:LATTICE_SYNC_MODE = 'full'
$env:LATTICE_CHANGEFEED_RETENTION = 'all'

python "$evidence/inventory.py" wrapper wrapper/native/include/lattice.h upstream/include/lattice.h inputs inputs
python "$evidence/native-probe.py" run $oldDll $newDll fixtures
zig cc -I wrapper/native/include wrapper/native/probes/abi.c -o inputs/layout-base.exe
zig cc -I upstream/include wrapper/native/probes/abi.c -o inputs/layout-target.exe
zig cc -I upstream/include "$evidence/v5-layout.c" -o inputs/layout-v5.exe
& ./inputs/layout-base.exe
& ./inputs/layout-target.exe
& ./inputs/layout-v5.exe

$env:LATTICEDBSHARP_NATIVE_LIBRARY = (Resolve-Path $oldDll).Path
$env:LATTICEDBSHARP_ABI_MANIFEST = (Resolve-Path 'inputs/package-030/build/LatticeDbSharp/native/win-x64/abi.json').Path
dotnet test wrapper/tests/LatticeDbSharp.Tests/LatticeDbSharp.Tests.csproj -c Release --logger 'trx;LogFileName=baseline-unit.trx' --results-directory inputs
dotnet test wrapper/tests/LatticeDbSharp.IntegrationTests/LatticeDbSharp.IntegrationTests.csproj -c Release -p:EnableNativeTests=true --logger 'trx;LogFileName=baseline-native.trx' --results-directory inputs

$releasedAssembly = (Resolve-Path 'inputs/package-030/lib/net8.0/LatticeDbSharp.dll').Path
$managedOutput = Join-Path $PWD 'inputs/managed'
foreach ($framework in 'net8.0','net10.0') {
    dotnet build "$evidence/managed/ManagedProbe.csproj" -c Release -f $framework --artifacts-path $managedOutput -p:ImportDirectoryBuildProps=false "-p:ReleasedWrapperAssembly=$releasedAssembly"
    $managedDll = Join-Path $managedOutput "bin/ManagedProbe/release_$framework/ManagedProbe.dll"
    $env:LATTICEDBSHARP_NATIVE_LIBRARY = (Resolve-Path $oldDll).Path
    dotnet $managedDll (Join-Path $PWD "fixtures/managed-$framework.ltdb")
    $env:LATTICEDBSHARP_NATIVE_LIBRARY = (Resolve-Path $newDll).Path
    dotnet $managedDll reject
}
```

Use absolute paths and fresh output files for the CLI backup and restore probe. The clean backup creates a standalone file before readback. Replication here ships a single snapshot generation.

```powershell
$cli = (Resolve-Path 'inputs/target-win/latticedb-0.18.1/bin/lattice.exe').Path
foreach ($fixture in 'baseline.ltdb','target.ltdb','migrated-copy.ltdb') {
    $output = Join-Path $PWD "fixtures/backup-$fixture"
    & $cli backup (Join-Path $PWD "fixtures/$fixture") "--file=$output" --format=json
    Get-FileHash $output
    python "$evidence/native-probe.py" observe $newDll $output
}
$replica = Join-Path $PWD 'fixtures/replica'
$restored = Join-Path $PWD 'fixtures/restored.ltdb'
& $cli replicate (Join-Path $PWD 'fixtures/backup-target.ltdb') "--to=$replica" --format=json
& $cli restore $replica "--output=$restored" --format=json
python "$evidence/native-probe.py" observe $newDll $restored
```

[Evidence SHA-256 list](evidence/SHA256SUMS) covers the reproducible scripts and their sealed compact outputs with LF endings. Validate from the evidence directory with `sha256sum -c SHA256SUMS` where available. Hosted receipt hashes cover the recorded snapshots and exact source revisions. Toolchain versions, build options, process barriers and package/asset hashes govern reproduction.
