param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 8125
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
$zipPath = [IO.Path]::GetFullPath((Join-Path $root 'Releases/Crownfall-WebGL-v0.1.2-itchfix.zip'))
$validationRoot = [IO.Path]::GetFullPath((Join-Path $root 'Temp/WebGLItchValidation'))
$allowedRoot = [IO.Path]::GetFullPath((Join-Path $root 'Temp')) + [IO.Path]::DirectorySeparatorChar
if (-not $validationRoot.StartsWith($allowedRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean unexpected WebGL validation path: $validationRoot"
}
if (-not (Test-Path -LiteralPath $zipPath -PathType Leaf)) {
    throw "WebGL release ZIP does not exist: $zipPath"
}
if (Test-Path -LiteralPath $validationRoot) {
    Remove-Item -LiteralPath $validationRoot -Recurse -Force
}
$nestedRoot = Join-Path $validationRoot 'html/18638190'
New-Item -ItemType Directory -Force -Path $nestedRoot | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $nestedRoot)

$serverScript = Join-Path $PSScriptRoot 'serve-webgl.ps1'
$serverExecutable = (Get-Process -Id $PID).Path
$server = Start-Process -FilePath $serverExecutable -ArgumentList @(
    '-NoProfile', '-File', $serverScript, '-Port', $Port,
    '-RootDirectory', $validationRoot, '-AllowNestedRoot'
) -PassThru -WindowStyle Hidden
try {
    $baseUrl = "http://127.0.0.1:$Port/html/18638190"
    $resources = @(
        'index.html',
        'Build/Crownfall.loader.js',
        'Build/Crownfall.framework.js',
        'Build/Crownfall.data',
        'Build/Crownfall.wasm'
    )
    $ready = $false
    for ($attempt = 0; $attempt -lt 50; $attempt++) {
        $status = & curl.exe -sS -o NUL -w '%{http_code}' --max-time 2 -I "$baseUrl/index.html" 2>$null
        if ($LASTEXITCODE -eq 0 -and $status -eq '200') {
            $ready = $true
            break
        }
        if ($server.HasExited) { throw "WebGL validation server exited with code $($server.ExitCode)." }
        Start-Sleep -Milliseconds 200
    }
    if (-not $ready) { throw "WebGL validation server did not become ready at $baseUrl/index.html" }

    $results = foreach ($resource in $resources) {
        $url = "$baseUrl/$resource"
        $status = & curl.exe -sS -o NUL -w '%{http_code}' --max-time 30 -I $url
        if ($LASTEXITCODE -ne 0 -or $status -ne '200') { throw "$url returned HTTP $status (curl exit $LASTEXITCODE)." }
        [pscustomobject]@{ Status = $status; Url = $url }
    }
    $results | Format-Table -AutoSize
    Write-Host "Nested WebGL extraction: $nestedRoot"
} finally {
    if (-not $server.HasExited) {
        Stop-Process -Id $server.Id -Force
        $server.WaitForExit()
    }
}
