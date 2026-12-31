# Package a regular Win64 player without symbols, verification code or previous builds.
[CmdletBinding()]
param(
    [string]$PlayerDirectory = (Join-Path (Split-Path $PSScriptRoot) 'Builds/Windows'),
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9_-]*$')]
    [string]$Name = 'Orbit-Workspace-Windows'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$target = Join-Path $root "Builds/$Name"
$archive = "$target.zip"
if ((Test-Path -LiteralPath $target) -or (Test-Path -LiteralPath $archive)) {
    throw 'Package already exists. Use -Name to keep both versions.'
}
$player = (Resolve-Path -LiteralPath $PlayerDirectory).Path
$info = Get-Content -LiteralPath "$player/OrbitWorkspace_Data/app.info" -Encoding UTF8
if ($info[1] -cne 'Orbit Workspace') { throw 'Expected a regular Orbit Workspace player.' }
$assembly = [IO.File]::ReadAllBytes("$player/OrbitWorkspace_Data/Managed/Assembly-CSharp.dll")
$symbols = [Text.Encoding]::ASCII.GetString($assembly)
if ($symbols -match 'WindowsSmoke|PlacementRecovery' -or $symbols -notmatch 'QuickBoard') {
    throw 'Build the current production player with Orbit > Build Windows preview.'
}
$parts = @('OrbitWorkspace.exe', 'OrbitWorkspace_Data', 'UnityPlayer.dll', 'MonoBleedingEdge',
    'UnityCrashHandler64.exe', 'D3D12', 'dstorage.dll', 'dstoragecore.dll')
$docs = @('Inicio-rapido.md', 'Orbit-Inicio.png', 'Orbit-Paneles.png', 'Orbit-Cards.pdf',
    'Orbit-Tarjetas.pdf', 'Inter-OFL.txt', 'JetBrainsMono-OFL.txt', 'Artwork.md')
foreach ($part in $parts) {
    if (!(Test-Path -LiteralPath "$player/$part")) { throw "Missing $part. Rebuild the Win64 player." }
}
New-Item -ItemType Directory -Path "$target/Docs" -Force | Out-Null
foreach ($part in $parts) {
    Copy-Item -LiteralPath "$player/$part" -Destination $target -Recurse
}
foreach ($doc in $docs) {
    if ($doc.EndsWith('.md')) {
        # The portable folder has no Unity source tree. Point source links at the public repository.
        $text = Get-Content -Raw -Encoding UTF8 -LiteralPath "$root/Docs/$doc"
        $repo = 'https://github.com/atorcam102/Orbit-Workspace'
        $text = $text.Replace('](../Assets/', "]($repo/blob/main/Assets/").Replace('](../Tools/', "]($repo/tree/main/Tools/")
        [IO.File]::WriteAllText("$target/Docs/$doc", $text)
    } else {
        Copy-Item -LiteralPath "$root/Docs/$doc" -Destination "$target/Docs"
    }
}
Copy-Item -LiteralPath "$root/Docs/LEEME.txt" -Destination $target
$files = Get-ChildItem -LiteralPath $target -File -Recurse -Force
if ($files | Where-Object { $_.Name -match '\.(pdb|log|key|pem|keystore)$|^\.env' }) {
    throw 'Unexpected debug or private files. Rebuild in a clean output directory.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($target, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    if (($zip.Entries | Where-Object { $_.Name }).Count -ne $files.Count) { throw 'ZIP file count mismatch.' }
    foreach ($file in $files) {
        $path = $Name + $file.FullName.Substring($target.Length).Replace('\', '/')
        $entry = $zip.GetEntry($path)
        if (!$entry -or $entry.Length -ne $file.Length) { throw "Missing or incomplete ZIP entry $path" }
    }
} finally { $zip.Dispose() }
Get-FileHash -LiteralPath $archive -Algorithm SHA256
