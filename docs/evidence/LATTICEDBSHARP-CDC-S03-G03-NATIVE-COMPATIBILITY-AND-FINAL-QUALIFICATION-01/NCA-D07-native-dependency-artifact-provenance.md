# NCA-D07 — Native Dependency and Artifact Provenance Manifest

## Native Source Identity

| Attribute | Value |
|---|---|
| Source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Source repository | `https://github.com/jenolaszlo-sketch/latticedb.git` |
| Source branch | `commission/latticedb-cdc-native-contract-reconciliation-01` |
| Source tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` |
| Ancestry | `684fd053 → 8829c1a → 461d4e5 → 3912699` |
| Independent assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` |
| Assurance disposition | A — Independent Native Qualification Established |

## Native Build Configuration

| Attribute | Value |
|---|---|
| Toolchain | Zig 0.16.0 |
| Toolchain archive SHA-256 | `68659eb5f1e4eb1437a722f1dd889c5a322c9954607f5edcf337bc3684a75a7e` |
| Compiler SHA-256 | `086ce9d47ba42f33a514e1a6e04eb1d4a8fa1d75e0868e0213caad447c91e864` |
| Target | x86_64-windows-gnu |
| Optimization | ReleaseSafe |
| Build profile | managed-cdc=true |
| Build ID | `a7f2566b1471db4f149c7df1658292eb7601da5aa31dade858d7a84f4d099e54` |
| Build flags | `-Dtarget=x86_64-windows-gnu -Doptimize=ReleaseSafe -Dmanaged-cdc=true -j1 -Dcdc-build-id=<build-id>` |

## Native Artifact Provenance (win-x64)

| Attribute | Value |
|---|---|
| Artifact path | `native/win-x64/bin/lattice.dll` |
| Artifact SHA-256 | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` |
| Artifact size | 3,680,256 bytes |
| Architecture | PE32+ x86-64 |
| CDC exports | All 8 `lattice_cdc_*_v1` symbols present |
| Capabilities | 127 (all 7 v1 bits) |
| Build ID embedded | `a7f2566b1471db4f149c7df1658292eb7601da5aa31dade858d7a84f4d099e54` |

## Source-to-Artifact Traceability

1. Source revision `461d4e5` extracted from native fork
2. Built with Zig 0.16.0, managed-cdc profile, ReleaseSafe optimization
3. Build ID = SHA-256 of build-input manifest (commit, tree, header, license, recipe, compiler, archive, flags)
4. Library embeds the build ID, asserted at runtime by `CdcAb
iTests`
5. Managed tests load this specific library via `LATTICEDBSHARP_NATIVE_LIBRARY` env var
6. `NativeLibraryResolver.ResolvedPath` confirms the exact artifact loaded

## Cross-Host Reproducibility Note

Cross-host binary hash identity has NOT been demonstrated (OBS-IA-1). The local build
SHA-256 differs from the hosted win-x64 artifact SHA-256 (`3bc86ebd...`) despite identical
size and build inputs. This is expected and does not affect ABI compatibility — the build-ID
binds identical build inputs, not binary bytes.