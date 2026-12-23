# OCA-D05 — Native Dependency Reproducibility Assessment

## Git Reference Normalization Verification

### Correction Applied (Commit 6089f0f)
File: eng/Build-Native.ps1

Before:
```powershell
& git clone --branch $manifest.reference --depth 1 $manifest.repository $sourceDirectory | Out-Host
```
Where `$manifest.reference` = `refs/tags/v0.19.0-cdc-enrollment-fix`

After:
```powershell
$cloneRef = $manifest.reference
if ($cloneRef -match '^refs/tags/(.+)$') {
    $cloneRef = $matches[1]
}
& git clone --branch $cloneRef --depth 1 $manifest.repository $sourceDirectory | Out-Host
```

### Verification Results
1. **Reference normalized correctly**: YES — `refs/tags/v0.19.0-cdc-enrollment-fix` → `v0.19.0-cdc-enrollment-fix` (bare tag name accepted by `git clone --branch`)
2. **Tag resolves to exact qualified native commit**: YES — tag resolves to 461d4e5b1b2f4ffe40026e836589932d6994a627 (verified via `git ls-remote --tags` in Verify-UpstreamManifest step and confirmed by asset manifests)
3. **Native build verifies actual checked-out commit**: YES — Build-Native.ps1 line 122-126 runs `git rev-parse HEAD` and throws if `$sourceCommit -cne $manifest.commit`
4. **Unexpected tag resolution detected**: YES — mismatch between resolved commit and manifest.commit throws a terminating error
5. **Build fails safely on revision mismatch**: YES — `throw` terminates with exit code 1
6. **Asset manifest records actual resolved revision**: YES — asset.json records `upstreamCommit: 461d4e5b1b2f4ffe40026e836589932d6994a627` (the actual resolved commit, not merely the requested reference)
7. **Other reference forms remain valid**: YES — commit SHAs and branch names pass through unchanged (no `refs/tags/` prefix to strip)

### Reproducibility Conclusion
The native dependency is reproducible from source given:
- Repository: https://github.com/jenolaszlo-sketch/latticedb.git
- Tag: v0.19.0-cdc-enrollment-fix (resolves to 461d4e5b1b2f4ffe40026e836589932d6994a627)
- Zig: 0.16.0
- Build flags: -Dtarget=<target> -Doptimize=ReleaseFast -Dmanaged-cdc=true -j1 -Dcdc-build-id=<build-id>

Binary hash non-reproducibility across hosts (FAIQ-F-03) is a documented non-blocking observation — the build-ID binds identical inputs, and runtime identity is verified via the embedded build ID (NW-12/NWC ABI test).

## Gate Obligations Addressed
OCA-G02 (exact native-managed successor identity established): SATISFIED — tag normalization verified, commit resolution verified
OCA-G07 (native dependency reproducibility assessed): SATISFIED — reproducibility constraints documented, binary non-reproducibility classified as non-blocking observation
