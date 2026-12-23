$m = Get-Content D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01\manifest.json -Raw | ConvertFrom-Json -AsHashtable
$m.workspace = 'D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01'
$m | ConvertTo-Json -Depth 16 | Out-File -Encoding utf8 D:\temp\LATTICEDBSHARP-CDC-S03-G03-FINAL-ACCEPTANCE-AND-INDEPENDENT-QUALIFICATION-01\manifest.json
Write-Output 'Manifest updated with correct workspace path'