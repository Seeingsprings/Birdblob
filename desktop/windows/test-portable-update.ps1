param(
    [Parameter(Mandatory)][string]$Base,
    [Parameter(Mandatory)][string]$Next,
    [ValidateSet('Birdblob.exe', 'Birdblob.NativePreview.exe')][string]$CurrentName = 'Birdblob.exe',
    [switch]$LockTarget
)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$root = Join-Path $repo ('output/portable-upgrade-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$baseExe = Get-ChildItem -LiteralPath $Base -File | Where-Object Name -in @('Birdblob.exe', 'Birdblob.NativePreview.exe')
$nextExe = Get-Item -LiteralPath (Join-Path $Next 'Birdblob.exe')
if (@($baseExe).Count -ne 1) { throw 'The base QA build must provide exactly one Birdblob executable.' }
$baseVersion = $baseExe.VersionInfo.ProductVersion.Split('+')[0]
$nextVersion = $nextExe.VersionInfo.ProductVersion.Split('+')[0]
if ([version]$baseVersion -ge [version]$nextVersion) { throw 'The local QA versions must increase.' }
$hashBase = (Get-FileHash -LiteralPath $baseExe.FullName).Hash
$hashNext = (Get-FileHash -LiteralPath $nextExe.FullName).Hash
$zipName = "Birdblob-Windows-x64-v$nextVersion-portable.zip"
$zip = Join-Path $root $zipName
$manifestName = 'windows-portable-v2.json'
$manifestPath = Join-Path $root $manifestName
$port = Join-Path $root 'port.txt'
$httpLog = Join-Path $root 'http.log'
$scratch = [Guid]::NewGuid().ToString('N')
$startupKey = "HKCU:\Software\Birdblob\StartupTest-$scratch"
$keys = @('BIRDBLOB_UPDATE_QA_FEED','BIRDBLOB_UPDATE_QA_PROFILE','BIRDBLOB_UPDATE_QA_STARTUP',
    'BIRDBLOB_PORTABLE_QA_URL','BIRDBLOB_PORTABLE_QA_REPORT','BIRDBLOB_PORTABLE_QA_FAIL_RESTART')
$original = @{}
foreach ($key in $keys) { $original[$key] = [Environment]::GetEnvironmentVariable($key) }
New-Item -ItemType Directory -Path $root | Out-Null
Write-Host "Local update QA: $root"
& (Join-Path $PSScriptRoot 'pack-portable.ps1') -Version $nextVersion -Published $Next -OutputDirectory $root
$sha = (Get-FileHash -LiteralPath $zip).Hash
$size = (Get-Item -LiteralPath $zip).Length
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json -AsHashtable
if ($manifest.schema -ne 2 -or $manifest.version -cne $nextVersion -or $manifest.bytes -ne $size -or
    $manifest.sha256 -ine $sha -or @(Get-ChildItem -LiteralPath $root -File -Filter '*.zip').Count -ne 1) {
    throw 'The new manifest must describe the only portable ZIP produced by the release packer.'
}
$app = $null

function Manifest([string]$Digest) {
    $manifest['sha256'] = $Digest
    [IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Compress))
}

function Wait-Until([scriptblock]$Condition, [int]$Seconds = 45) {
    $until = [DateTime]::UtcNow.AddSeconds($Seconds)
    do {
        if (& $Condition) { return }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $until)
    throw 'Timed out waiting for the local update.'
}

function Find-App {
    Get-CimInstance Win32_Process -Filter "Name='$CurrentName'" | Where-Object ExecutablePath -IEQ $app
}

function Stop-TestApp {
    if (!$app) { return }
    Find-App | ForEach-Object { Stop-Process -Id $_.ProcessId -ErrorAction SilentlyContinue }
}

function Probe([string]$Action, [int]$ExpectedExit = 0, [string]$Executable = $app) {
    $file = Join-Path $scenario "$Action.json"
    $p = Start-Process -FilePath $Executable -ArgumentList @("--update-smoke=$Action", ('"--report=' + $file + '"')) `
        -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(120000)) { throw "Timed out: $Action" }
    if ($p.ExitCode -ne $ExpectedExit -or !(Test-Path -LiteralPath $file)) {
        if (Test-Path -LiteralPath $file) { Get-Content -LiteralPath $file | Write-Host }
        throw "Unexpected result for '$Action' (exit $($p.ExitCode)). Use two -UpdateQa builds."
    }
    Get-Content -Raw -LiteralPath $file | ConvertFrom-Json
}

try {
    Manifest $sha
    $server = Start-Process -FilePath (Get-Command node -ErrorAction Stop).Source -WindowStyle Hidden -PassThru `
        -ArgumentList @(('"' + (Join-Path $PSScriptRoot 'portable-update-test-server.mjs') + '"'), ('"' + $root + '"'), ('"' + $zip + '"'))
    Wait-Until { Test-Path -LiteralPath $port } 10
    $env:BIRDBLOB_PORTABLE_QA_URL = 'http://127.0.0.1:' + (Get-Content -Raw -LiteralPath $port).Trim() + '/'
    $env:BIRDBLOB_UPDATE_QA_FEED = Join-Path $root 'unused-installer-feed'
    $cases = @('success', 'bad-checksum', 'failed-restart')
    if ($LockTarget) { $cases += 'locked-target' }
    $results = @()
    foreach ($case in $cases) {
        $scenario = Join-Path $root $case
        $profile = Join-Path $scenario 'profile'
        $app = Join-Path $scenario $CurrentName
        $save = Join-Path $profile 'birdblob-preview.v2.json'
        $env:BIRDBLOB_UPDATE_QA_PROFILE = $profile
        $env:BIRDBLOB_PORTABLE_QA_REPORT = Join-Path $scenario 'worker.json'
        $env:BIRDBLOB_PORTABLE_QA_FAIL_RESTART = if ($case -eq 'failed-restart') { '1' } else { '0' }
        $env:BIRDBLOB_UPDATE_QA_STARTUP = if ($case -eq 'success') { $scratch } else { '' }
        New-Item -ItemType Directory -Path $profile | Out-Null
        Copy-Item -LiteralPath $baseExe.FullName -Destination $app
        # This filename also exists inside the full ZIP and must not be extracted on update.
        $sentinel = Join-Path $scenario 'LICENSE.Birdblob.txt'
        Set-Content -LiteralPath $sentinel -Value 'Keep this file'
        Set-Content -LiteralPath $save -Encoding ascii -Value @'
{"version":2,"settings":{"birds":["crow"],"language":"en"},"profiles":[{"id":"qa-bird","nickname":"QA-Sentinel","perch":{"x":0.3,"y":0.5}}],"collection":["button"]}
'@
        $saveHash = (Get-FileHash -LiteralPath $save).Hash
        if ($case -eq 'success') {
            [void](Probe 'portable-check')
            if (@(Get-Content -LiteralPath $httpLog).Count -ne 1 -or
                (Get-Content -Raw -LiteralPath $httpLog).Trim() -cne "GET /$manifestName") {
                throw 'Checking for updates downloaded an asset.'
            }
            [void](Probe 'startup-enable')
        }
        if ($case -eq 'bad-checksum') {
            Manifest ('0' * 64)
            $failure = Probe 'portable-apply' 1
            if ($failure.error -notmatch 'checksum did not match' -or
                (Test-Path -LiteralPath $env:BIRDBLOB_PORTABLE_QA_REPORT) -or
                @(Get-ChildItem -LiteralPath $scenario -Filter '.birdblob-update-*' -Force).Count -ne 0) {
                throw 'A corrupt download was not rejected cleanly.'
            }
        } else {
            Manifest $sha
            $lock = if ($case -eq 'locked-target') { [IO.File]::Open($app, 'Open', 'Read', 'Read') }
            try {
                [void](Probe 'portable-apply')
                Wait-Until { Test-Path -LiteralPath $env:BIRDBLOB_PORTABLE_QA_REPORT }
                $worker = Get-Content -Raw -LiteralPath $env:BIRDBLOB_PORTABLE_QA_REPORT | ConvertFrom-Json
                $expected = if ($case -eq 'success') { 'updated' } else { 'rolled-back' }
                if ($worker.status -cne $expected -or $worker.target -ine $app) {
                    throw "Expected $expected for $case, got $($worker.status)."
                }
                Wait-Until { @(Find-App).Count -eq 1 }
                if ($case -eq 'success') { [void](Probe 'portable-startup') }
            } finally { if ($lock) { $lock.Dispose() }; Stop-TestApp }
        }
        $wantedHash = if ($case -eq 'success') { $hashNext } else { $hashBase }
        $saved = Get-Content -Raw -LiteralPath $save | ConvertFrom-Json
        $bird = $saved.profiles[0]
        # Restarting normally may normalize the save and add default fields without changing progress.
        $saveBytesUnchanged = (Get-FileHash -LiteralPath $save).Hash -eq $saveHash
        $progressUnchanged = $saved.version -eq 2 -and @($saved.profiles).Count -eq 1 -and
            $bird.id -ceq 'qa-bird' -and $bird.nickname -ceq 'QA-Sentinel' -and
            $bird.perch.x -eq 0.3 -and $bird.perch.y -eq 0.5 -and
            ($saved.settings.birds -join ',') -ceq 'crow' -and $saved.settings.language -ceq 'en' -and
            ($saved.collection -join ',') -ceq 'button'
        if ((Get-FileHash -LiteralPath $app).Hash -ine $wantedHash -or
            !$progressUnchanged -or ($case -eq 'bad-checksum' -and !$saveBytesUnchanged) -or
            (Get-Content -Raw -LiteralPath $sentinel).Trim() -cne 'Keep this file') {
            throw "The binary, isolated save, or adjacent user file was changed unexpectedly: $case."
        }
        $actual = (Get-Item -LiteralPath $app).VersionInfo.ProductVersion.Split('+')[0]
        $results += [pscustomobject]@{scenario=$case; passed=$true; executableName=$CurrentName; finalVersion=$actual;
            progressUnchanged=$progressUnchanged; saveBytesUnchanged=$saveBytesUnchanged}
        Write-Host "Passed: $case ($actual, isolated progress preserved)"
    }
    $requests = @(Get-Content -LiteralPath $httpLog)
    if (@($requests | Where-Object { $_ -ceq "GET /$zipName" }).Count -ne $cases.Count -or
        @($requests | Where-Object { $_ -cne "GET /$zipName" -and $_ -cne "GET /$manifestName" }).Count -ne 0) {
        throw 'All update attempts must use only the new manifest and the single portable ZIP.'
    }
    $report = Join-Path $root 'portable-update-results.json'
    $results | ConvertTo-Json | Set-Content -LiteralPath $report -Encoding utf8
    Write-Host "Verified local upgrade $baseVersion -> $nextVersion. Report: $report"
} finally {
    Stop-TestApp
    if ($server -and !$server.HasExited) { Stop-Process -Id $server.Id }
    if (Test-Path -LiteralPath $startupKey) { Remove-Item -LiteralPath $startupKey }
    foreach ($key in $keys) { [Environment]::SetEnvironmentVariable($key, $original[$key]) }
}
