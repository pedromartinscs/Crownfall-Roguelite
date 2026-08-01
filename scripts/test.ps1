. (Join-Path $PSScriptRoot 'Unity.ps1')
$root = Get-CrownfallProjectRoot
New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs') | Out-Null
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-projectPath', $root, '-runTests', '-testPlatform', 'EditMode', '-testResults', (Join-Path $root 'Logs/editmode-results.xml'), '-logFile', (Join-Path $root 'Logs/editmode-tests.log'))
Invoke-CrownfallUnity @('-batchmode', '-nographics', '-projectPath', $root, '-runTests', '-testPlatform', 'PlayMode', '-testResults', (Join-Path $root 'Logs/playmode-results.xml'), '-logFile', (Join-Path $root 'Logs/playmode-tests.log'))
