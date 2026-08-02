param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Unity.ps1')
. (Join-Path $PSScriptRoot 'ReleaseArchive.ps1')
$root = Get-CrownfallProjectRoot
$buildRoot = [IO.Path]::GetFullPath((Join-Path $root 'Builds/WebGL/Crownfall'))
$releaseRoot = [IO.Path]::GetFullPath((Join-Path $root 'Releases'))
$zipPath = [IO.Path]::GetFullPath((Join-Path $releaseRoot 'Crownfall-WebGL-v0.1.2-itchfix.zip'))
if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'build-webgl.ps1') -SkipValidation
}

$indexPath = Join-Path $buildRoot 'index.html'
if (-not (Test-Path -LiteralPath $indexPath -PathType Leaf)) {
    throw "Cannot package WebGL: missing $indexPath"
}
$html = Get-Content -Raw -LiteralPath $indexPath
$matches = [regex]::Matches($html, '["''](?<path>(?:Build|TemplateData|StreamingAssets)/[^"''?#<>]+)', 'IgnoreCase')
$buildMatches = [regex]::Matches($html, 'buildUrl\s*\+\s*["'']/(?<path>[^"''?#<>]+)', 'IgnoreCase')
$references = @(
    $matches | ForEach-Object { [Uri]::UnescapeDataString($_.Groups['path'].Value) }
    $buildMatches | ForEach-Object { 'Build/' + [Uri]::UnescapeDataString($_.Groups['path'].Value) }
) | Sort-Object -Unique
foreach ($reference in $references) {
    $referencedPath = Join-Path $buildRoot ($reference.Replace('/', [IO.Path]::DirectorySeparatorChar))
    if (-not (Test-Path -LiteralPath $referencedPath -PathType Leaf)) {
        throw "index.html references missing WebGL file: $reference"
    }
}

$files = @(Get-ChildItem -LiteralPath $buildRoot -File -Recurse)
$extractedBytes = ($files | Measure-Object -Property Length -Sum).Sum
$oversized = @($files | Where-Object Length -GT 200MB)
$longPaths = @($files | Where-Object { $_.FullName.Substring($buildRoot.Length + 1).Length -GT 240 })
if ($files.Count -ge 1000) { throw "WebGL package has $($files.Count) extracted files; itch.io default limit is fewer than 1000." }
if ($extractedBytes -ge 500MB) { throw "WebGL package extracts to $extractedBytes bytes; itch.io default limit is below 500 MB." }
if ($oversized.Count -gt 0) { throw "WebGL package contains a file larger than 200 MB: $($oversized[0].FullName)" }
if ($longPaths.Count -gt 0) { throw "WebGL package contains a path longer than 240 characters: $($longPaths[0].FullName)" }

$package = New-CrownfallPortableZip -SourceDirectory $buildRoot -DestinationPath $zipPath
$validationErrors = @(Test-CrownfallWebGLZip -ZipPath $zipPath -ExtractionParent (Join-Path $root 'Temp/ReleaseArchiveValidation'))
if ($validationErrors.Count -gt 0) {
    throw "WebGL ZIP validation failed:`n - $($validationErrors -join "`n - ")"
}

Write-Host "WebGL ZIP: $zipPath"
Write-Host "Extracted: $($package.FileCount) files, $($package.ExtractedBytes) bytes"
Write-Host "Compressed: $($package.CompressedBytes) bytes"
Write-Host 'Validated central-directory entries:'
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try { $archive.Entries | ForEach-Object { Write-Host $_.FullName } } finally { $archive.Dispose() }
Write-Host 'Largest extracted files:'
$files | Sort-Object Length -Descending | Select-Object -First 10 @{n='RelativePath';e={$_.FullName.Substring($buildRoot.Length + 1)}},Length | Format-Table -AutoSize
