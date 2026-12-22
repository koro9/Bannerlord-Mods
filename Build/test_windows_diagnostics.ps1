#requires -Version 5.1
# Downloads only the two pinned archives. Never runs either DLL or a game.
param([string]$OfflineDist)
$ErrorActionPreference = 'Stop'
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('Bannerlord mock ' + [guid]::NewGuid().ToString('N'))
$checker = Join-Path $PSScriptRoot '../Tools/Test-Bannerlord.ps1'
$install = Join-Path $testRoot 'Mount & Blade II Bannerlord'
$data = Join-Path $testRoot 'data'
function Assert-Report([string]$Report, [string]$Pattern) {
    if ($Report -notmatch $Pattern) { throw "Missing $Pattern in $Report" }
}
function Get-Report { (& $checker -GameRoot $install -DataRoot $data) -join [Environment]::NewLine }
foreach ($folder in @('logs','crashes/fixture')) {
    New-Item -ItemType Directory -Path (Join-Path $data $folder) -Force | Out-Null
}
New-Item -ItemType Directory -Path (Join-Path $install 'Modules/Native') -Force | Out-Null
Set-Content -LiteralPath (Join-Path $install 'Modules/Native/SubModule.xml') -Value '<Module><Version value="v1.5.7.125802"/></Module>' -Encoding UTF8
$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '../compatibility.json') | ConvertFrom-Json
foreach ($tag in @('DynastyBranches-v0.3.1-bl1.5.7','MilitaryIntel-v0.1.0-bl1.5.7')) {
    $release = $manifest.releases | Where-Object { $_.tag -ceq $tag }
    $name = $tag.Replace('-bl','-BL') + '.zip'
    $zip = Join-Path $testRoot $name
    if ($OfflineDist) { Copy-Item -LiteralPath (Join-Path $OfflineDist $name) -Destination $zip }
    else {
        $url = "https://github.com/koro9/Bannerlord-Mods/releases/download/$tag/$name"
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zip -TimeoutSec 60
    }
    if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $release.sha256) { throw 'Unexpected ZIP' }
    Expand-Archive -LiteralPath $zip -DestinationPath $install -Force
}
Set-Content -LiteralPath (Join-Path $data 'logs/rgl_log_1.txt') -Value 'not-for-report System.IO.FileLoadException: 0x80131515 MilitaryIntelPanel'
Set-Content -LiteralPath (Join-Path $data 'crashes/fixture/stack.txt') -Value 'not-for-report System.MissingMethodException DynastyBranches.Entry'
$report = Get-Report
Assert-Report $report 'Native=v1\.5\.7\.125802'
Assert-Report $report '0x80131515'
Assert-Report $report 'MissingMethodException'
if ($report -match 'not-for-report' -or ([regex]::Matches($report, '\] MATCH ')).Count -ne 5) { throw $report }
$ml = Join-Path $install 'Modules/MilitaryIntel'
$fixedManifest = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'fixtures/MilitaryIntel-launcher-fix.xml')).Replace("`r`n", "`n")
[IO.File]::WriteAllText((Join-Path $ml 'SubModule.xml'), $fixedManifest, [Text.UTF8Encoding]::new($false))
Assert-Report (Get-Report) 'MATCH_LAUNCHER_FIX SubModule.xml'
Move-Item -LiteralPath (Join-Path $ml 'GUI/Prefabs/MilitaryIntelPanel.xml') -Destination $testRoot
# Use a dummy fixture for the alternate data stream test, never mark a real DLL.
$dll = Join-Path $ml 'bin/Win64_Shipping_Client/MilitaryIntel.dll'
Move-Item -LiteralPath $dll -Destination $testRoot
Set-Content -LiteralPath $dll -Value 'mock file'
if ($env:OS -eq 'Windows_NT') {
    Set-Content -LiteralPath $dll -Stream Zone.Identifier -Value "[ZoneTransfer]`r`nZoneId=3"
}
$report = Get-Report
Assert-Report $report 'DIFFERENT_FROM_REFERENCE bin/Win64_Shipping_Client/MilitaryIntel.dll'
Assert-Report $report 'MISSING GUI/Prefabs/MilitaryIntelPanel.xml'
if ($env:OS -eq 'Windows_NT') { Assert-Report $report 'WINDOWS_ZONE=3' }
Move-Item -LiteralPath (Join-Path $ml 'SubModule.xml') -Destination $testRoot
Assert-Report (Get-Report) 'MANIFEST_MISSING'
'Installed-file, missing-file, modified-file and log-filter checks passed.'
