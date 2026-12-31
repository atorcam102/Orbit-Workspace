# Run the standalone input and rendering checks in a separate Unity product.
[CmdletBinding()]
param([string]$Unity = $env:UNITY_EDITOR)
$ErrorActionPreference = 'Stop'
if (!$Unity -or !(Test-Path -LiteralPath $Unity -PathType Leaf)) {
    throw 'Set UNITY_EDITOR to the path to Unity.exe or supply -Unity.'
}
$root = (Get-Item (Split-Path $PSScriptRoot)).FullName
$logs = Join-Path $root 'Logs'
$buildLog = Join-Path $logs 'VerifyWindows.log'
$player = Join-Path $root 'Builds/Check/OrbitCheck.exe'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$arguments = "-batchmode -quit -projectPath ""$root"" -buildTarget Win64 -executeMethod Orbit.Editor.OrbitBuild.VerifyWindows -logFile ""$buildLog"""
$builder = Start-Process -FilePath $Unity -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($builder.ExitCode -ne 0 -or !(Test-Path -LiteralPath $player)) {
    throw "Verification build failed. See $buildLog"
}
foreach ($size in @(@(1600, 900), @(1280, 960))) {
    $width, $height = $size
    $label = "$($width)x$height"
    $log = Join-Path $logs "Orbit-Win-$label.log"
    $arguments = "-screen-fullscreen 0 -screen-width $width -screen-height $height -logFile ""$log"""
    $process = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(60000)) {
        $process.Kill()
        $process.WaitForExit()
        throw "Timed out in the standalone test. See $log"
    }
    if ($process.ExitCode -ne 0 -or !(Select-String -Quiet -SimpleMatch "Orbit Windows PASS $label" -LiteralPath $log)) {
        throw "Standalone test failed. See $log"
    }
    "PASS Windows player $label. Camera renders and log in $logs"
}
