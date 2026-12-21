param(
    [Parameter(Mandatory)][ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')][string]$Version,
    [Parameter(Mandatory)][string]$Published,
    [Parameter(Mandatory)][string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
$publishedPath = (Resolve-Path -LiteralPath $Published).Path
$target = [IO.Path]::GetFullPath($OutputDirectory)
$entry = 'Birdblob.exe'
$legacyEntry = 'Birdblob.NativePreview.exe'
$exe = Get-Item -LiteralPath (Join-Path $publishedPath $entry)
if ($exe.VersionInfo.ProductVersion.Split('+')[0] -cne $Version -or
    @(Get-ChildItem -LiteralPath $publishedPath -File -Filter '*.exe').Count -ne 1 -or
    (Test-Path -LiteralPath (Join-Path $publishedPath 'Birdblob-Test-Data'))) {
    throw 'Expected a clean portable build with a single application at the requested version.'
}
$downloads = "Birdblob-Windows-x64-v$Version-portable.zip"
# The filename and entry name are part of the v0.10.3 client's update protocol.
$legacy = "Birdblob-Windows-x64-v$Version.zip"
foreach ($name in @($downloads, $legacy, 'SHA256SUMS.txt', 'windows-portable.json')) {
    if (Test-Path -LiteralPath (Join-Path $target $name)) { throw "Output already exists: $name" }
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
$portablePath = Join-Path $target $downloads
$legacyPath = Join-Path $target $legacy
Compress-Archive -Path (Join-Path $publishedPath '*') -DestinationPath $portablePath
$zip = [IO.Compression.ZipFile]::Open($legacyPath, [IO.Compression.ZipArchiveMode]::Create)
try { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $exe.FullName, $legacyEntry) }
finally { $zip.Dispose() }

$expected = (Get-FileHash -LiteralPath $exe.FullName).Hash
foreach ($package in @(@{Path=$portablePath; Entry=$entry}, @{Path=$legacyPath; Entry=$legacyEntry})) {
    $zip = [IO.Compression.ZipFile]::OpenRead($package.Path)
    try {
        $entries = @($zip.Entries | Where-Object FullName -Like '*.exe')
        if ($entries.Count -ne 1 -or $entries[0].FullName -cne $package.Entry) {
            throw "Unexpected executable entries in $($package.Path)."
        }
        $stream = $entries[0].Open()
        try { $digest = (Get-FileHash -InputStream $stream).Hash }
        finally { $stream.Dispose() }
        if ($digest -cne $expected) { throw "Packaged executable does not match the original: $($package.Path)" }
    } finally { $zip.Dispose() }
}
$compatHash = (Get-FileHash -LiteralPath $legacyPath).Hash.ToLowerInvariant()
$portableHash = (Get-FileHash -LiteralPath $portablePath).Hash.ToLowerInvariant()
@("$portableHash  $downloads", "$compatHash  $legacy") |
    Set-Content -LiteralPath (Join-Path $target 'SHA256SUMS.txt') -Encoding ascii
[ordered]@{schema=1; version=$Version; bytes=(Get-Item -LiteralPath $legacyPath).Length; sha256=$compatHash} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $target 'windows-portable.json') -Encoding ascii
Get-Item -LiteralPath $portablePath,$legacyPath | Select-Object Name,Length
