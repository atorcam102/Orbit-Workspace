# Run the Unity-independent checks with Visual Studio Build Tools and .NET Framework.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler = & $vswhere -latest -products '*' -find 'MSBuild\Current\Bin\Roslyn\csc.exe' |
    Select-Object -First 1
if (!$compiler) { throw 'Install Visual Studio Build Tools with Roslyn.' }
$http = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/System.Net.Http.dll'
$files = (Get-ChildItem (Join-Path $root 'Assets/Orbit/Core') -Filter '*.cs').FullName
$exe = Join-Path ([IO.Path]::GetTempPath()) ("OrbitTests-" + [guid]::NewGuid() + ".exe")
try {
    & $compiler /nologo /warnaserror+ /langversion:9 "/reference:$http" "/out:$exe" $files "$PSScriptRoot/CoreTests.cs"
    if ($LASTEXITCODE) { throw 'Core compilation failed.' }
    & $exe
    if ($LASTEXITCODE) { throw 'Core tests failed.' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
