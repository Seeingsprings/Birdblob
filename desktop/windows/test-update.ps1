param(
    [Parameter(Mandatory)][string]$BasePackage,
    [Parameter(Mandatory)][string]$NextPackage
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run = Join-Path $root ('output/updates/test-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$install = Join-Path $run 'install'
$profile = Join-Path $run 'profile'
$base = (Resolve-Path -LiteralPath $BasePackage).Path
$next = (Resolve-Path -LiteralPath $NextPackage).Path
$index = 'releases.win-x64.json'
$baseEntry = (Get-Content -Raw -LiteralPath (Join-Path $base "assets/$index") | ConvertFrom-Json).Assets[0]
$nextEntry = (Get-Content -Raw -LiteralPath (Join-Path $next "assets/$index") | ConvertFrom-Json).Assets[0]
if ($baseEntry.PackageId -ne 'Birdblob.UpdateQA' -or $nextEntry.PackageId -ne 'Birdblob.UpdateQA' -or
    [version]$nextEntry.Version -le [version]$baseEntry.Version) {
    throw 'Pass two -LocalTest builds in increasing version order.'
}
$exeName = 'Birdblob.NativePreview.exe'
$exe = Join-Path $install "current/$exeName"
$setup = Join-Path $base 'assets/Birdblob.UpdateQA-win-x64-Setup.exe'
$finish = Join-Path $run 'install.json'
$baseFeed = Join-Path $base 'assets'
$nextFeed = Join-Path $next 'assets'
$badFeed = Join-Path $run 'bad-feed'
$previewFeed = Join-Path $run 'preview-feed'
$previousFeed = $env:BIRDBLOB_UPDATE_QA_FEED
$previousProfile = $env:BIRDBLOB_UPDATE_QA_PROFILE
New-Item -ItemType Directory -Path $badFeed, $previewFeed | Out-Null
$env:BIRDBLOB_UPDATE_QA_PROFILE = $profile

function Invoke-Hidden([string]$File, [string[]]$Arguments) {
    $process = Start-Process -FilePath $File -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(90000)) {
        $process.Kill()
        throw "Timed out running $File"
    }
    return $process.ExitCode
}
function Assert-Report([string]$Path, [string]$Action, [string]$Version) {
    if (!(Test-Path -LiteralPath $Path)) { throw "Missing QA report: $Path" }
    $result = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    if ($result.error) { throw $result.error }
    if ($result.action -ne $Action -or $result.version -ne $Version) {
        throw "Expected $Action at $Version, got $($result.action) at $($result.version)."
    }
    Write-Host "Passed: $Action ($Version)"
}
$script:check = 0
function Invoke-Probe([string]$Action, [string]$Version, [string]$File = $exe) {
    $report = Join-Path $run ('{0}-{1}.json' -f (++$script:check), $Action)
    $code = Invoke-Hidden $File @("--update-smoke=$Action", ('"--report=' + $report + '"'))
    Assert-Report $report $Action $Version
    if ($code -ne 0) { throw "QA probe exited $code." }
}
function Damage-Package([string]$Path) {
    $stream = [IO.File]::Open($Path, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite)
    try { $byte = $stream.ReadByte(); $stream.Position = 0; $stream.WriteByte($byte -bxor 1) }
    finally { $stream.Dispose() }
}

try {
    $env:BIRDBLOB_UPDATE_QA_FEED = $nextFeed
    Invoke-Probe 'portable' $baseEntry.Version (Join-Path $base "publish/$exeName")
    if ((Invoke-Hidden $setup @('--silent', '--installto', ('"' + $install + '"'))) -ne 0 -or
        !(Test-Path -LiteralPath $exe)) { throw 'QA setup did not install.' }
    Invoke-Probe 'seed' $baseEntry.Version
    Invoke-Probe 'check' $baseEntry.Version
    if (Test-Path -LiteralPath (Join-Path $install "packages/$($nextEntry.FileName)")) {
        throw 'Checking for updates must not download a package.'
    }

    $env:BIRDBLOB_UPDATE_QA_FEED = Join-Path $run 'unavailable'
    Invoke-Probe 'none' $baseEntry.Version
    $nextManifest = Get-Content -Raw -LiteralPath (Join-Path $nextFeed $index) | ConvertFrom-Json
    $nextManifest.Assets[0].Version = "$($nextEntry.Version)-rc.1"
    $nextManifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $previewFeed $index)
    $env:BIRDBLOB_UPDATE_QA_FEED = $previewFeed
    Invoke-Probe 'none' $baseEntry.Version

    Copy-Item -LiteralPath (Join-Path $nextFeed $index) -Destination $badFeed
    $badPackage = Join-Path $badFeed $nextEntry.FileName
    Copy-Item -LiteralPath (Join-Path $nextFeed $nextEntry.FileName) -Destination $badPackage
    Damage-Package $badPackage
    $env:BIRDBLOB_UPDATE_QA_FEED = $badFeed
    Invoke-Probe 'corrupt' $baseEntry.Version
    Invoke-Probe 'inspect' $baseEntry.Version

    $env:BIRDBLOB_UPDATE_QA_FEED = $nextFeed
    Invoke-Probe 'stage' $baseEntry.Version
    Invoke-Probe 'inspect' $baseEntry.Version
    Damage-Package (Join-Path $install "packages/$($nextEntry.FileName)")
    Invoke-Probe 'corrupt' $baseEntry.Version
    Invoke-Probe 'save-fails' $baseEntry.Version
    Invoke-Probe 'inspect' $baseEntry.Version
    if ((Invoke-Hidden $exe @('--update-smoke=install', ('"--report=' + $finish + '"'))) -ne 0) {
        throw 'Could not start the update. Check install.json.'
    }
    for ($i = 0; $i -lt 160 -and !(Test-Path -LiteralPath $finish); $i++) { Start-Sleep -Milliseconds 500 }
    Assert-Report $finish 'verify' $nextEntry.Version
    $env:BIRDBLOB_UPDATE_QA_FEED = $baseFeed
    Invoke-Probe 'none' $nextEntry.Version
    Write-Host "Update QA reports: $run"
} finally {
    $env:BIRDBLOB_UPDATE_QA_FEED = $previousFeed
    $env:BIRDBLOB_UPDATE_QA_PROFILE = $previousProfile
    $uninstaller = Join-Path $install 'Update.exe'
    if (Test-Path -LiteralPath $uninstaller) {
        if ((Invoke-Hidden $uninstaller @('uninstall', '--silent')) -ne 0) { Write-Warning "Remove Birdblob Update QA from Installed apps." }
    }
}
