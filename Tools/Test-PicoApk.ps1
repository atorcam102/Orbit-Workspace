# Validate the final packaged Android manifest and native payload after Gradle merging.
[CmdletBinding()]
param(
    [string]$Apk = (Join-Path $PSScriptRoot '../Builds/Android/OrbitWorkspace.apk'),
    [string]$Sdk = $env:ANDROID_HOME,
    [string]$Unity = $env:UNITY_EDITOR,
    [switch]$MatchProject
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Apk -PathType Leaf)) { throw "APK not found: $Apk" }
$Apk = (Resolve-Path -LiteralPath $Apk).Path
$java = $null
if ($Unity) {
    $player = Join-Path (Split-Path $Unity) 'Data/PlaybackEngines/AndroidPlayer'
    if (!$PSBoundParameters.ContainsKey('Sdk') -and (Test-Path -LiteralPath "$player/SDK/build-tools")) {
        $Sdk = "$player/SDK"
    }
    if (Test-Path -LiteralPath "$player/OpenJDK/bin/java.exe") { $java = "$player/OpenJDK/bin/java.exe" }
}
if (!$Sdk) { throw 'Set UNITY_EDITOR, ANDROID_HOME or -Sdk.' }
if (!$java) { $java = (Get-Command java -CommandType Application).Source }
$tools = Get-ChildItem -LiteralPath "$Sdk/build-tools" -Directory |
    Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' -and (Test-Path -LiteralPath "$($_.FullName)/aapt.exe") } |
    Sort-Object { [Version]$_.Name } -Descending | Select-Object -First 1
if (!$tools) { throw 'Install Android SDK Build Tools for Windows.' }
$aapt = Join-Path $tools.FullName 'aapt.exe'
$signer = Join-Path $tools.FullName 'lib/apksigner.jar'
& $java -jar $signer verify $Apk
if ($LASTEXITCODE) { throw 'Android signature verification failed.' }
$info = & $aapt dump badging $Apk
if ($LASTEXITCODE) { throw 'Could not read the app identity.' }
if (!($info -match "^package: name='com\.atorcam102\.orbitworkspace' ") -or
    !($info -match "^native-code: 'arm64-v8a'\s*$") -or
    !($info -match "^launchable-activity: name='com\.unity3d\.player\.UnityPlayerActivity'")) {
    throw 'Expected Orbit Workspace ARM64 with the Unity Activity entry point.'
}
$tree = & $aapt dump xmltree $Apk AndroidManifest.xml
if ($LASTEXITCODE) { throw 'Cannot read AndroidManifest.xml.' }
$entries = & $aapt list $Apk
if ($LASTEXITCODE) { throw 'Cannot read native libraries.' }
$issues = @()
if ($MatchProject) {
    # Keep launch checks compatible with earlier test APKs. Packaging must use this checkout's version.
    $settings = Get-Content -LiteralPath "$PSScriptRoot/../ProjectSettings/ProjectSettings.asset" -Raw
    $version = [regex]::Match($settings, '(?m)^  bundleVersion: (\S+)').Groups[1].Value
    $code = [regex]::Match($settings, '(?m)^  AndroidBundleVersionCode: (\d+)').Groups[1].Value
    $identity = $info | Where-Object { $_ -like 'package: name=*' }
    if (!$version -or !$code -or $identity -notmatch " versionCode='$code' " -or
        $identity -notmatch " versionName='$([regex]::Escape($version))' ") {
        $issues += "Expected the project version $version (Android code $code). Rebuild before packaging."
    }
}
foreach ($lib in 'libunity.so','libil2cpp.so','libopenxr_loader.so') {
    if ($entries -cnotcontains "lib/arm64-v8a/$lib") { $issues += "Missing ARM64 $lib" }
}
foreach ($permission in 'HAND_TRACKING','SPATIAL_DATA') {
    if (!($info -match "^uses-permission: name='com\.picovr\.permission\.$permission'")) {
        $issues += "Missing permission $permission"
    }
}
# Selecting a single photo should never require reading the user's entire library.
if ($info -match "^uses-permission: name='android\.permission\.(READ_EXTERNAL_STORAGE|WRITE_EXTERNAL_STORAGE|MANAGE_EXTERNAL_STORAGE|READ_MEDIA_IMAGES)'") {
    $issues += 'Unexpected broad photo or storage permission'
}
if ($info -match "^uses-permission: name='android\.permission\.RECORD_AUDIO'") {
    Write-Output 'Voice notes declare microphone access. Check the runtime prompt separately.'
} elseif ($MatchProject) {
    $issues += 'Voice recording requires an Android microphone declaration'
}
# Read only attributes of the same meta-data element. Never count unrelated
# enabled features or permissions as evidence for a specific flag.
$flags = @{}
$name = ''
$metadata = $false
foreach ($line in $tree) {
    if ($line -match '^\s*E: (\S+)') {
        $metadata = $Matches[1] -eq 'meta-data'
        $name = ''
    }
    if (!$metadata) { continue }
    if ($line -match 'A: android:name\([^)]*\)="([^"]+)"') { $name = $Matches[1] }
    if ($name -and $line -match 'A: android:value\([^)]*\)=\(type 0x10\)0x([0-9a-f]+)') {
        $flags[$name] = [Convert]::ToInt64($Matches[1],16)
    }
}
foreach ($name in 'use.pxr.sdk','handtracking','enable_spatial_anchor','enable_image_tracking','enable_vst') {
    if ($flags[$name] -ne 1) { $issues += "Inactive PICO flag $name" }
}
if ($flags['enable_cloud_anchor'] -eq 1) { $issues += 'Unexpected cloud anchor support' }
if ($issues.Count) { throw ($issues -join [Environment]::NewLine) }
Write-Output "PASS signed ARM64 Orbit APK with Unity Activity, IL2CPP, PICO hands, local anchors, image tracking and passthrough."
Write-Output "PICO SDK code $($flags['pxr.sdk.version_code']). Manifest validation cannot verify live tracking."
