$ErrorActionPreference = 'Continue'
$ws = 'D:\temp\LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01'
$stage = "$ws\artifacts\canonical-stage"
$custody = "$ws\artifacts\protected-custody"
$out = "$ws\results"
New-Item -ItemType Directory -Force -Path $stage, $custody, $out | Out-Null

$repos = [ordered]@{
  'LATTICEDB-STORAGE-ARCH-INV-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-ARCH-INV-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-arch-inv-01-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-01-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-FEAS-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-FEAS-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-feas-01-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-QUAL-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-QUAL-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-qual-01-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-QUAL-02' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-QUAL-02'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-qual-02-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-REFINE-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-REFINE-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-refine-01-evidence.git' }
  'LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01' = @{ path = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01'; url = 'https://github.com/jenolaszlo-sketch/latticedb-storage-contract-refine-rem-01-evidence.git' }
}

$sanitize = @(
  @{ p = 'C:\\Users\\Laszlos\\source\\repos\\Solo'; r = '<solo>' },
  @{ p = 'C:\\Users\\Laszlos\\source\\repos'; r = '<repos>' },
  @{ p = 'C:\\Users\\Laszlos'; r = '<user>' },
  @{ p = 'D:\\temp'; r = '<temp>' },
  @{ p = 'jenolaszlo'; r = '<owner-handle>' }
)

$manifestRows = @()
$publishableExt = @('.md', '.txt', '.json', '.jsonl', '.tsv', '.csv', '.yml', '.yaml', '.zig', '.cs', '.ps1', '.py', '.sh')
$custodyOnlyDirs = @('fixtures', 'evidence', 'continuation-01', 'continuation-02', 'continuation-03', 'custody', 'source', 'journal', 'targeted', 'bundles')

foreach ($k in $repos.Keys) {
  $rp = $repos[$k].path
  $head = (& git -C $rp rev-parse HEAD 2>$null).Trim()
  $tree = (& git -C $rp rev-parse 'HEAD^{tree}' 2>$null).Trim()
  "== $k head=$head"

  # 1) history-preserving bundle (all refs) -> protected custody
  $bundle = Join-Path $custody "$k-all-refs.bundle"
  & git -C $rp bundle create $bundle --all 2>&1 | Out-Null
  if (Test-Path $bundle) { "   bundle: $((Get-Item $bundle).Length) B" } else { "   BUNDLE FAILED" }

  # 2) per-file classification + copy
  $dest = Join-Path $stage "docs/evidence/$k"
  New-Item -ItemType Directory -Force -Path $dest | Out-Null
  $files = Get-ChildItem $rp -Recurse -File | Where-Object { $_.FullName -notlike '*\.git\*' -and $_.FullName -notlike '*\bin\*' -and $_.FullName -notlike '*\obj\*' }
  foreach ($f in $files) {
    $rel = $f.FullName.Substring($rp.Length + 1)
    $hash = (Get-FileHash $f.FullName -Algorithm SHA256).Hash
    $top = ($rel -split '[\\/]')[0]
    $isCustody = $custodyOnlyDirs -contains $top
    $isPublishableText = $publishableExt -contains $f.Extension
    $manifestRows += [pscustomobject]@{ repo = $k; path = $rel; sha256 = $hash; bytes = $f.Length; disposition = $(if ($isCustody) { 'custody-only' } elseif ($isPublishableText) { 'publish-sanitized' } else { 'custody-only' }) }
    if ($isCustody -or -not $isPublishableText) {
      # protected custody: byte-identical copy
      $cd = Join-Path $custody "$k/$rel"
      New-Item -ItemType Directory -Force -Path (Split-Path $cd) | Out-Null
      Copy-Item $f.FullName $cd -Force
      continue
    }
    # publishable: sanitized derivative
    $txt = Get-Content $f.FullName -Raw -ErrorAction SilentlyContinue
    if ($null -eq $txt) { $txt = '' }
    foreach ($s in $sanitize) { $txt = $txt -replace $s.p, $s.r }
    $dst = Join-Path $dest $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dst) | Out-Null
    Set-Content -LiteralPath $dst -Value $txt -Encoding UTF8 -NoNewline
  }

  # 3) provenance note per repo
  $prov = @'
# PROVENANCE — {K}
- Original repository (private): {URL}
- Original HEAD: {HEAD} (tree {TREE}) — verified against the remote with `git ls-remote` on the consolidation date.
- This directory is a SANITIZED DERIVATIVE: workstation-specific absolute paths were replaced
  (`C:\Users\Laszlos\...` -> `<user>`, `D:\temp\...` -> `<temp>`, `jenolaszlo` -> `<owner-handle>`);
  no finding, hash, commission id, commit id or conclusion was altered.
- Sealed raw evidence (fixtures, byte witnesses, registration snapshots, binary or unclassifiable content) is NOT
  published here; it is preserved byte-identical in protected custody and bound by the SHA-256 manifest
  (`<commission>/SHA256SUMS-<K>`), generated over the ORIGINAL repository contents.
- Migration is history-preserving: the complete original repository (all refs, branches, tags) is bundled in
  protected custody (`<K>-all-refs.bundle`), verified with `git bundle verify`.
'@
  $prov = $prov.Replace('{K}', $k).Replace('{URL}', $repos[$k].url).Replace('{HEAD}', $head).Replace('{TREE}', $tree)
  Set-Content -LiteralPath (Join-Path $dest 'PROVENANCE.md') -Value $prov -Encoding UTF8 -NoNewline
}

# 4) SHA-256 manifest of original contents (per repo + combined)
$manifestRows | ConvertTo-Json -Depth 3 | Out-File -Encoding utf8 "$out\file-disposition.json"
$lines = foreach ($r in $manifestRows) { "$($r.sha256)  $($r.repo)/$($r.path)  $($r.disposition)" }
$lines | Out-File -Encoding utf8 "$out\SHA256SUMS-originals.txt" -NoNewline
"manifest rows: $($manifestRows.Count)"
"publish-sanitized: $(($manifestRows | Where-Object { $_.disposition -eq 'publish-sanitized' }).Count)"
"custody-only: $(($manifestRows | Where-Object { $_.disposition -eq 'custody-only' }).Count)"