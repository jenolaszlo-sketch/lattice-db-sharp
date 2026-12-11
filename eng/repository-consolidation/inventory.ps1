$ErrorActionPreference = 'Continue'
$out = 'D:\temp\LATTICEDBSHARP-REPOSITORY-CONSOLIDATION-01\results'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$rows = @()
$repos = [ordered]@{
  'LATTICEDB-STORAGE-ARCH-INV-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-ARCH-INV-01'
  'LATTICEDB-STORAGE-CONTRACT-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-01'
  'LATTICEDB-STORAGE-CONTRACT-FEAS-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-FEAS-01'
  'LATTICEDB-STORAGE-CONTRACT-QUAL-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-QUAL-01'
  'LATTICEDB-STORAGE-CONTRACT-QUAL-02' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-QUAL-02'
  'LATTICEDB-STORAGE-CONTRACT-REFINE-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-REFINE-01'
  'LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01' = 'C:\Users\Laszlos\source\repos\Solo\LATTICEDB-STORAGE-CONTRACT-REFINE-REM-01'
}
foreach ($k in $repos.Keys) {
  $p = $repos[$k]
  if (-not (Test-Path $p)) { $rows += [pscustomobject]@{ repo = $k; state = 'MISSING' }; continue }
  $head = & git -C $p rev-parse HEAD 2>$null
  $branch = & git -C $p branch --show-current 2>$null
  $remote = (& git -C $p remote -v 2>$null | Select-Object -First 1)
  $remoteHead = (& git -C $p rev-parse 'refs/remotes/origin/HEAD' 2>$null)
  $unpublished = @(& git -C $p log --oneline 'origin/HEAD..HEAD' 2>$null | Where-Object { $_ })
  $unpublishedRemoteOnly = @(& git -C $p log --oneline 'HEAD..origin/HEAD' 2>$null | Where-Object { $_ })
  $branches = @(& git -C $p branch -a 2>$null | Where-Object { $_ })
  $tags = @(& git -C $p tag --list 2>$null | Where-Object { $_ })
  $dirty = & git -C $p status --porcelain 2>$null
  $commits = & git -C $p rev-list --count HEAD 2>$null
  $rows += [pscustomobject]@{
    repo = $k; path = $p; head = $head; branch = $branch; remote = $remote
    remoteHead = $remoteHead; commits = $commits
    localAheadOfRemote = $unpublished.Count; remoteAheadOfLocal = $unpublishedRemoteOnly.Count
    unpublishedCommits = ($unpublished -join ' | ')
    branches = ($branches -join ' ; '); tags = ($tags -join ' ; ')
    dirtyFiles = @($dirty).Count; dirtyDetail = (($dirty | Select-Object -First 5) -join ' ; ')
  }
}
$rows | ConvertTo-Json -Depth 4 | Out-File -Encoding utf8 "$out\evidence-repo-inventory.json"
$rows | ForEach-Object { "$($_.repo) head=$($_.head) ahead=$($_.localAheadOfRemote) behind=$($_.remoteAheadOfLocal) dirty=$($_.dirtyFiles) :: $($_.dirtyDetail)" }