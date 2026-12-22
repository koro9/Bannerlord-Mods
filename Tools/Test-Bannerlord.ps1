#requires -Version 5.1
# Read-only. No assembly loading, registry edits, uploads, save reads or game launches.
[CmdletBinding()]
param([string]$GameRoot, [string]$DataRoot)

$ErrorActionPreference = 'Stop'
$windowsHost = $env:OS -eq 'Windows_NT'
$target = 'v1.5.7.125802'
$expected = @{
    DynastyBranches = @{
        Version = 'v0.3.1'
        Files = @{
            'SubModule.xml' = '2f1e34fdf3d05f4236291c8eaab5f83914cc15609fcc85e2e1aaaeea561ad52c'
            'bin/Win64_Shipping_Client/DynastyBranches.dll' = 'de9b74d892d5989034244c4d1ebc5225ad47873c5aa73d6617c3bef5342c4142'
        }
    }
    MilitaryIntel = @{
        Version = 'v0.1.0'
        FixedManifest = '5dc38ea911318888b00ac8789e1b7603589dacf34da085bc3511a456da89597f'
        Files = @{
            'SubModule.xml' = '0589c0bf98350d0bff81dfba0a2272e0fed8e1516831f600f86c500028d25104'
            'bin/Win64_Shipping_Client/MilitaryIntel.dll' = 'd4a40f091596c9987476d4e603747505adb813af099d05c09378c923f9dac9d2'
            'GUI/Prefabs/MilitaryIntelPanel.xml' = '3d2df85132674befd29fcc1384571194032f671d2f9ed5a3fde33cc6757a76a4'
        }
    }
}

function Find-BannerlordSteamRoot {
    if (!$windowsHost) { return }
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if (!$steam) { return }
    $libraries = @($steam)
    $manifest = Join-Path $steam 'steamapps/libraryfolders.vdf'
    if (Test-Path -LiteralPath $manifest -PathType Leaf) {
        foreach ($line in (Get-Content -LiteralPath $manifest -Encoding UTF8)) {
            if ($line -match '^\s*"path"\s+"([A-Za-z]:[^"]+)"') {
                $libraries += $Matches[1].Replace('\\','\')
            }
        }
    }
    foreach ($lib in ($libraries | Select-Object -Unique)) {
        $game = Join-Path $lib 'steamapps/common/Mount & Blade II Bannerlord'
        if (Test-Path -LiteralPath (Join-Path $game 'Modules/Native/SubModule.xml') -PathType Leaf) { $game }
    }
}

function Get-ManifestVersion([string]$Path) {
    $xml = New-Object System.Xml.XmlDocument
    $xml.XmlResolver = $null
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.CloseInput = $true
    $settings.DtdProcessing = [Xml.DtdProcessing]::Prohibit
    $reader = [Xml.XmlReader]::Create([IO.File]::OpenRead($Path), $settings)
    try { $xml.Load($reader); $xml.SelectSingleNode('/Module/Version').GetAttribute('value') }
    finally { $reader.Dispose() }
}

function Test-ModuleFiles([string]$Modules, [string]$Id) {
    $base = Join-Path $Modules $Id
    $release = $expected[$Id]
    $manifest = Join-Path $base 'SubModule.xml'
    if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) {
        "[$Id] MANIFEST_MISSING - check extraction depth or a renamed folder"
        return
    }
    try { $version = Get-ManifestVersion $manifest }
    catch { "[$Id] MANIFEST_INVALID"; $version = '?' }
    "[$Id] installed=$version reference=$($release.Version)"
    foreach ($name in ($release.Files.Keys | Sort-Object)) {
        $file = Join-Path $base $name
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { "[$Id] MISSING $name"; continue }
        try {
            $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
            if ($hash -eq $release.Files[$name]) { "[$Id] MATCH $name" }
            elseif ($name -eq 'SubModule.xml' -and $hash -eq $release.FixedManifest) {
                "[$Id] MATCH_LAUNCHER_FIX $name"
            }
            else { "[$Id] DIFFERENT_FROM_REFERENCE $name" }
            if ($windowsHost -and $name.EndsWith('.dll')) {
                $streams = @(Get-Item -LiteralPath $file -Stream '*' -ErrorAction Stop)
                if ($streams.Stream -contains 'Zone.Identifier') {
                    $zone = Get-Content -LiteralPath $file -Stream Zone.Identifier -ErrorAction Stop
                    if (($zone -join ' ') -match 'ZoneId\s*=\s*([0-9]+)') { "[$Id] WINDOWS_ZONE=$($Matches[1])" }
                    else { "[$Id] WINDOWS_ZONE=unknown" }
                } else { "[$Id] NO_ZONE_STREAM" }
            }
        } catch { "[$Id] CHECK_INCOMPLETE $name $($_.Exception.GetType().Name)" }
    }
}

function Show-LogHints([string]$Root) {
    # Only emit fixed tokens. A module name in a log is not proof of fault.
    $logs = Join-Path $Root 'logs'
    $crashes = Join-Path $Root 'crashes'
    $folders = @($logs)
    $folders += @(Get-ChildItem -LiteralPath $crashes -Directory -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 2 -ExpandProperty FullName)
    $pattern = '(?i)\b(DynastyBranches|MilitaryIntel(?:Panel)?|0x80131515|0x8007007e|0x8007000b|0xc0000005|FileLoadException|FileNotFoundException|MissingMethodException|MissingFieldException|TypeLoadException|ReflectionTypeLoadException|BadImageFormatException|NullReferenceException|XmlException|AccessViolationException|TargetInvocationException|Could not load file or assembly|Failed to load module|Cannot load|Unhandled exception)\b'
    $found = 0
    foreach ($folder in $folders) {
        $files = @(Get-ChildItem -LiteralPath $folder -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match '^(rgl_log.*|stack|exception.*|crash.*|dump.*|module_list)\.(txt|log|xml|json)$' } |
            Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 6)
        foreach ($file in $files) {
            $found++
            $kind = if ($folder -eq $logs) { 'LOG' } else { 'CRASH' }
            $stamp = $file.LastWriteTimeUtc.ToString('yyyy-MM-dd HH:mm:ssZ')
            try {
                $lines = Get-Content -LiteralPath $file.FullName -Tail 2000 -Encoding UTF8 -ErrorAction Stop
                $tokens = @([regex]::Matches(($lines -join ' '), $pattern) |
                    ForEach-Object { $_.Value } | Sort-Object -Unique)
                "[$kind $stamp] signals=$($tokens -join ', ')"
            } catch { "[$kind $stamp] UNREADABLE" }
        }
    }
    if (!$found) { '[LOG] No recent matching text logs found in the selected data root' }
}

"Bannerlord read-only check. Expected Windows Win64_Shipping_Client, $target"
if (!$GameRoot) {
    $roots = @(Find-BannerlordSteamRoot | Sort-Object -Unique)
    if ($roots.Count -eq 1) { $GameRoot = $roots[0] }
}
if ($GameRoot -and (Test-Path -LiteralPath (Join-Path $GameRoot 'Modules/Native/SubModule.xml') -PathType Leaf)) {
    $modules = Join-Path $GameRoot 'Modules'
    $bin = Join-Path $GameRoot 'bin/Win64_Shipping_Client'
    try { "[Game] Native=$(Get-ManifestVersion (Join-Path $modules 'Native/SubModule.xml'))" }
    catch { '[Game] Native manifest unreadable' }
    foreach ($name in @('Bannerlord.exe','TaleWorlds.Core.dll','TaleWorlds.MountAndBlade.dll')) {
        $item = Get-Item -LiteralPath (Join-Path $bin $name) -ErrorAction SilentlyContinue
        if ($item) { "[Game] $name file version=$($item.VersionInfo.FileVersion)" }
        else { "[Game] NOT_FOUND Win64_Shipping_Client/$name" }
    }
    foreach ($key in ($expected.Keys | Sort-Object)) { Test-ModuleFiles $modules $key }
} else { '[Game] Root not identified uniquely. Supply -GameRoot pointing to the folder containing Modules and bin.' }
if (!$DataRoot -and $env:ProgramData) { $DataRoot = Join-Path $env:ProgramData 'Mount and Blade II Bannerlord' }
if ($DataRoot) { Show-LogHints $DataRoot }
