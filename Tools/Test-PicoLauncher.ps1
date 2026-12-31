# Exercise the launcher without a device, APK, Unity installation or PICO CLI.
$ErrorActionPreference = 'Stop'
$fixture = $PSCommandPath
$digest = (Get-FileHash -LiteralPath $fixture).Hash
$runner = Join-Path $PSScriptRoot 'Run-Pico.ps1'
$LASTEXITCODE = 0

function Read-OrbitTestAdb {
    switch ($args -join ' ') {
        'devices' {
            "emulator-5554`tdevice"
            "example-usb`tdevice"
            if ($mock.extra) { "emulator-5556`tdevice" }
        }
        '-s emulator-5554 emu avd name' { 'OrbitWorkspace' }
        '-s emulator-5554 shell getprop sys.boot_completed' { '1' }
        '-s emulator-5554 shell pm path com.atorcam102.orbitworkspace' { 'package:/data/app/test/base.apk' }
        '-s emulator-5554 shell sha256sum /data/app/test/base.apk' { "$digest  /data/app/test/base.apk" }
        default { throw "Unexpected ADB call $args" }
    }
}

function Invoke-OrbitTestPico {
    $line = $args -join ' '
    if ($line -eq 'app launch com.atorcam102.orbitworkspace --device emulator-5554') {
        $mock.launched++
    } elseif ($line -eq 'emulator input status --format json') {
        $mock.reads++
        @{tool_status='SUCCESS'; data=$mock.state} | ConvertTo-Json
    } elseif ($line -match '^emulator input mode (controller_left|controller_right|eye_hand)$') {
        $mode = $Matches[1]
        $mock.writes += $mode
        $mock.state.mode = $mode
        if (!$mock.stuck -and $mode.StartsWith('controller_')) {
            $mock.state.onlineHand = $mode.Substring(11)
        }
    } else { throw "Unexpected PICO call $line" }
}

function Confirm-OrbitLaunch($case, $hand, $modes, $failure = '') {
    $mock = @{
        extra = $case -eq 'multiple'
        stuck = $case -eq 'unchanged'
        reads = 0
        writes = @()
        launched = 0
        state = @{mode='eye_hand'; onlineHand='right'; inputActive=($case -eq 'busy')}
    }
    if ($case -eq 'controller') { $mock.state.mode = 'controller_right' }
    $options = @{Adb='Read-OrbitTestAdb'; PicoCli='Invoke-OrbitTestPico'; Apk=$fixture}
    if ($hand) { $options.Hand = $hand }
    $errorText = ''
    try { & $runner @options | Out-Null } catch { $errorText = $_.Exception.Message }
    if (($failure -and !$errorText.StartsWith($failure)) -or (!$failure -and $errorText) -or
        $mock.launched -ne 1 -or ($mock.writes -join ',') -ne $modes -or
        (!$hand -and $mock.reads -ne 0)) { throw "Failed $case. Calls $($mock.writes). $errorText" }
    Write-Output "PASS $case"
}

# The APK validator has its own integration check. Do not send it a script fixture.
$unity = $env:UNITY_EDITOR
$android = $env:ANDROID_HOME
try {
    $env:UNITY_EDITOR = $env:ANDROID_HOME = $null
    Confirm-OrbitLaunch 'preserve' '' ''
    Confirm-OrbitLaunch 'same' 'right' ''
    Confirm-OrbitLaunch 'controller' 'auto' 'eye_hand'
    Confirm-OrbitLaunch 'switch' 'Left' 'controller_left,eye_hand'
    Confirm-OrbitLaunch 'multiple' 'left' '' 'Hand selection requires'
    Confirm-OrbitLaunch 'busy' 'left' '' 'Release the current gesture'
    Confirm-OrbitLaunch 'unchanged' 'left' 'controller_left,eye_hand' 'PICO did not confirm'
} finally {
    $env:UNITY_EDITOR = $unity
    $env:ANDROID_HOME = $android
}
