param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 8080,
    [string]$RootDirectory,
    [switch]$AllowNestedRoot
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Unity.ps1')
$projectRoot = Get-CrownfallProjectRoot
$serveRoot = if ([string]::IsNullOrWhiteSpace($RootDirectory)) {
    [IO.Path]::GetFullPath((Join-Path $projectRoot 'Builds/WebGL/Crownfall'))
} elseif ([IO.Path]::IsPathRooted($RootDirectory)) {
    [IO.Path]::GetFullPath($RootDirectory)
} else {
    [IO.Path]::GetFullPath((Join-Path $projectRoot $RootDirectory))
}
if (-not (Test-Path -LiteralPath $serveRoot -PathType Container)) {
    throw "WebGL serve root does not exist: $serveRoot"
}
if (-not $AllowNestedRoot -and -not (Test-Path -LiteralPath (Join-Path $serveRoot 'index.html') -PathType Leaf)) {
    throw "WebGL build is missing at $serveRoot. Run scripts/build-webgl.ps1 first."
}

$created = $false
$mutex = [Threading.Mutex]::new($true, "CrownfallWebGLServer_$Port", [ref]$created)
if (-not $created) {
    $mutex.Dispose()
    throw "A Crownfall WebGL server is already using port $Port."
}

function Get-ContentType([string]$path) {
    $name = $path.ToLowerInvariant()
    if ($name.EndsWith('.html')) { return 'text/html; charset=utf-8' }
    if ($name.EndsWith('.js') -or $name.EndsWith('.js.gz') -or $name.EndsWith('.js.br')) { return 'application/javascript' }
    if ($name.EndsWith('.wasm') -or $name.EndsWith('.wasm.gz') -or $name.EndsWith('.wasm.br')) { return 'application/wasm' }
    if ($name.EndsWith('.css')) { return 'text/css; charset=utf-8' }
    if ($name.EndsWith('.json')) { return 'application/json' }
    if ($name.EndsWith('.png')) { return 'image/png' }
    if ($name.EndsWith('.jpg') -or $name.EndsWith('.jpeg')) { return 'image/jpeg' }
    if ($name.EndsWith('.ico')) { return 'image/x-icon' }
    return 'application/octet-stream'
}

$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $Port)
try {
    $listener.Start()
    $url = "http://127.0.0.1:$Port/"
    Write-Host "Serving Crownfall WebGL at $url"
    Write-Host "Root: $serveRoot"
    Write-Host 'Press Ctrl+C to stop.'
    while ($true) {
        $client = $listener.AcceptTcpClient()
        try {
            $stream = $client.GetStream()
            $reader = [IO.StreamReader]::new($stream, [Text.Encoding]::ASCII, $false, 1024, $true)
            $request = $reader.ReadLine()
            while (-not [string]::IsNullOrEmpty($reader.ReadLine())) { }
            $parts = $request -split ' '
            $method = if ($parts.Count -gt 0) { $parts[0] } else { '' }
            $requestPath = if ($parts.Count -gt 1) { [Uri]::UnescapeDataString(($parts[1] -split '[?#]')[0]) } else { '/' }
            if ($requestPath -eq '/') { $requestPath = '/index.html' }
            $candidate = [IO.Path]::GetFullPath((Join-Path $serveRoot $requestPath.TrimStart('/').Replace('/', [IO.Path]::DirectorySeparatorChar)))
            $allowedPrefix = $serveRoot + [IO.Path]::DirectorySeparatorChar
            $valid = $candidate.StartsWith($allowedPrefix, [StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $candidate -PathType Leaf)
            if (-not $valid -or ($method -ne 'GET' -and $method -ne 'HEAD')) {
                $body = [Text.Encoding]::UTF8.GetBytes('Not found')
                $header = "HTTP/1.1 404 Not Found`r`nContent-Type: text/plain`r`nContent-Length: $($body.Length)`r`nConnection: close`r`n`r`n"
            } else {
                $body = [IO.File]::ReadAllBytes($candidate)
                $encoding = if ($candidate.EndsWith('.gz', [StringComparison]::OrdinalIgnoreCase)) { "Content-Encoding: gzip`r`n" } elseif ($candidate.EndsWith('.br', [StringComparison]::OrdinalIgnoreCase)) { "Content-Encoding: br`r`n" } else { '' }
                $header = "HTTP/1.1 200 OK`r`nContent-Type: $(Get-ContentType $candidate)`r`n${encoding}Content-Length: $($body.Length)`r`nCache-Control: no-cache`r`nConnection: close`r`n`r`n"
            }
            $headerBytes = [Text.Encoding]::ASCII.GetBytes($header)
            $stream.Write($headerBytes, 0, $headerBytes.Length)
            if ($method -ne 'HEAD') { $stream.Write($body, 0, $body.Length) }
            $stream.Flush()
        } finally {
            $client.Dispose()
        }
    }
} finally {
    $listener.Stop()
    $mutex.ReleaseMutex()
    $mutex.Dispose()
}
