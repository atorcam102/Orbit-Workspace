# Run from any directory after building the APK in Unity.
[CmdletBinding()]
param(
    [string]$PicoCli = 'pico-cli',
    [string]$Adb = 'adb',
    [string]$Apk = (Join-Path $PSScriptRoot '../Builds/Android/OrbitWorkspace.apk'),
    [string]$Avd = 'OrbitWorkspace'
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Apk -PathType Leaf)) {
    throw "Build the APK first with Orbit > Build PICO APK. Missing file: $Apk"
}
foreach ($tool in @($PicoCli, $Adb)) {
    if (!(Get-Command $tool -ErrorAction SilentlyContinue)) { throw "Tool not found: $tool" }
}
if ($env:OS -eq 'Windows_NT' -and ($env:UNITY_EDITOR -or $env:ANDROID_HOME)) {
    & (Join-Path $PSScriptRoot 'Test-PicoApk.ps1') -Apk $Apk
}

# Look up the named AVD. Never deploy to a phone or headset connected over USB.
function Find-OrbitEmulator {
    $devices = & $Adb devices
    if ($LASTEXITCODE) { throw 'Could not list ADB devices.' }
    foreach ($line in $devices) {
        if ($line -notmatch '^(emulator-[0-9]+)\s+device\s*$') { continue }
        $serial = $Matches[1]
        $name = & $Adb -s $serial emu avd name
        if (!$LASTEXITCODE -and ($name -contains $Avd)) {
            $boot = & $Adb -s $serial shell getprop sys.boot_completed
            if (!$LASTEXITCODE -and ($boot -contains '1')) { return $serial }
        }
    }
}

function Wait-OrbitEmulator([int]$seconds) {
    # ADB can briefly list an already running AVD as offline after Unity exits.
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        $serial = Find-OrbitEmulator
        if ($serial) { return $serial }
        Start-Sleep -Milliseconds 500
    } while ($timer.Elapsed.TotalSeconds -lt $seconds)
}

$device = Wait-OrbitEmulator 5
if (!$device) {
    & $PicoCli emulator start --avd $Avd
    if ($LASTEXITCODE) { throw "Cannot start $Avd. Create it first with pico-cli emulator create --avd $Avd." }
    $device = Wait-OrbitEmulator 60
}
if (!$device) { throw "Could not identify $Avd through ADB. No APK installed." }

& $PicoCli app install (Resolve-Path -LiteralPath $Apk).Path --device $device --replace
if ($LASTEXITCODE) { throw 'Installing the APK failed.' }
& $PicoCli app launch com.atorcam102.orbitworkspace --device $device
if ($LASTEXITCODE) { throw 'Launching Orbit failed.' }
Write-Output "Orbit started on $Avd ($device). Check the scene in the emulator."
