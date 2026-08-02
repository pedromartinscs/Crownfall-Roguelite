param(
    [switch]$SkipValidation
)

. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
$output = [IO.Path]::GetFullPath((Join-Path $root 'Builds/Windows/Crownfall'))
$allowedRoot = [IO.Path]::GetFullPath((Join-Path $root 'Builds/Windows')) + [IO.Path]::DirectorySeparatorChar
if (-not $output.StartsWith($allowedRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean unexpected Windows output path: $output"
}
if (-not $SkipValidation) {
    & (Join-Path $PSScriptRoot 'compile.ps1')
    & (Join-Path $PSScriptRoot 'install-tiny-swords.ps1')
    & (Join-Path $PSScriptRoot 'test.ps1')
}
if (Test-Path -LiteralPath $output) {
    Remove-Item -LiteralPath $output -Recurse -Force
}
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-projectPath', $root, '-executeMethod', 'Crownfall.Editor.Build.CrownfallBuildBatch.BuildWindows', '-logFile', (Join-Path $root 'Logs/windows-build.log'))
