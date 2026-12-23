# NCA-D11 — Final Native-Managed Pairing Manifest

## Commission Identifier

`LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01`

## Pairing Manifest

| Component | Identity | Repository | Branch |
|---|---|---|---|
| Native source revision | `461d4e5b1b2f4ffe40026e836589932d6994a627` | `jenolaszlo-sketch/latticedb` | `commission/latticedb-cdc-native-contract-reconciliation-01` |
| Native tree | `1983bce870ea76ad6019f943fd866dfc21c8333d` | — | — |
| Native independent assurance seal | `99274d1ca5cf9babb09730c28211d7b8206198d0` | `jenolaszlo-sketch/latticedb` | `commission/latticedb-cdc-native-contract-independent-assurance-01` |
| Native assurance disposition | A — Independent Native Qualification Established | — | — |
| Managed source revision | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | `jenolaszlo-sketch/lattice-db-sharp` | `commission/latticedbsharp-cdc-native-contract-adaptation-01` |
| Managed adaptation seal | `bc60ea7e10d16a4df6efce0803b52b8cbefb2d8b` | `jenolaszlo-sketch/lattice-db-sharp` | `commission/latticedbsharp-cdc-native-contract-adaptation-01` |
| Managed base revision | `4a27c29e97965f084fef665f76f892463f221db6` | `jenolaszlo-sketch/lattice-db-sharp` | `commission/latticedbsharp-cdc-s03-g03-acceptance-and-documentation-reconciliation-01` |
| Managed adaptation disposition | AD-2 — Managed Adaptation Required | — | — |

## Native Artifact Provenance by Platform

| Platform | Artifact | SHA-256 | Size | Architecture | Build ID |
|---|---|---|---|---|---|
| win-x64 | `lattice.dll` | `9E8E3EE543615918900FDC6DDCEFD15CB84FF33A83CB5F8169DAF70810E0F45A` | 3,680,256 | PE32+ x86-64 | `a7f2566b1471db4f149c7df1658292eb7601da5aa31dade858d7a84f4d099e54` |
| linux-x64 | `liblattice.so` | `4c29bb21758df5e4aeb28c4cb11bcc4148b640dc49084dce3f6b5a9de33d795e` | — | ELF64 x86-64 | `66abdbb0f37eccb396fc42b3dfc319687488f0cdeb458c38d18fa4c6ca090181` |
| osx-arm64 | `liblattice.dylib` | `9f2d33ee5218ce89cfc5ca31865092a76c00c35b1f621fcb03c53f92e65874e8` | — | Mach-O arm64 | `3701c6f56242be3a43df77f35a75157ef453490a3b79f2fee23c10470f9e3d8a` |

Note: Linux and macOS artifact hashes are from the predecessor's hosted qualification run
(run `51017105375`), independently re-hashed and verified. Win-x64 artifact hash is from
this commission's local build.

## Native Dependency Configuration

| Attribute | Value |
|---|---|
| `LatticeDbNativeVersion` | `0.19.0` |
| `LatticeDbNativeCommit` | `461d4e5b1b2f4ffe40026e836589932d6994a627` |
| Native reference branch | `commission/latticedb-cdc-native-contract-reconciliation-01` |
| Native repository | `https://github.com/jenolaszlo-sketch/latticedb.git` |

## Managed Changed-File Inventory

| File | Change Type | Affects Executable Production Behavior? |
|---|---|---|
| `Directory.Build.props` | Native dependency adaptation | No — metadata only |
| `native/upstream.json` | Native dependency adaptation | No — metadata only |
| `src/LatticeDbSharp/LatticeDatabase.cs` | Documentation adaptation | No — XML comment only |
| `tests/LatticeDbSharp.IntegrationTests/CdcBehavioralTests.cs` | Test adaptation | No — test only |
| `tests/LatticeDbSharp.Tests/ScaffoldTests.cs` | Test adaptation | No — test only |

## MGT-1 Disposition

**Satisfied.** The managed adaptation has been implemented and verified:
- Native dependency pin updated to corrected candidate `461d4e5`
- Managed witness updated to expect `Unsupported`/`-2`
- Documentation updated to reflect corrected contract
- All tests pass (18 unit, 69 integration, 46 ABI compatibility)
- MGT-3 preserved — no managed production behavior change

## MGT-3 Disposition

**Preserved.** The managed production behavior boundary is intact:
- Error mapper unchanged: `-2 → Unsupported`, `-16 → Protocol`, `_ → Protocol`
- Public API signatures unchanged
- Exception types unchanged
- ABI marshaling unchanged
- Resource ownership unchanged
- CDC state transitions unchanged
- Transactional behavior unchanged
- Disposal and cleanup unchanged
- Native library selection unchanged (only the pin changes)

## Remaining MGT-2/G18 Obligations

| Obligation | Status | Owner |
|---|---|---|
| MGT-2 — Exact pairing compatibility qualification | PENDING | Subsequent commission |
| G18 — Experimental unchanged-managed-suite execution | PENDING (deferred from native assurance) | Subsequent commission |
| Linux x64 native-managed pairing | NOT YET EXECUTED | Subsequent commission |
| macOS arm64 native-managed pairing | NOT YET EXECUTED | Subsequent commission |
| Full regression on all platforms | NOT YET EXECUTED | Subsequent commission |

## Known Limitations

| ID | Description |
|---|---|
| NCA-L-01 | Cross-host binary non-reproducibility — native library hash differs across hosts |
| NCA-L-02 | Only win-x64 native artifact built locally; Linux/macOS from predecessor hosted evidence |
| NCA-L-03 | 5 native-dependent unit tests skipped (require native library staging) |

## Evidence Locations

| Evidence | Location |
|---|---|
| Native assurance evidence | `docs/evidence/LATTICEDB-CDC-NATIVE-CONTRACT-INDEPENDENT-ASSURANCE-01/` (native fork) |
| Managed adaptation evidence | `docs/evidence/LATTICEDBSHARP-CDC-S03-G03-NATIVE-COMPATIBILITY-AND-FINAL-QUALIFICATION-01/` (this commission) |
| SHA256SUMS | `artifacts/SHA256SUMS.txt` (this commission) |
| Machine-readable results | `artifacts/*.json` (this commission) |