$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../Assets/ReflectionOfAmber/Scripts/Editor/GameBuildGit.cs'
if (!(Test-Path $source)) { throw 'Testable Git source-state detector is not implemented.' }
Add-Type -Path $source
$fixture = Join-Path ([IO.Path]::GetTempPath()) ('GameBuildGit-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
function Git-Fixture { & git -C $fixture @args | Out-Null; if ($LASTEXITCODE -ne 0) { throw "git failed: $args" } }
function Assert-Dirty($expected, $name) {
    $actual = [ReflectionOfAmber.Scripts.Editor.GameBuildGit]::HasSourceChanges($fixture)
    if ($actual -ne $expected) { throw "$name expected dirty=$expected but got $actual" }
}
Git-Fixture init --quiet
New-Item -ItemType Directory -Force "$fixture/Assets/AddressableAssetsData/Windows", "$fixture/Assets/StreamingAssets", "$fixture/ProjectSettings", "$fixture/Assets/Scripts" | Out-Null
Set-Content "$fixture/Assets/Scripts/Game.cs" '// original'
Set-Content "$fixture/ProjectSettings/ProjectSettings.asset" 'bundleVersion: 0.9.91'
Set-Content "$fixture/Assets/AddressableAssetsData/Windows/addressables_content_state.bin" 'old state'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m baseline
Assert-Dirty $false 'clean repository'
Set-Content "$fixture/ProjectSettings/ProjectSettings.asset" 'bundleVersion: 0.9.92'
Set-Content "$fixture/ProjectSettings/GameBuildVersion.json" '{}'
Assert-Dirty $false 'ProjectSettings excluded'
Set-Content "$fixture/Assets/AddressableAssetsData/Windows/addressables_content_state.bin" 'new state'
Set-Content "$fixture/Assets/AddressableAssetsData/Windows/addressables_content_state.bin.meta" 'guid: generated'
Set-Content "$fixture/Assets/AddressableAssetsData/link.xml" '<linker />'
Set-Content "$fixture/Assets/AddressableAssetsData/link.xml.meta" 'guid: generated'
Set-Content "$fixture/Assets/StreamingAssets.meta" 'folderAsset: yes'
Set-Content "$fixture/Assets/StreamingAssets/game-build-version.json" '{}'
Set-Content "$fixture/Assets/StreamingAssets/game-build-version.json.meta" 'guid: generated'
Assert-Dirty $false 'generated build artifacts including tracked state'
Set-Content "$fixture/Assets/Scripts/Game.cs" '// changed'
Assert-Dirty $true 'unstaged source edit'
Git-Fixture add Assets/Scripts/Game.cs
Assert-Dirty $true 'staged source edit'
Git-Fixture restore --staged Assets/Scripts/Game.cs
Git-Fixture restore Assets/Scripts/Game.cs
Set-Content "$fixture/Assets/StreamingAssets/story.json" '{}'
Assert-Dirty $true 'real StreamingAssets content is not ignored'
Git-Fixture add Assets/StreamingAssets/story.json
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m story
Assert-Dirty $false 'committed content with generated artifacts'
Set-Content "$fixture/Assets/AddressableAssetsData/AddressableAssetSettings.asset" 'real setting'
Assert-Dirty $true 'real Addressables settings are not ignored'
Write-Output "PASS: 8 Git state integration cases. Fixture: $fixture"

# Reproduce build -> version-only commit -> build without another patch increment.
Add-Type -Path (Join-Path $PSScriptRoot '../Assets/ReflectionOfAmber/Scripts/Editor/GameVersionPolicy.cs')
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m checkpoint
$baseline = (& git -C $fixture rev-parse HEAD).Trim()
function Assert-BuildChanges($expected, $name) {
    $head = (& git -C $fixture rev-parse HEAD).Trim()
    $actual = [ReflectionOfAmber.Scripts.Editor.GameBuildGit]::HasBuildChanges($fixture, $baseline, $head)
    if ($actual -ne $expected) { throw "$name expected build changes=$expected but got $actual" }
    return $actual
}
Assert-BuildChanges $false 'same commit' | Out-Null
Set-Content "$fixture/ProjectSettings/ProjectSettings.asset" 'bundleVersion: 0.9.93'
Set-Content "$fixture/ProjectSettings/GameBuildVersion.json" '{"version":"0.9.93"}'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m version-only
$changed = Assert-BuildChanges $false 'version-only commit'
$next = [ReflectionOfAmber.Scripts.Editor.GameVersionPolicy]::Next('0.9.93', '0.9.93', $changed)
if ($next -ne '0.9.93') { throw "Version-only commit incremented to $next" }
Set-Content "$fixture/ProjectSettings/GameBuildVersion.json" '{"version":"0.9.93","commit":"updated"}'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m metadata-only
Assert-BuildChanges $false 'multiple metadata-only commits' | Out-Null
Add-Content "$fixture/ProjectSettings/ProjectSettings.asset" 'companyName: Changed'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m settings
Assert-BuildChanges $true 'real player settings change' | Out-Null
$baseline = (& git -C $fixture rev-parse HEAD).Trim()
Set-Content "$fixture/Assets/Scripts/Game.cs" '// new gameplay'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m gameplay
$changed = Assert-BuildChanges $true 'source change'
$next = [ReflectionOfAmber.Scripts.Editor.GameVersionPolicy]::Next('0.9.93', '0.9.93', $changed)
if ($next -ne '0.9.94') { throw "Gameplay change produced $next" }
$baseline = (& git -C $fixture rev-parse HEAD).Trim()
Set-Content "$fixture/Assets/AddressableAssetsData/Windows/addressables_content_state.bin" 'generated again'
Git-Fixture add .
Git-Fixture -c user.name=Test -c user.email=test@example.invalid commit --quiet -m generated-state
Assert-BuildChanges $false 'generated artifact commit' | Out-Null
$next = [ReflectionOfAmber.Scripts.Editor.GameVersionPolicy]::Next('0.10.93', '0.9.93', $false)
if ($next -ne '0.10.0') { throw "Manual minor change produced $next" }
Write-Output 'PASS: commit comparison and version-only commit regression checks'
