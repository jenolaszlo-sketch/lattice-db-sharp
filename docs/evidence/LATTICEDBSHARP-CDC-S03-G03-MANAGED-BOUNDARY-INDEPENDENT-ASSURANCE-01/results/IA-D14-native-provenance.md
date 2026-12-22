# IA-D14 Native artifact provenance and hash inventory (independent assurance rebuild)

## Source revision
- Native repository: jenolaszlo-sketch/latticedb
- Governing revision: 684fd053c11a349ed283dcec2f459540e1c9cfb7
- Matches S01/G01 governing revision 684fd053c11a349ed283dcec2f459540e1c9cfb7: True
- Working tree clean at build time: yes (verified via git status --porcelain)

## Toolchain
- Zig version: 0.16.0
- Zig archive (win-x64) SHA-256: 68659EB5F1E4EB1437A722F1DD889C5A322C9954607F5EDCF337BC3684A75A7E
- Pinned manifest SHA-256 (native/zig-toolchains.json win-x64): 68659eb5f1e4eb1437a722f1dd889c5a322c9954607f5edcf337bc3684a75a7e
- Match: True

## Build configuration
- Command: zig build shared -Dtarget=x86_64-windows-gnu -Doptimize=ReleaseFast -Dmanaged-cdc=true -Dcdc-build-id=aaaa...(64) -j1
- Profile: managed-cdc (enables lattice_cdc_*_v1 exports via comptime block)

## Independent rebuild artifact
- Path: C:\temp\lattice-cdc-investigation\native-repo\zig-out\bin\lattice.dll
- Size: 3372032 bytes
- SHA-256: DBD8B2F2F4EDBB984DBF6730704BC26BC2BB31DC3F2521B154F9D8C86131A1E9
- Note: This is an INDEPENDENT assurance rebuild (distinct build id from the predecessor's). The predecessor investigation artifact had SHA-256 5E09EB9771CFD20AC55E2D512828DC0F106AAD5CF86415D16DC4E0480B76171A (build id 1111...); the hosted run 50860938197 built its own per-job artifacts via Build-Native.ps1.

## Export verification
- CDC exports verified present via CdcAbiTests (Native_library_loads_and_exports_cdc_v1_symbols, Native_cdc_capabilities_report_v1_features) executed against this artifact: PASS
