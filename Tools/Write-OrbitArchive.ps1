# Both release scripts stage exactly one folder in Builds, then verify every compressed byte.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Directory)
$ErrorActionPreference = 'Stop'
$root = Get-Item -LiteralPath $Directory
$builds = (Resolve-Path -LiteralPath "$PSScriptRoot/../Builds").Path
if (!$root.PSIsContainer -or $root.Parent.FullName -ne $builds -or
    ($root.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw 'Select a release directory directly inside Builds.'
}
$archive = $root.FullName + '.zip'
if (Test-Path -LiteralPath $archive) { throw 'Archive already exists. Choose another package name.' }
$items = Get-ChildItem -LiteralPath $root.FullName -Recurse -Force
foreach ($item in $items) {
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        $item.Name -match '\.(pdb|log|key|pem|jks|keystore|pfx|p12)$|^\.env|^\.git$|BackUpThisFolder') {
        throw 'Unexpected link, debugging data or private file. Rebuild in a clean output directory.'
    }
}
$files = @($items | Where-Object { !$_.PSIsContainer } | Sort-Object FullName)
if (!$files.Count) { throw 'Cannot archive an empty directory.' }
$index = Join-Path $root.FullName 'SHA256SUMS.txt'
if (Test-Path -LiteralPath $index) { throw 'A checksum manifest already exists.' }
$digests = @{}
$lines = foreach ($file in $files) {
    $path = $file.FullName.Substring($root.FullName.Length + 1).Replace('\', '/')
    $digests[$path] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$($digests[$path])  $path"
}
[IO.File]::WriteAllText($index, ($lines -join "`n") + "`n")
$digests['SHA256SUMS.txt'] = (Get-FileHash -LiteralPath $index -Algorithm SHA256).Hash

Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($root.FullName, $archive, [IO.Compression.CompressionLevel]::Optimal, $true)
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    if (@($zip.Entries | Where-Object { $_.Name }).Count -ne $digests.Count) { throw 'ZIP file count mismatch.' }
    foreach ($path in $digests.Keys) {
        $entry = $zip.GetEntry($root.Name + '/' + $path)
        if (!$entry) { throw "Missing ZIP entry $path" }
        $stream = $entry.Open()
        try {
            $saved = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash
            if ($saved -ne $digests[$path]) { throw "ZIP checksum mismatch for $path" }
        } finally { $stream.Dispose() }
    }
} finally { $zip.Dispose() }
Write-Output "PASS $($digests.Count) ZIP entries verified by SHA-256."
Get-FileHash -LiteralPath $archive -Algorithm SHA256
