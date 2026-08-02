param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Unity.ps1')
. (Join-Path $PSScriptRoot 'ReleaseArchive.ps1')
$root = Get-CrownfallProjectRoot
$buildRoot = [IO.Path]::GetFullPath((Join-Path $root 'Builds/Windows/Crownfall'))
$releaseRoot = [IO.Path]::GetFullPath((Join-Path $root 'Releases'))
$zipPath = [IO.Path]::GetFullPath((Join-Path $releaseRoot 'Crownfall-Windows-v0.1.1.zip'))
if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'build-windows.ps1') -SkipValidation
}
if (-not (Test-Path -LiteralPath (Join-Path $buildRoot 'Crownfall.exe') -PathType Leaf)) {
    throw "Cannot package Windows: missing $(Join-Path $buildRoot 'Crownfall.exe')"
}

$package = New-CrownfallPortableZip -SourceDirectory $buildRoot -DestinationPath $zipPath `
    -ExcludedTopLevelDirectories @('Crownfall_BurstDebugInformation_DoNotShip')
$validationErrors = @(Test-CrownfallWindowsZip -ZipPath $zipPath -ExtractionParent (Join-Path $root 'Temp/ReleaseArchiveValidation'))
if ($validationErrors.Count -gt 0) {
    throw "Windows ZIP validation failed:`n - $($validationErrors -join "`n - ")"
}

Write-Host "Windows ZIP: $zipPath"
Write-Host "Extracted: $($package.FileCount) files, $($package.ExtractedBytes) bytes"
Write-Host "Compressed: $($package.CompressedBytes) bytes"
Write-Host 'Validated central-directory entries:'
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try { $archive.Entries | ForEach-Object { Write-Host $_.FullName } } finally { $archive.Dispose() }
