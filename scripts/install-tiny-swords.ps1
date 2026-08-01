. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-projectPath', $root, '-executeMethod', 'Crownfall.Editor.TinySwordsBatch.InstallAndValidate', '-logFile', (Join-Path $root 'Logs/tiny-swords-install.log'))
