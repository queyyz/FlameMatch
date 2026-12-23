# Compiles the Unity-free rules in memory and runs the checks. Needs only Windows PowerShell 5.1:
#   powershell -ExecutionPolicy Bypass -File Tools\RulesCheck\run-checks.ps1
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$sources = @(Get-ChildItem (Join-Path $root 'Assets\FlameMatch\Rules') -Filter *.cs | ForEach-Object { $_.FullName })
$sources += Join-Path $PSScriptRoot 'RulesChecks.cs'
$usings = New-Object System.Collections.Generic.SortedSet[string]
$bodies = foreach ($file in $sources) {
    foreach ($line in [System.IO.File]::ReadAllLines($file, [System.Text.Encoding]::UTF8)) {
        if ($line -match '^using [\w\.]+;\s*$') { [void]$usings.Add($line.Trim()) } else { $line }
    }
}
Add-Type -TypeDefinition ((@($usings) + $bodies) -join "`n") -Language CSharp
exit [FlameMatch.Checks.RulesChecks]::Main()
