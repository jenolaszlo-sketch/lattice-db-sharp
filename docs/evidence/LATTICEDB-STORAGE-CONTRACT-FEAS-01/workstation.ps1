param([ValidateSet("ADMIT","MODEL","RECOVER")]$Job,[ValidateSet("Prepare","Run","Close")]$Action)
$ErrorActionPreference="Stop"
$root=$PSScriptRoot
$id="LATTICEDB-STORAGE-CONTRACT-FEAS-01-$Job"
$tool='D:\workstation-ops\workstation-toolkit\toolkit\WorkspaceLifecycle.ps1'
$scratch="<temp>\$id"
$archive=Join-Path $root "evidence/workstation/$Job"
if ($Job -eq "RECOVER") { $archive="D:\workstation-ops\workstation-toolkit\state\receipts\$id" }
function Invoke-Mode($Mode,$Options) {
    $out=& $tool -Mode $Mode -Id $id @Options
    $code=$LASTEXITCODE
    $value=$out | ConvertFrom-Json
    if(!$value -or $value.status -eq "Incomplete"){throw ($out -join " ")}
    if($Mode -eq "Preflight" -and !$value.allowed){throw ($out -join " ")}
    if ($Mode -eq "Run" -and ($value.state -ne "Completed" -or $value.accountingStatus -ne "Complete")){throw ($out -join " ")}
    if($Job -ne "RECOVER" -or $Mode -in 'Seal','Reconcile') {
        [IO.Directory]::CreateDirectory($archive) | Out-Null
        $out | Set-Content -LiteralPath (Join-Path $archive "$Mode.json") -Encoding utf8NoBOM
    }
    Write-Output $out
}
switch($Action){
    Prepare {
        if (!(Test-Path -LiteralPath "D:\workstation-ops\workstation-toolkit\state\receipts\$id")) { Invoke-Mode Register @{Manifest=(Join-Path $root "registration/$Job.json")} }
        Invoke-Mode Preflight @{}
        Invoke-Mode Prepare @{}
    }
    Run {
        $script=@{ADMIT="admission.py";MODEL="run_models.py";RECOVER="recover.py"}[$Job]
        Invoke-Mode Run @{Executable="C:\Python314\python.exe";Arguments=@("-B",(Join-Path $root $script),$scratch)}
    }
    Close {
        $receipts="D:\workstation-ops\workstation-toolkit\state\receipts\$id"
        $result=Get-ChildItem -LiteralPath $receipts -Filter '*.result.json' | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        $run=(Get-Content -Raw -LiteralPath $result.FullName | ConvertFrom-Json).run
        $files=@("$run.result.json","$run.stdout.txt","$run.stderr.txt")
        Invoke-Mode Seal @{Files=$files}
        Invoke-Mode Reconcile @{}
        if($Job -ne "RECOVER"){foreach($file in $files){Copy-Item -LiteralPath (Join-Path $receipts $file) -Destination $archive}}
    }
}
