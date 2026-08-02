Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function ConvertTo-CrownfallArchivePath {
    param(
        [Parameter(Mandatory = $true)][string]$SourceDirectory,
        [Parameter(Mandatory = $true)][string]$FilePath
    )

    $source = [IO.Path]::GetFullPath($SourceDirectory).TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
    $file = [IO.Path]::GetFullPath($FilePath)
    $sourcePrefix = $source + [IO.Path]::DirectorySeparatorChar
    if (-not $file.StartsWith($sourcePrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to archive a file outside the source directory: $file"
    }
    $relative = $file.Substring($sourcePrefix.Length).Replace('\', '/')
    Assert-CrownfallArchivePath -ArchivePath $relative
    return $relative
}

function Assert-CrownfallArchivePath {
    param([Parameter(Mandatory = $true)][string]$ArchivePath)

    if ([string]::IsNullOrWhiteSpace($ArchivePath)) { throw 'Archive path cannot be empty.' }
    if ($ArchivePath.Contains('\')) { throw "Archive path must use forward slashes: $ArchivePath" }
    if ($ArchivePath.StartsWith('/', [StringComparison]::Ordinal) -or $ArchivePath -match '^[A-Za-z]:') {
        throw "Archive path must be relative: $ArchivePath"
    }
    if (@($ArchivePath.Split('/') | Where-Object { $_ -eq '..' }).Count -gt 0) {
        throw "Archive path contains ../ traversal: $ArchivePath"
    }
}

function New-CrownfallPortableZip {
    param(
        [Parameter(Mandatory = $true)][string]$SourceDirectory,
        [Parameter(Mandatory = $true)][string]$DestinationPath,
        [string[]]$ExcludedTopLevelDirectories = @()
    )

    $source = [IO.Path]::GetFullPath($SourceDirectory)
    $destination = [IO.Path]::GetFullPath($DestinationPath)
    if (-not (Test-Path -LiteralPath $source -PathType Container)) {
        throw "Archive source directory does not exist: $source"
    }
    $files = @(Get-ChildItem -LiteralPath $source -File -Recurse | Where-Object {
        $archivePath = ConvertTo-CrownfallArchivePath -SourceDirectory $source -FilePath $_.FullName
        $topLevel = ($archivePath -split '/', 2)[0]
        -not ($ExcludedTopLevelDirectories -ccontains $topLevel)
    } | Sort-Object FullName)
    if ($files.Count -eq 0) { throw "Archive source directory contains no files: $source" }

    New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($destination)) | Out-Null
    if (Test-Path -LiteralPath $destination) {
        Remove-Item -LiteralPath $destination -Force
    }

    $fileStream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    try {
        $archive = [IO.Compression.ZipArchive]::new($fileStream, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($file in $files) {
                $entryName = ConvertTo-CrownfallArchivePath -SourceDirectory $source -FilePath $file.FullName
                $entry = $archive.CreateEntry($entryName, [IO.Compression.CompressionLevel]::Optimal)
                $entry.LastWriteTime = $file.LastWriteTime
                $inputStream = $file.OpenRead()
                try {
                    $outputStream = $entry.Open()
                    try { $inputStream.CopyTo($outputStream) } finally { $outputStream.Dispose() }
                } finally {
                    $inputStream.Dispose()
                }
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $fileStream.Dispose()
    }

    return [pscustomobject]@{
        Path = $destination
        FileCount = $files.Count
        ExtractedBytes = [long](($files | Measure-Object -Property Length -Sum).Sum)
        CompressedBytes = [long](Get-Item -LiteralPath $destination).Length
    }
}

function Get-CrownfallMissingPathError {
    param(
        [Parameter(Mandatory = $true)][string]$ExpectedPath,
        [Parameter(Mandatory = $true)][string[]]$ActualPaths
    )

    $expectedName = $ExpectedPath.Substring($ExpectedPath.LastIndexOf('/') + 1)
    $similar = @($ActualPaths | Where-Object {
        $normalized = $_.Replace('\', '/')
        $actualName = $normalized.Substring($normalized.LastIndexOf('/') + 1)
        [string]::Equals($normalized, $ExpectedPath, [StringComparison]::OrdinalIgnoreCase) -or
            [string]::Equals($actualName, $expectedName, [StringComparison]::OrdinalIgnoreCase)
    })
    $causes = [Collections.Generic.List[string]]::new()
    if (@($similar | Where-Object { $_.Contains('\') }).Count -gt 0) { $causes.Add('separators') }
    if (@($similar | Where-Object {
        $normalized = $_.Replace('\', '/')
        [string]::Equals($normalized, $ExpectedPath, [StringComparison]::OrdinalIgnoreCase) -and
            -not [string]::Equals($normalized, $ExpectedPath, [StringComparison]::Ordinal)
    }).Count -gt 0) { $causes.Add('capitalization') }
    if (@($similar | Where-Object {
        -not [string]::Equals($_.Replace('\', '/'), $ExpectedPath, [StringComparison]::OrdinalIgnoreCase)
    }).Count -gt 0) { $causes.Add('location') }
    if ($causes.Count -eq 0) { $causes.Add('missing') }
    $actual = if ($similar.Count -eq 0) { '<none>' } else { ($similar | ForEach-Object { "'$_'" }) -join ', ' }
    return "Expected archive path '$ExpectedPath'. Actual similar entries: $actual. Mismatch: $($causes -join ', ')."
}

function Test-CrownfallPortableEntries {
    param([Parameter(Mandatory = $true)][IO.Compression.ZipArchiveEntry[]]$Entries)

    $errors = [Collections.Generic.List[string]]::new()
    $logicalPaths = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $Entries) {
        $name = $entry.FullName
        $normalized = $name.Replace('\', '/')
        if ($name.Contains('\')) { $errors.Add("Archive entry must use forward slashes: $name") }
        if ($name.StartsWith('/', [StringComparison]::Ordinal) -or $name -match '^[A-Za-z]:') {
            $errors.Add("Archive entry must be relative: $name")
        }
        if (@($normalized.Split('/') | Where-Object { $_ -eq '..' }).Count -gt 0) {
            $errors.Add("Archive entry contains ../ traversal: $name")
        }
        if (-not $logicalPaths.Add($normalized)) {
            $errors.Add("Archive contains a duplicate logical path after slash normalization: $normalized")
        }
    }
    return @($errors)
}

function Test-CrownfallCleanExtraction {
    param(
        [Parameter(Mandatory = $true)][string]$ZipPath,
        [Parameter(Mandatory = $true)][string]$ExtractionParent
    )

    $parent = [IO.Path]::GetFullPath($ExtractionParent).TrimEnd([IO.Path]::DirectorySeparatorChar)
    New-Item -ItemType Directory -Force -Path $parent | Out-Null
    $destination = [IO.Path]::GetFullPath((Join-Path $parent ([Guid]::NewGuid().ToString('N'))))
    $allowedPrefix = $parent + [IO.Path]::DirectorySeparatorChar
    if (-not $destination.StartsWith($allowedPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to use unexpected archive extraction path: $destination"
    }
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory([IO.Path]::GetFullPath($ZipPath), $destination)
        return @()
    } catch {
        return @("Archive could not be extracted cleanly: $($_.Exception.Message)")
    } finally {
        if (Test-Path -LiteralPath $destination) {
            Remove-Item -LiteralPath $destination -Recurse -Force
        }
    }
}

function Test-CrownfallWebGLZip {
    param(
        [Parameter(Mandatory = $true)][string]$ZipPath,
        [Parameter(Mandatory = $true)][string]$ExtractionParent
    )

    $required = @(
        'index.html',
        'Build/Crownfall.loader.js',
        'Build/Crownfall.framework.js',
        'Build/Crownfall.data',
        'Build/Crownfall.wasm'
    )
    $errors = [Collections.Generic.List[string]]::new()
    $stream = [IO.File]::OpenRead([IO.Path]::GetFullPath($ZipPath))
    try {
        $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Read, $false)
        try {
            $entries = @($archive.Entries)
            $names = @($entries | ForEach-Object FullName)
            $portableErrors = @(Test-CrownfallPortableEntries -Entries $entries)
            foreach ($errorMessage in $portableErrors) { $errors.Add($errorMessage) }

            if (-not ($names -ccontains 'index.html')) {
                $errors.Add('WebGL ZIP must contain index.html at its root.')
            }
            foreach ($expected in $required) {
                if (-not ($names -ccontains $expected)) {
                    $errors.Add((Get-CrownfallMissingPathError -ExpectedPath $expected -ActualPaths $names))
                }
            }
            if (@($names | Where-Object { $_.StartsWith('Crownfall/', [StringComparison]::Ordinal) -or $_.StartsWith('Crownfall\', [StringComparison]::Ordinal) }).Count -gt 0) {
                $errors.Add('WebGL ZIP contains an unnecessary Crownfall/ wrapping directory.')
            }

            $files = @($entries | Where-Object { -not $_.FullName.EndsWith('/', [StringComparison]::Ordinal) })
            $extractedBytes = [long](($files | Measure-Object -Property Length -Sum).Sum)
            if ($files.Count -ge 1000) { $errors.Add("WebGL package has $($files.Count) files; itch.io requires fewer than 1000.") }
            if ($extractedBytes -ge 500MB) { $errors.Add("WebGL package extracts to $extractedBytes bytes; itch.io requires below 500 MiB.") }
            foreach ($entry in @($files | Where-Object Length -GT 200MB)) {
                $errors.Add("WebGL package entry exceeds itch.io's 200 MiB extracted-file limit: $($entry.FullName)")
            }
            foreach ($entry in @($entries | Where-Object { $_.FullName.Length -GT 240 })) {
                $errors.Add("WebGL package path exceeds itch.io's 240-character limit: $($entry.FullName)")
            }

            $index = $entries | Where-Object FullName -CEQ 'index.html' | Select-Object -First 1
            if ($null -ne $index) {
                $reader = [IO.StreamReader]::new($index.Open())
                try { $html = $reader.ReadToEnd() } finally { $reader.Dispose() }
                $directMatches = [regex]::Matches($html, '["''](?<path>(?:Build|TemplateData|StreamingAssets)/[^"''?#<>]+)', 'IgnoreCase')
                $buildMatches = [regex]::Matches($html, 'buildUrl\s*\+\s*["'']/(?<path>[^"''?#<>]+)', 'IgnoreCase')
                $references = @(
                    $directMatches | ForEach-Object { [Uri]::UnescapeDataString($_.Groups['path'].Value) }
                    $buildMatches | ForEach-Object { 'Build/' + [Uri]::UnescapeDataString($_.Groups['path'].Value) }
                ) | Sort-Object -Unique -CaseSensitive
                foreach ($reference in $references) {
                    if (-not ($names -ccontains $reference)) {
                        $errors.Add((Get-CrownfallMissingPathError -ExpectedPath $reference -ActualPaths $names))
                    }
                }
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $stream.Dispose()
    }

    if ($errors.Count -eq 0) {
        foreach ($errorMessage in @(Test-CrownfallCleanExtraction -ZipPath $ZipPath -ExtractionParent $ExtractionParent)) {
            $errors.Add($errorMessage)
        }
    }
    return @($errors)
}

function Test-CrownfallWindowsZip {
    param(
        [Parameter(Mandatory = $true)][string]$ZipPath,
        [Parameter(Mandatory = $true)][string]$ExtractionParent
    )

    $errors = [Collections.Generic.List[string]]::new()
    $stream = [IO.File]::OpenRead([IO.Path]::GetFullPath($ZipPath))
    try {
        $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Read, $false)
        try {
            $entries = @($archive.Entries)
            $names = @($entries | ForEach-Object FullName)
            foreach ($errorMessage in @(Test-CrownfallPortableEntries -Entries $entries)) { $errors.Add($errorMessage) }
            foreach ($required in @('Crownfall.exe', 'UnityPlayer.dll')) {
                if (-not ($names -ccontains $required)) {
                    $errors.Add((Get-CrownfallMissingPathError -ExpectedPath $required -ActualPaths $names))
                }
            }
            if (@($names | Where-Object { $_.StartsWith('Crownfall_Data/', [StringComparison]::Ordinal) }).Count -eq 0) {
                $errors.Add("Expected archive path 'Crownfall_Data/'. Actual similar entries: <none>. Mismatch: missing or location.")
            }
            $forbiddenSegments = @('Assets', 'Packages', 'ProjectSettings', 'Library', 'Temp', 'Logs', '.git')
            foreach ($name in $names) {
                $segments = $name.Replace('\', '/').Split('/')
                if (@($segments | Where-Object { $forbiddenSegments -ccontains $_ }).Count -gt 0) {
                    $errors.Add("Windows package contains forbidden project content: $name")
                }
                if ([IO.Path]::GetExtension($name) -ceq '.cs') {
                    $errors.Add("Windows package contains source code: $name")
                }
                if (@($segments | Where-Object { $_.EndsWith('_BurstDebugInformation_DoNotShip', [StringComparison]::Ordinal) }).Count -gt 0) {
                    $errors.Add("Windows package contains Unity Burst diagnostics marked DoNotShip: $name")
                }
            }
            if (-not ($names -ccontains 'Crownfall.exe') -and @($names | Where-Object { $_ -match '^[^/]+/Crownfall\.exe$' }).Count -gt 0) {
                $errors.Add('Windows ZIP contains an unexpected outer directory.')
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $stream.Dispose()
    }
    if ($errors.Count -eq 0) {
        foreach ($errorMessage in @(Test-CrownfallCleanExtraction -ZipPath $ZipPath -ExtractionParent $ExtractionParent)) {
            $errors.Add($errorMessage)
        }
    }
    return @($errors)
}
