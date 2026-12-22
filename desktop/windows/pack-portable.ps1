param(
    [Parameter(Mandatory)][ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')][string]$Version,
    [Parameter(Mandatory)][string]$Published,
    [Parameter(Mandatory)][string]$OutputDirectory,
    [string]$ReleaseNotes, [string]$ReleaseNotesEnglish
)
$ErrorActionPreference = 'Stop'
$notes = if ($ReleaseNotes) { [IO.File]::ReadAllText((Resolve-Path -LiteralPath $ReleaseNotes).Path).Trim() }
$notesEn = if ($ReleaseNotesEnglish) { [IO.File]::ReadAllText((Resolve-Path -LiteralPath $ReleaseNotesEnglish).Path).Trim() }
$publishedPath = (Resolve-Path -LiteralPath $Published).Path
$target = [IO.Path]::GetFullPath($OutputDirectory)
$entry = 'Birdblob.exe'
$exe = Get-Item -LiteralPath (Join-Path $publishedPath $entry)
if ($exe.VersionInfo.ProductVersion.Split('+')[0] -cne $Version -or
    @(Get-ChildItem -LiteralPath $publishedPath -File -Filter '*.exe').Count -ne 1 -or
    (Test-Path -LiteralPath (Join-Path $publishedPath 'Birdblob-Test-Data'))) {
    throw 'Expected a clean portable build with a single application at the requested version.'
}
$downloads = "Birdblob-Windows-x64-v$Version-portable.zip"
$manifestName = 'windows-portable-v2.json'
foreach ($name in @($downloads, 'SHA256SUMS.txt', $manifestName)) {
    if (Test-Path -LiteralPath (Join-Path $target $name)) { throw "Output already exists: $name" }
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
$portablePath = Join-Path $target $downloads
Compress-Archive -Path (Join-Path $publishedPath '*') -DestinationPath $portablePath

$expected = (Get-FileHash -LiteralPath $exe.FullName).Hash
$zip = [IO.Compression.ZipFile]::OpenRead($portablePath)
try {
    $entries = @($zip.Entries | Where-Object FullName -Like '*.exe')
    if ($entries.Count -ne 1 -or $entries[0].FullName -cne $entry) {
        throw "Unexpected executable entries in $portablePath"
    }
    $stream = $entries[0].Open()
    try { $digest = (Get-FileHash -InputStream $stream).Hash }
    finally { $stream.Dispose() }
    if ($digest -cne $expected) { throw "Packaged executable does not match the original: $portablePath" }
} finally { $zip.Dispose() }

$portableHash = (Get-FileHash -LiteralPath $portablePath).Hash.ToLowerInvariant()
$manifest = [ordered]@{schema=2; version=$Version; bytes=(Get-Item -LiteralPath $portablePath).Length; sha256=$portableHash}
if ($notes) { $manifest['notes'] = $notes }
if ($notesEn) { $manifest['notesEn'] = $notesEn }
$json = $manifest | ConvertTo-Json -Compress
if ([Text.Encoding]::UTF8.GetByteCount($json) -gt 4096) {
    throw 'Shorten the release notes: the portable manifest must fit in 4096 bytes.'
}
"$portableHash  $downloads" | Set-Content -LiteralPath (Join-Path $target 'SHA256SUMS.txt') -Encoding ascii
[IO.File]::WriteAllText((Join-Path $target $manifestName), $json)
Get-Item -LiteralPath $portablePath | Select-Object Name,Length
