Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-CrownfallProjectRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}

function Get-CrownfallUnityVersion {
    $root = Get-CrownfallProjectRoot
    $versionFile = Join-Path $root 'ProjectSettings/ProjectVersion.txt'
    $match = Select-String -Path $versionFile -Pattern '^m_EditorVersion:\s*(\S+)' | Select-Object -First 1
    if ($null -eq $match) { throw "Unable to read Unity version from $versionFile" }
    return $match.Matches[0].Groups[1].Value
}

function Get-CrownfallUnity {
    $version = Get-CrownfallUnityVersion
    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe",
        "C:\Program Files (x86)\Unity\Hub\Editor\$version\Editor\Unity.exe",
        (Join-Path $env:ProgramData "Unity\Hub\Editor\$version\Editor\Unity.exe")
    )
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate) { return $candidate }
    }
    throw "Unity $version was not found in standard Unity Hub locations."
}

function Invoke-CrownfallUnity {
    param([Parameter(Mandatory = $true)][string[]]$Arguments)
    $unity = Get-CrownfallUnity
    $process = Start-Process -FilePath $unity -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) { throw "Unity exited with code $($process.ExitCode)." }
}
