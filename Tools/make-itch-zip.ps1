# Packs Builds\Web into Builds\CasinoExpress-web-itch.zip for itch.io: index.html at the top of the zip,
# forward slashes in the paths, the already-packed game files stored as they are.
# Run it after each web build (Unity menu: Casino Express > Build Web Version).
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$src = Join-Path $PSScriptRoot "..\Builds\Web"
$zip = Join-Path $PSScriptRoot "..\Builds\CasinoExpress-web-itch.zip"
if (-not (Test-Path (Join-Path $src "index.html"))) { "No web build in $src yet."; return }
if (Test-Path $zip) { Remove-Item -LiteralPath $zip }
$fs = [System.IO.File]::Open($zip, [System.IO.FileMode]::CreateNew)
$za = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create)
foreach ($f in Get-ChildItem $src -Recurse -File) {
  $name = $f.FullName.Substring($src.Length + 1).Replace('\', '/')
  $packed = $f.Extension -in '.unityweb', '.gz', '.br'
  $level = if ($packed) { [System.IO.Compression.CompressionLevel]::NoCompression } else { [System.IO.Compression.CompressionLevel]::Optimal }
  [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($za, $f.FullName, $name, $level) | Out-Null
}
$za.Dispose(); $fs.Dispose()
$check = [System.IO.Compression.ZipFile]::OpenRead($zip)
"{0}: {1:0.0} MB, {2} files, index.html at the top: {3}" -f $zip, ((Get-Item $zip).Length / 1MB), $check.Entries.Count, [bool]($check.Entries | ? { $_.FullName -eq 'index.html' })
$check.Dispose()
