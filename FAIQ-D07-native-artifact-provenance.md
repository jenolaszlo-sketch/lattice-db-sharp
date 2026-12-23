# FAIQ-D07 — Native Artifact Construction and Provenance

## Native Build (win-x64, Local)

| Attribute | Value |
|---|---|
| Source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Source tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` |
| Repository | https://github.com/jenolaszlo-sketch/latticedb.git |
| Branch | `commission/latticedb-cdc-native-contract-reconciliation-01` |
| Toolchain | Zig 0.16.0 |
| Toolchain archive SHA-256 | `68659eb5f1e4eb1437a722f1dd889c5a322c9954607f5edcf337bc3684a75a7e` |
| Compiler SHA-256 | `086ce9d47ba42f33a514e1a6e04eb1d4a8fa1d75e0868e0213caad447c91e864` |
| Target | x86_64-windows-gnu |
| Optimization | ReleaseSafe |
| Build profile | managed-cdc=true |
| Build ID | `a7f2566b1471db4f149c7df1658292eb7601da5aa31dade858d7a84f4d099e54` |
| Build flags | `-Dtarget=x86_64-windows-gnu -Doptimize=ReleaseSafe -Dmanaged-cdc=true -j1 -Dcdc-build-id=<build-id>` |
| Artifact path | `native/win-x64/bin/lattice.dll` |
| Artifact SHA-256 | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` |
| Artifact size | 3,680,256 bytes |
| Architecture | PE32+ x86-64 |
| CDC exports | All 8 `lattice_cdc_*_v1` symbols present |
| Capabilities | 127 (all 7 v1 bits) |

## Native Artifact Provenance by Platform

| Platform | Artifact | SHA-256 | Size | Architecture | Build ID | Source |
|---|---|---|---|---|---|---|
| win-x64 | `lattice.dll` | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` | 3,680,256 | PE32+ x86-64 | `a7f2566b...` | Local build from source 461d4e5 |
| linux-x64 | `liblattice.so` | `4c29bb21758df5e4aeb28c4cb11bcc4148b640dc49084dce3f6b5a9de33d795e` | — | ELF64 x86-64 | `66abdbb0f37eccb396fc42b3dfc319687488f0cdeb458c38d18fa4c6ca090181` | Predecessor hosted run 51017105375 (independently re-hashed) |
| osx-arm64 | `liblattice.dylib` | `9f2d33ee5218ce89cfc5ca31865092a76c00c35b1f621fcb03c53f92e65874e8` | — | Mach-O arm64 | `3701c6f56242be3a43df77f35a75157ef453490a3b79f2fee23c10470f9e3d8a` | Predecessor hosted run 51017105375 (independently re-hashed) |

## Source-to-Artifact Traceability

1. Source revision `461d4e5` extracted from native fork
2. Built with Zig 0.16.0, managed-cdc profile, ReleaseSafe optimization
3. Build ID = SHA-256 of build-input manifest (commit, tree, header, license, recipe, compiler, archive, flags)
4. Library embeds the build ID, asserted at runtime by `CdcAbiTests`
5. Managed tests load this specific library via `LATTICEDBSHARP_NATIVE_LIBRARY` env var
6. `NativeLibraryResolver.ResolvedPath` confirms the exact artifact loaded

## Cross-Host Reproducibility Note

Cross-host binary hash identity has NOT been demonstrated (OBS-IA-1). The local win-x64 build SHA-256 differs from the hosted win-x64 artifact SHA-256 (`3bc86ebd...`) despite identical size and build inputs. This is expected and does not affect ABI compatibility — the build-ID binds identical build inputs, not binary bytes.

## Build Logs

Build executed successfully with exit code 0. Build artifacts:
- `lattice.dll` (3,680,256 bytes)
- `lattice.pdb` (11,870,208 bytes)
- `lattice.h` (62,281 bytes)
- `lattice.lib` (31,382 bytes)
- `lattice.pc` (261 bytes)
