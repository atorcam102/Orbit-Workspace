# Package the signed emulator APK, a reviewer walkthrough and real Android captures.
[CmdletBinding()]
param(
    [string]$Apk = (Join-Path $PSScriptRoot '../Builds/Android/OrbitWorkspace.apk'),
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_-]*$')]
    [string]$Name = 'Orbit-Workspace-PICO'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$target = Join-Path $root "Builds/$Name"
if ((Test-Path -LiteralPath $target) -or (Test-Path -LiteralPath "$target.zip")) {
    throw 'Package already exists. Use -Name to keep both versions.'
}
$docs = @('Try-PICO.txt', 'Orbit-PICO-Guide.png', 'Orbit-PICO-Ambient.png', 'Orbit-PICO-Photo.png')
foreach ($doc in $docs) {
    if (!(Test-Path -LiteralPath "$root/Docs/$doc" -PathType Leaf)) { throw "Missing $doc" }
}
& "$PSScriptRoot/Test-PicoApk.ps1" -Apk $Apk -MatchProject
$settings = Get-Content -Raw -LiteralPath "$root/ProjectSettings/ProjectSettings.asset"
$version = [regex]::Match($settings, '(?m)^  bundleVersion: (\S+)').Groups[1].Value
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a numeric release version.' }
New-Item -ItemType Directory -Path $target | Out-Null
$copy = Join-Path $target "OrbitWorkspace-$version.apk"
Copy-Item -LiteralPath $Apk -Destination $copy
if ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $Apk).Hash) {
    throw 'The packaged APK differs from the verified source.'
}
foreach ($doc in $docs) {
    Copy-Item -LiteralPath "$root/Docs/$doc" -Destination $target
}
& "$PSScriptRoot/Write-OrbitArchive.ps1" -Directory $target
