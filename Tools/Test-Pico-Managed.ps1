# Check Android-only source against the PICO and Unity assemblies from a Win64 import.
# This does not produce an APK, run the native plugin or need Android Build Support.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $project = Get-ChildItem 'Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$project) { throw 'Import the project in Unity for Windows before running this check.' }
    $arguments = Get-Content -Encoding UTF8 -LiteralPath $project.FullName
    $engine = $arguments | Where-Object { $_ -match '/UnityEngine.CoreModule.dll"$' } | Select-Object -First 1
    if ($engine -notmatch '^-r:"(.+)/Managed/UnityEngine/UnityEngine.CoreModule.dll"$') {
        throw 'Cannot locate the Unity installation from this import.'
    }
    $sdk = Join-Path $Matches[1] 'DotNetSdk'
    $compiler = Get-ChildItem "$sdk/sdk/*/Roslyn/bincore/csc.dll" | Select-Object -First 1
    if (!$compiler) { throw 'Unity bundled Roslyn is required.' }
    if (!($arguments -match 'ByteDance.PICO.XR.ref.dll') -or !($arguments -match 'Unity.XR.ARSubsystems.ref.dll')) {
        throw 'Reimport the PICO and AR Foundation packages in Unity.'
    }
    $lines = @($arguments | Where-Object {
        $_ -match '^-r:|^-define:|^/nowarn:' -and
        $_ -notmatch '^-define:UNITY_(EDITOR|STANDALONE)|^-define:PLATFORM_STANDALONE|^-r:.+\.Editor\.ref\.dll'
    })
    $lines += @('/target:library','/nologo','/nostdlib+','/warnaserror+','/langversion:9',
        '-define:UNITY_ANDROID','-define:ENABLE_PICO_XR_SDK','-out:"Logs/OrbitAndroidManaged.dll"')
    $lines += Get-ChildItem 'Assets/Orbit/Core/*.cs','Assets/Orbit/Runtime/*.cs' |
        ForEach-Object { '"' + $_.FullName + '"' }
    New-Item -ItemType Directory -Force -Path Logs | Out-Null
    $lines | Set-Content -Encoding UTF8 -LiteralPath 'Logs/OrbitAndroidManaged.rsp'
    & "$sdk/dotnet.exe" $compiler.FullName /noconfig '@Logs/OrbitAndroidManaged.rsp'
    if ($LASTEXITCODE) { throw 'Android managed-code checks failed.' }
    'PASS Android source compiled against local Unity and PICO assemblies. An APK and device test are still required.'
} finally {
    Pop-Location
}
