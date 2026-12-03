param(
    [Parameter(Mandatory)][ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')][string]$Version,
    [string]$Dotnet = 'dotnet', [string]$Vpk = 'vpk', [string]$OutputDirectory,
    [string]$WebDemo, [string]$ReleaseNotes, [switch]$LocalTest
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$vpk = (Get-Command $Vpk -ErrorAction Stop).Source
$vpkVersion = & $vpk -h | Out-String
if ($LASTEXITCODE -ne 0 -or $vpkVersion -notmatch '\b1\.2\.161\b') { throw 'Install vpk 1.2.161 to match the app.' }

if (!$LocalTest) {
    if (!$env:VPK_SIGN_PARAMS -and !$env:VPK_AZURE_TRUSTED_SIGN_FILE -and !$env:VPK_SIGN_TEMPLATE) {
        throw 'Set up Windows signing before packing a public installer. Use -LocalTest for an unsigned QA package.'
    }
    if (!$WebDemo -or !(Test-Path -LiteralPath $WebDemo -PathType Leaf)) {
        throw 'Build the offline Demo from the same source and pass its HTML path through -WebDemo.'
    }
}
$id = if ($LocalTest) { 'Birdblob.UpdateQA' } else { 'Birdblob' }
$title = if ($LocalTest) { 'Birdblob Update QA' } else { 'Birdblob' }
$target = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $root "output/updates/$id/$Version" }
if ((Test-Path -LiteralPath $target) -and (Get-ChildItem -LiteralPath $target -Force | Select-Object -First 1)) {
    throw "Use a fresh output directory: $target"
}
$published = Join-Path $target 'publish'
$assets = Join-Path $target 'assets'
$entry = 'Birdblob.NativePreview.exe'
& (Join-Path $PSScriptRoot 'publish-preview.ps1') -Dotnet $Dotnet -OutputDirectory $published -Version $Version -UpdateQa:$LocalTest
$packArgs = @('--skip-updates', 'pack', '--packId', $id, '--packTitle', $title, '--packAuthors', 'Birdblob', '--packVersion', $Version,
    '--runtime', 'win-x64', '--channel', 'win-x64', '--delta', 'None', '--noPortable',
    '--mainExe', $entry, '--icon', (Join-Path $root 'assets/icons/icon.ico'), '--packDir', $published,
    '--outputDir', $assets, '--shortcuts', 'StartMenuRoot')
if ($ReleaseNotes) { $packArgs += @('--releaseNotes', (Resolve-Path -LiteralPath $ReleaseNotes).Path) }
& $vpk @packArgs
if ($LASTEXITCODE -ne 0) { throw "Velopack packaging failed ($LASTEXITCODE)." }

$feed = Join-Path $assets 'releases.win-x64.json'
$manifest = Get-Content -LiteralPath $feed -Raw | ConvertFrom-Json
$full = @($manifest.Assets)
if ($full.Count -ne 1 -or $full[0].PackageId -ne $id -or $full[0].Version -ne $Version -or
    $full[0].SHA256 -notmatch '^[0-9a-fA-F]{64}$' -or $full[0].FileName -notlike '*-full.nupkg') {
    throw 'Expected exactly one full package for this version and its SHA-256 in the feed.'
}
$package = Join-Path $assets $full[0].FileName
if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $full[0].SHA256) {
    throw 'Packaged payload does not match the update feed.'
}
$setup = @(Get-ChildItem -LiteralPath $assets -Filter '*Setup.exe' -File)
if ($setup.Count -ne 1) { throw 'Expected exactly one Windows installer.' }
if (!$LocalTest) {
    if ((Get-AuthenticodeSignature -LiteralPath $setup[0].FullName).Status -ne 'Valid') {
        throw 'The installer is missing a valid Windows code signature.'
    }
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($name in @($entry, 'Squirrel.exe')) {
            $payload = @($archive.Entries | Where-Object Name -eq $name)
            if ($payload.Count -ne 1) { throw "Missing signed payload: $name" }
            $file = Join-Path $target $name
            [IO.Compression.ZipFileExtensions]::ExtractToFile($payload[0], $file, $false)
            if ((Get-AuthenticodeSignature -LiteralPath $file).Status -ne 'Valid') {
                throw "Missing a valid Windows code signature: $name"
            }
            if ($name -eq $entry) { Copy-Item -LiteralPath $file -Destination $published -Force }
        }
    } finally { $archive.Dispose() }
    Compress-Archive -Path (Join-Path $published '*') -DestinationPath (Join-Path $assets "Birdblob-Windows-x64-v$Version.zip")
    Copy-Item -LiteralPath $WebDemo -Destination (Join-Path $assets 'Birdblob-Web-Demo.html')
}
Get-ChildItem -LiteralPath $assets -File | Select-Object Name, Length
