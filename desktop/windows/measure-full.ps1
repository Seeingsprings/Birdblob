param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Run,
    [Parameter(Mandatory)][string]$Executable,
    [switch]$Smoke,
    [switch]$IncludeBubbleGuide,
    [int]$WaitForProcessId = 0,
    [long]$WaitForProcessStartUtcTicks = 0
)
$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$source = (Resolve-Path -LiteralPath $Executable).Path
$report = Join-Path $project "output/qa/native-release/$Run"
if (Test-Path -LiteralPath $report) { throw "Measurement $Run already exists." }
[void][IO.Directory]::CreateDirectory($report)
$binary = Join-Path $report 'Birdblob.NativePreview.exe'
Copy-Item -LiteralPath $source -Destination $binary
$hash = (Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash
$summaryFile = Join-Path $report 'summary.json'
$queued = [DateTime]::UtcNow.ToString('o')
$started = $null
$rows = [ordered]@{}
$warmup = if ($Smoke) { 10 } else { 60 }
$desktopSeconds = if ($Smoke) { 14 } else { 1800 }
$panelSeconds = if ($Smoke) { 14 } else { 600 }
$desktopRepetitions = if ($Smoke) { 1 } else { 2 }
$desktopCounts = if ($Smoke) { @(10) } else { @(2,3,4,5,6,10) }

function Save-RunStatus($status, $current) {
    $tmp = $summaryFile + '.tmp'
    try {
        [IO.File]::WriteAllText($tmp, (@{ status = $status; activeScenario = $current; startedUtc = $started;
            queuedUtc = $queued; updatedUtc = [DateTime]::UtcNow.ToString('o'); sha256 = $hash; smoke = [bool]$Smoke; scenarios = $rows;
            unit = 'bytes'; requiredPrivateResidentP95LessThan = 100000000 } | ConvertTo-Json -Depth 8))
        for ($try = 0; ; $try++) {
            try { [IO.File]::Move($tmp, $summaryFile, $true); break }
            catch [IO.IOException], [UnauthorizedAccessException] { if ($try -eq 4) { throw }; Start-Sleep -Milliseconds 15 }
        }
    } finally { [IO.File]::Delete($tmp) }
}

if ($WaitForProcessId -gt 0 -and $WaitForProcessStartUtcTicks -gt 0) {
    $previous = Get-Process -Id $WaitForProcessId -ErrorAction SilentlyContinue
    try {
        if ($null -ne $previous -and $previous.StartTime.ToUniversalTime().Ticks -eq $WaitForProcessStartUtcTicks) {
            Save-RunStatus 'queued' $null
            Write-Output "Waiting for the existing memory run (PID $WaitForProcessId)."
            $previous.WaitForExit()
        }
    } catch [InvalidOperationException] {
        if (!$previous.HasExited) { throw }
    } finally { if ($null -ne $previous) { $previous.Dispose() } }
}
$started = [DateTime]::UtcNow.ToString('o')

$scenarios = @('desktop', 'settings', 'birdhouse', 'collection')
if ($IncludeBubbleGuide) { $scenarios += 'bubble-guide' }
foreach ($scenario in $scenarios) {
    $name = "$Run-$scenario"
    Save-RunStatus 'running' $scenario
    $seconds = if ($scenario -eq 'desktop') { $desktopSeconds } else { $panelSeconds }
    $repetitions = if ($scenario -eq 'desktop') { $desktopRepetitions } else { 1 }
    $counts = if ($scenario -eq 'desktop') { $desktopCounts } else { @(10) }
    $failed = $null
    try {
        if ((Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash -ne $hash) { throw 'Measured binary changed.' }
        & (Join-Path $PSScriptRoot 'measure-preview.ps1') -Run $name -Executable $binary -Scenario $scenario `
            -Seconds $seconds -Warmup $warmup -Repetitions $repetitions -BirdCounts $counts
    } catch { $failed = $_.Exception.Message; Write-Warning $failed }
    $detail = Join-Path $project "output/qa/native-preview/$name"
    $samples = @(
        if (Test-Path -LiteralPath $detail) {
            Get-ChildItem -LiteralPath $detail -Directory | ForEach-Object {
                $result = Join-Path $_.FullName 'results.json'
                $progress = Join-Path $_.FullName 'progress.json'
                if (Test-Path -LiteralPath $result) {
                    Get-Content -Raw -LiteralPath $result | ConvertFrom-Json | Select-Object birds,repeat,p95Bytes,coveragePassed,underBudget,steadySamples,firstSampleSeconds,maxGapSeconds
                } elseif (Test-Path -LiteralPath $progress) {
                    Get-Content -Raw -LiteralPath $progress | ConvertFrom-Json | Select-Object status,message
                }
            }
        }
    )
    if (!$failed -and ($samples.Count -ne ($counts.Count * $repetitions) -or @($samples | Where-Object { !$_.underBudget }).Count)) {
        $failed = 'Missing or failing measurement rows.'
    }
    $rows[$scenario] = @{ passed = !$failed; failure = $failed; details = $detail; outcomes = $samples }
}
$passed = @($rows.Values | Where-Object { !$_.passed }).Count -eq 0
Save-RunStatus $(if ($passed) { 'passed' } else { 'failed' }) $null
if (!$passed) { throw "One or more scenarios failed; see $summaryFile." }
