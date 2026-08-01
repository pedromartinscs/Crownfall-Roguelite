param(
    [switch]$SkipValidation
)

. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
$output = [IO.Path]::GetFullPath((Join-Path $root 'Builds/WebGL/Crownfall'))
$allowedRoot = [IO.Path]::GetFullPath((Join-Path $root 'Builds/WebGL')) + [IO.Path]::DirectorySeparatorChar
if (-not $output.StartsWith($allowedRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean unexpected WebGL output path: $output"
}

if (-not $SkipValidation) {
    & (Join-Path $PSScriptRoot 'compile.ps1')
    & (Join-Path $PSScriptRoot 'install-tiny-swords.ps1')
    & (Join-Path $PSScriptRoot 'test.ps1')
}

if (Test-Path -LiteralPath $output) {
    Remove-Item -LiteralPath $output -Recurse -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
Invoke-CrownfallUnity @(
    '-batchmode', '-nographics', '-projectPath', $root,
    '-executeMethod', 'Crownfall.Editor.Build.CrownfallBuildBatch.BuildWebGL',
    '-logFile', (Join-Path $root 'Logs/webgl-build.log')
)

$index = Join-Path $output 'index.html'
if (-not (Test-Path -LiteralPath $index -PathType Leaf)) {
    throw "WebGL build did not produce $index"
}
Write-Host "Crownfall WebGL build ready: $index"
