. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
& (Join-Path $PSScriptRoot 'compile.ps1')
& (Join-Path $PSScriptRoot 'install-tiny-swords.ps1')
& (Join-Path $PSScriptRoot 'test.ps1')
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-projectPath', $root, '-executeMethod', 'Crownfall.Editor.Build.CrownfallBuildBatch.BuildWindows', '-logFile', (Join-Path $root 'Logs/windows-build.log'))
