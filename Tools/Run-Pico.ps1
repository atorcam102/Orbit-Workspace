# Run from any directory after building the APK in Unity.
[CmdletBinding()]
param(
    [string]$PicoCli = 'pico-cli',
    [string]$Adb = 'adb',
    [string]$Apk = (Join-Path $PSScriptRoot '../Builds/Android/OrbitWorkspace.apk'),
    [string]$Avd = 'OrbitWorkspace',
    [ValidateSet('auto', 'left', 'right')]
    [string]$Hand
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

function Get-OrbitInstalledHash([string]$serial) {
    # Do not stop a running board to reinstall the same build. Only accept the
    # package manager's single-file base APK path as an argument to adb shell.
    $files = @(& $Adb -s $serial shell pm path com.atorcam102.orbitworkspace)
    if ($LASTEXITCODE -or $files.Count -ne 1 -or
        $files[0] -notmatch '^package:(/data/app/[A-Za-z0-9_~./+=-]+/base\.apk)$') { return }
    $path = $Matches[1]
    $result = & $Adb -s $serial shell sha256sum $path
    if (!$LASTEXITCODE -and "$result" -match '^([0-9a-f]{64})\s') { return $Matches[1] }
}

# Unlike app launch, emulator input commands have no --device selector.
function Set-OrbitEmulatorHand([string]$serial, [string]$choice) {
    $devices = @(& $Adb devices | Where-Object { $_ -match '^emulator-[0-9]+\s' })
    if ($LASTEXITCODE -or $devices.Count -ne 1 -or $devices[0] -notmatch "^$serial\s+device\s*$") {
        throw 'Hand selection requires a single running emulator. Close other emulators or omit -Hand.'
    }
    function Read-OrbitInput {
        $json = & $PicoCli emulator input status --format json
        if ($LASTEXITCODE) { throw 'Cannot query PICO Emulator input.' }
        $status = $json | ConvertFrom-Json
        if ($status.tool_status -ne 'SUCCESS' -or !$status.data.mode) { throw 'Invalid PICO input status.' }
        return $status.data
    }
    function Switch-OrbitInput([string]$mode) {
        & $PicoCli emulator input mode $mode | Out-Null
        if ($LASTEXITCODE) { throw "Cannot select $mode. Choose Eye Gesture Mode in the emulator." }
    }

    $inputState = Read-OrbitInput
    $switchHand = $choice -ne 'auto' -and $inputState.onlineHand -ne $choice
    if ($switchHand -or $inputState.mode -ne 'eye_hand') {
        if ($inputState.inputActive -or $inputState.handActive -or $inputState.gazeActive) {
            throw 'Release the current gesture before changing hands.'
        }
        # The emulator uses the last selected controller side for its simulated hand.
        if ($switchHand) { Switch-OrbitInput "controller_$choice" }
        Switch-OrbitInput 'eye_hand'
        $inputState = Read-OrbitInput
    }
    if ($inputState.mode -ne 'eye_hand' -or $inputState.onlineHand -notin @('left', 'right') -or
        ($choice -ne 'auto' -and $inputState.onlineHand -ne $choice)) {
        throw 'PICO did not confirm the requested hand. Check pico-cli emulator input status.'
    }
    Write-Output "Eye Gesture Mode is ready. Simulated hand is $($inputState.onlineHand)."
}

$device = Wait-OrbitEmulator 5
if (!$device) {
    & $PicoCli emulator start --avd $Avd
    if ($LASTEXITCODE) { throw "Cannot start $Avd. Create it first with pico-cli emulator create --avd $Avd." }
    $device = Wait-OrbitEmulator 60
}
if (!$device) { throw "Could not identify $Avd through ADB. No APK installed." }

$hash = (Get-FileHash -LiteralPath $Apk -Algorithm SHA256).Hash
if ((Get-OrbitInstalledHash $device) -eq $hash) {
    Write-Output "Identical APK already installed on $Avd. Keeping the current session."
} else {
    & $PicoCli app install (Resolve-Path -LiteralPath $Apk).Path --device $device --replace
    if ($LASTEXITCODE) { throw 'Installing the APK failed.' }
    $installed = Get-OrbitInstalledHash $device
    if ($installed -and $installed -ne $hash) { throw 'Installed APK differs from the requested build.' }
}
& $PicoCli app launch com.atorcam102.orbitworkspace --device $device
if ($LASTEXITCODE) { throw 'Launching Orbit failed.' }
Write-Output "Orbit started on $Avd ($device). Check the scene in the emulator."
if ($Hand) { Set-OrbitEmulatorHand $device $Hand.ToLowerInvariant() }
