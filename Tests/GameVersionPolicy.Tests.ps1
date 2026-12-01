$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../Assets/ReflectionOfAmber/Scripts/Editor/GameVersionPolicy.cs'
if (!(Test-Path $source)) { throw 'Version policy is not implemented yet.' }
Add-Type -Path $source
$cases = @(
    @('0.9.91', '', '', 'a', '0.9.92'),
    @('0.10.91', '0.9.91', '', 'a', '0.10.0'),
    @('1.9.91', '0.9.91', '', 'a', '1.9.0'),
    @('0.9.92', '0.9.92', 'a', 'a', '0.9.92'),
    @('0.9.92', '0.9.92', 'a', 'b', '0.9.93'),
    @('0.10.92', '0.9.92', 'a', 'a', '0.10.0'),
    @('0.10.92', '0.9.92', 'a', 'b', '0.10.0'),
    @('1.9.92', '0.9.92', 'a', 'b', '1.9.0'),
    @('1.9.0', '1.9.0', 'b', 'b', '1.9.0'),
    @('1.9.0', '1.9.0', 'b', 'c', '1.9.1'),
    @('0.8.92', '0.9.92', 'a', 'b', '0.8.0')
)
foreach ($case in $cases) {
    $actual = [ReflectionOfAmber.Scripts.Editor.GameVersionPolicy]::Next($case[0], $case[1], ($case[2] -ne $case[3]))
    if ($actual -ne $case[4]) { throw "Expected $($case[4]), got $actual for $case" }
}
foreach ($invalid in @('1.2', '1.2.3.4', 'v1.2.3', '1.-2.3', '1.2.beta', '1.2.2147483647')) {
    $rejected = $false
    try { [ReflectionOfAmber.Scripts.Editor.GameVersionPolicy]::Next($invalid, '', $true) | Out-Null }
    catch { $rejected = $true }
    if (!$rejected) { throw "Invalid/overflow version accepted: $invalid" }
}
Write-Output 'PASS: 17 version policy cases'
