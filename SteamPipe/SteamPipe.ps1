[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Variant,
    [ValidateSet('Check','Preview','Upload')][string]$Mode = 'Check',
    [ValidateSet('Windows','MacOS','Both')][string]$Platform = 'Windows',
    [string]$Build
)

$ErrorActionPreference = 'Stop'
$localDir = Join-Path $PSScriptRoot 'local'
$settings = Join-Path $localDir 'settings.json'
if (!(Test-Path -LiteralPath $settings)) {
    New-Item -ItemType Directory -Force -Path $localDir | Out-Null
    Copy-Item "$PSScriptRoot/settings.example.json" $settings
}
$config = Get-Content -LiteralPath $settings -Raw -Encoding UTF8 | ConvertFrom-Json
$label = $Variant
if ($Variant -notin 'Demo','Full') {
    if ($Build -or $Platform -ne 'Windows') { throw 'Use Full or Demo for -Build or other platforms.' }
    $Build = switch ($Variant) {
        'FullFinal'   { 'Builds/Win/final/Reflections in Amber' }
        'FullProfile' { 'Builds/Win/profile/Reflections in Amber' }
        default       { $Variant }
    }
    if (![IO.Path]::IsPathRooted($Build)) { $Build = Join-Path (Split-Path $PSScriptRoot) $Build }
    $Build = (Get-Item -LiteralPath $Build).FullName
    # The legacy builds have identical executable names for Demo and Full.
    $Variant = switch (Split-Path $Build -Leaf) {
        'Reflections in Amber'      { 'Full' }
        'Reflections in Amber Demo' { 'Demo' }
        default { throw 'Cannot determine variant. Use Full or Demo with -Build.' }
    }
    $label = $Variant
    if ($Build -match '[\\/](final|profile)[\\/]Reflections in Amber( Demo)?$') {
        $label += " $($Matches[1])"
    }
}
$demo = $Variant -eq 'Demo'
$appId = if ($demo) { 3580180 } else { 3562420 }
$defaultPlayer = if ($demo) { 'ReflectionOfAmberDemo' } else { 'ReflectionOfAmber' }
if ($Platform -eq 'Both' -and $Build) { throw 'For Both, configure paths in settings.json.' }
$targets = if ($Platform -eq 'Both') { 'Windows','MacOS' } else { $Platform }
$output = "$localDir\output\$appId"
New-Item -ItemType Directory -Force -Path $output | Out-Null
$depots = foreach ($target in $targets) {
    $item = $config.$Variant.$target
    $depot = [string]$item.DepotId
    $path = if ($Build) { $Build } else { $item.Build }
    if (![IO.Path]::IsPathRooted($path)) { $path = Join-Path (Split-Path $PSScriptRoot) $path }
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw "Build missing: $path" }
    $root = (Get-Item -LiteralPath $path).FullName
    $player = $defaultPlayer
    $mac = $target -eq 'MacOS'
    if (!$mac -and (Test-Path -LiteralPath "$root/Reflections in Amber.exe")) {
        $leaf = Split-Path $root -Leaf
        if (($leaf -eq 'Reflections in Amber Demo' -and !$demo) -or
            ($leaf -eq 'Reflections in Amber' -and $demo)) { throw "Folder does not match $Variant." }
        $player = 'Reflections in Amber'
    }
    $required = if ($mac) {
        "$player.app/Contents/Info.plist", "$player.app/Contents/MacOS/$player", "$player.app/Contents/Resources/Data/globalgamemanagers"
    } else {
        "$player.exe", 'UnityPlayer.dll', "${player}_Data/globalgamemanagers"
    }
    foreach ($file in $required) {
        if (!(Test-Path -LiteralPath "$root/$file" -PathType Leaf)) { throw "Missing $file in $root" }
    }
    Write-Host "$Mode $Variant $target | App $appId | Depot $depot | $root"
    if ($root -match 'not[ _-]steam' -and $Mode -ne 'Check') { throw 'Select a STEAM_GAME profile build.' }

    # Recursive mappings also cover nested Unity diagnostics and backups.
    $skipFolder = 'BackUpThisFolder|DontShip|DoNotShip|BurstDebugInformation'
    $exclusions = [System.Collections.Generic.List[string]]::new()
    $mappings = foreach ($entry in Get-ChildItem -LiteralPath $root -Force) {
        if ($mac -and $entry.Name -ne "$player.app") { continue }
        if (($entry.PSIsContainer -and $entry.Name -match $skipFolder) -or
            $entry.Name -match '^steam_appid\.txt$|\.pdb$') {
            Write-Host "Skip $($entry.Name)"
            continue
        }
        $source = $entry.Name
        $destination = '.'
        if ($entry.PSIsContainer) {
            foreach ($dir in Get-ChildItem -LiteralPath $entry.FullName -Directory -Recurse -Force) {
                if ($dir.Name -match $skipFolder) {
                    $relative = $dir.FullName.Substring($root.Length + 1)
                    Write-Host "Skip $relative"
                    $exclusions.Add('    "FileExclusion" "' + $relative + '\*"')
                }
            }
            $destination = "$source\"
            $source += '\*'
        }
        Write-Host "Include $source"
        @"
    "FileMapping"
    {
        "LocalPath" "$source"
        "DepotPath" "$destination"
        "Recursive" "$([int]$entry.PSIsContainer)"
    }
"@
    }
    if ($depot -notmatch '^[1-9][0-9]*$') {
        if ($Mode -eq 'Check') { Write-Warning "Set $Variant.$target.DepotId in $settings"; continue }
        throw "Set $Variant.$target.DepotId in $settings"
    }
    $depotFile = "depot-$appId-$target-$Mode.vdf"
    $content = @"
"DepotBuild"
{
    "DepotID" "$depot"
    "ContentRoot" "$root"
$($mappings -join "`r`n")
$($exclusions -join "`r`n")
    "FileExclusion" "*.pdb"
    "FileExclusion" "steam_appid.txt"
}
"@
    [IO.File]::WriteAllText("$localDir\$depotFile", $content)
    "        `"$depot`" `"$depotFile`""
}
if (@($depots).Count -ne @($targets).Count) { return }
$preview = [int]($Mode -ne 'Upload')
$vdf = "$localDir\$appId-$Platform-$Mode.vdf"
$scriptText = @"
"AppBuild"
{
    "AppID" "$appId"
    "Desc" "$label $Platform $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
    "Preview" "$preview"
    "BuildOutput" "$output"
    "Depots"
    {
$($depots -join "`r`n")
    }
}
"@
[IO.File]::WriteAllText($vdf, $scriptText)
Write-Host "Generated $vdf"
if ($Mode -eq 'Check') { return }
$steam = "$localDir\steamcmd\steamcmd.exe"
if (!(Test-Path -LiteralPath $steam)) { throw "Install SteamCMD at $steam (see BUILDING.md)" }
$userName = $config.Username
if (!$userName) { $userName = Read-Host 'Steam account name' }
if ($userName -notmatch '^[a-zA-Z0-9_]+$') { throw 'Invalid Steam account name.' }
Push-Location (Split-Path $steam)
try {
    & $steam '+login' $userName '+run_app_build' $vdf '+quit'
    if ($LASTEXITCODE -ne 0) { throw "SteamCMD exit code $LASTEXITCODE. Check $output and steamcmd/logs." }
} finally {
    Pop-Location
}
