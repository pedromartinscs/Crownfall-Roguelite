. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-quit', '-projectPath', $root, '-logFile', (Join-Path $root 'Logs/compile.log'))
