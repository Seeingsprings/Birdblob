param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Run,
    [string]$Executable = '',
    [ValidateSet(2,3,4,5,6)][int[]]$BirdCounts = @(2,3,4,5,6),
    [ValidateRange(10,7200)][int]$Seconds = 600,
    [ValidateRange(5,600)][int]$Warmup = 60,
    [ValidateRange(1,5)][int]$Repetitions = 1,
    [ValidateSet('desktop','settings','birdhouse','collection','bubble-guide')][string]$Scenario = 'desktop',
    [switch]$FrequentDrops,
    [switch]$CyclePanels
)
$ErrorActionPreference = 'Stop'
if ($CyclePanels -and ($Scenario -ne 'desktop' -or ($Seconds + $Warmup) -lt 125)) {
    throw 'Panel cycling requires a desktop measurement of at least 125 seconds including warm-up.'
}
$previewRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if (!$Executable) { $Executable = Join-Path $previewRoot 'output/native-preview/Birdblob.NativePreview.exe' }
$previewExe = (Resolve-Path -LiteralPath $Executable).Path
$previewSha = (Get-FileHash -LiteralPath $previewExe -Algorithm SHA256).Hash
$previewRun = Join-Path $previewRoot "output/qa/native-preview/$Run"
if (Test-Path -LiteralPath $previewRun) { throw "A measurement named $Run already exists." }
[void][IO.Directory]::CreateDirectory($previewRun)
if (!('BirdblobPreviewProcessMemory' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'ProcessMemory.cs') }

function Write-PreviewReport([string]$Path, $Value, [switch]$StatusOnly) {
    $previewTemp = "$Path.$([guid]::NewGuid().ToString('N')).tmp"
    try {
        [IO.File]::WriteAllText($previewTemp, ($Value | ConvertTo-Json -Depth 9 -Compress))
        for ($previewRetry = 0; $previewRetry -lt 5; $previewRetry++) {
            try { [IO.File]::Move($previewTemp, $Path, $true); return }
            catch [IO.IOException], [UnauthorizedAccessException] {
                if ($previewRetry -eq 4) { throw }
                Start-Sleep -Milliseconds 15
            }
        }
    } catch [IO.IOException], [UnauthorizedAccessException] {
        if (!$StatusOnly) { throw }
    } finally {
        try { [IO.File]::Delete($previewTemp) }
        catch [IO.IOException], [UnauthorizedAccessException] { if (!$StatusOnly) { throw } }
    }
}

function Read-PreviewState([string]$Path) {
    try {
        $previewStream = [IO.File]::Open($Path, 'Open', 'Read', [IO.FileShare]::ReadWrite)
        try {
            # Read a fixed tail ending at the observed length. Ignore an in-flight final line.
            $previewLength = $previewStream.Length
            $previewTailSize = [int][Math]::Min(8192, $previewLength)
            $previewBuffer = [byte[]]::new($previewTailSize)
            $previewStream.Position = $previewLength - $previewTailSize
            $previewStream.ReadExactly($previewBuffer, 0, $previewTailSize)
            $previewLines = [Text.Encoding]::UTF8.GetString($previewBuffer).Split("`n")
            $previewFirst = if ($previewTailSize -lt $previewLength) { 1 } else { 0 }
            for ($previewLine = $previewLines.Length - 2; $previewLine -ge $previewFirst; $previewLine--) {
                if (!$previewLines[$previewLine].StartsWith('{')) { continue }
                try { return ($previewLines[$previewLine] | ConvertFrom-Json -ErrorAction Stop) }
                catch { continue } # An interrupted write can leave a malformed line.
            }
        } finally { $previewStream.Dispose() }
    } catch [IO.IOException], [UnauthorizedAccessException] {
        return $null
    }
    return $null
}

function Test-PreviewHeartbeat($State) {
    if ($null -eq $State -or $State.heartbeat -le 0) { return $false }
    $previewAge = ([Diagnostics.Stopwatch]::GetTimestamp() - [long]$State.heartbeat) / [Diagnostics.Stopwatch]::Frequency
    return $previewAge -ge 0 -and $previewAge -le 6
}

function Get-PreviewProcessStart([int]$Id) {
    try { $previewExisting = [Diagnostics.Process]::GetProcessById($Id) }
    catch [ArgumentException] { return 0L }
    try { return $previewExisting.StartTime.ToUniversalTime().Ticks }
    catch [InvalidOperationException] { if (!$previewExisting.HasExited) { throw } }
    finally { $previewExisting.Dispose() }
    return 0L
}

# Warm the process-counter calls in the sampler before any timed preview launches.
$null = Get-PreviewProcessStart $PID
$null = [BirdblobPreviewProcessMemory]::Parents()
$null = [BirdblobPreviewProcessMemory]::Read($PID)

$previewAllPassed = $true
for ($previewRepeat = 1; $previewRepeat -le $Repetitions; $previewRepeat++) {
    foreach ($previewCount in $BirdCounts) {
        $previewDir = Join-Path $previewRun "birds-$previewCount-run-$previewRepeat"
        [void][IO.Directory]::CreateDirectory($previewDir)
        $previewStateFile = Join-Path $previewDir 'state.ndjson'
        $previewStatus = Join-Path $previewDir 'progress.json'
        $previewLaunch = [Diagnostics.ProcessStartInfo]::new($previewExe)
        $previewLaunch.UseShellExecute = $false
        $previewLaunch.CreateNoWindow = $true
        foreach ($previewArg in @("--birds=$previewCount", "--diagnostics-dir=$previewDir", '--measure-memory')) {
            $previewLaunch.ArgumentList.Add($previewArg)
        }
        if ($Scenario -ne 'desktop') { $previewLaunch.ArgumentList.Add("--measurement-panel=$Scenario") }
        if ($FrequentDrops) { $previewLaunch.ArgumentList.Add('--measure-frequent-drops') }
        if ($CyclePanels) { $previewLaunch.ArgumentList.Add('--measure-panel-cycling') }
        $previewStart = [DateTime]::UtcNow
        $previewClock = [Diagnostics.Stopwatch]::StartNew()
        $previewProc = [Diagnostics.Process]::Start($previewLaunch)
        $previewLaunchSeconds = $previewClock.Elapsed.TotalSeconds
        $previewAutomaticFood = $previewAutomaticShinies = 0
        $previewKnown = @{}
        $previewKnown[[int]$previewProc.Id] = $previewProc.StartTime.ToUniversalTime().Ticks
        $previewSamples = [Collections.Generic.List[object]]::new()
        [double]$previewGap = 0
        $previewDue = 0
        try {
            while ($true) {
                if ($previewProc.HasExited) { throw "Preview exited with $($previewProc.ExitCode); check $previewDir." }
                $previewTree = [BirdblobPreviewProcessMemory]::Parents()
                foreach ($previewId in @($previewKnown.Keys)) {
                    if ((Get-PreviewProcessStart $previewId) -ne $previewKnown[$previewId]) { $previewKnown.Remove($previewId) }
                }
                do {
                    $previewChanged = $false
                    foreach ($previewPair in $previewTree.GetEnumerator()) {
                        if (!$previewKnown.ContainsKey($previewPair.Value) -or $previewKnown.ContainsKey($previewPair.Key)) { continue }
                        $previewChildStart = Get-PreviewProcessStart $previewPair.Key
                        if ($previewChildStart -ge $previewKnown[$previewPair.Value]) {
                            $previewKnown[$previewPair.Key] = $previewChildStart
                            $previewChanged = $true
                        }
                    }
                } while ($previewChanged)
                $previewParts = @(
                    foreach ($previewId in $previewKnown.Keys) {
                        try { $previewPart = [BirdblobPreviewProcessMemory]::Read($previewId) }
                        catch { if ((Get-PreviewProcessStart $previewId) -ne $previewKnown[$previewId]) { continue }; throw }
                        if ((Get-PreviewProcessStart $previewId) -ne $previewKnown[$previewId]) { continue }
                        $previewCpu = [Diagnostics.Process]::GetProcessById($previewId)
                        try { $previewCpuTime = $previewCpu.TotalProcessorTime.TotalSeconds }
                        catch { if ((Get-PreviewProcessStart $previewId) -ne $previewKnown[$previewId]) { continue }; throw }
                        finally { $previewCpu.Dispose() }
                        @{ pid = $previewId; residentPrivate = $previewPart[0]; workingSet = $previewPart[1]; privateCommit = $previewPart[2]
                           gdi = $previewPart[3]; userObjects = $previewPart[4]; cpuSeconds = $previewCpuTime }
                    }
                )
                if (!$previewParts.Count -or $previewProc.HasExited) { throw 'Owned application process disappeared during sampling.' }
                $previewElapsed = $previewClock.Elapsed.TotalSeconds
                $previewState = Read-PreviewState $previewStateFile
                $previewStateCount = if ($null -ne $previewState) { @($previewState.birds).Count } else { 0 }
                if ($previewElapsed -ge $Warmup) {
                    if (!(Test-PreviewHeartbeat $previewState)) { throw 'Preview heartbeat is missing or stale.' }
                    if (!$previewState.nativePreview -or !$previewState.measurementMode -or $previewState.productionStorageAccess -or
                        $previewState.pid -ne $previewProc.Id) { throw 'Heartbeat does not identify the owned preview in measurement mode.' }
                    $previewVisible = @($previewState.birds | Where-Object visible).Count
                    if ($previewState.hidden -or $previewStateCount -ne $previewCount -or $previewVisible -ne $previewCount) {
                        throw "Expected $previewCount visible birds; saw $previewVisible visible out of $previewStateCount (hidden=$($previewState.hidden))."
                    }
                    if ($Scenario -ne 'desktop' -and ($previewState.panel -ne $Scenario -or !$previewState.panelVisible)) {
                        throw "Expected the $Scenario panel to stay visible."
                    }
                    if ($Scenario -eq 'collection' -and $previewState.collectionCount -lt ($previewState.collectionSlots ?? 10)) {
                        throw 'Collection measurement requires a populated shelf.'
                    }
                    if ($FrequentDrops -and ($previewState.foodFrequency -ne 'frequent' -or $previewState.shinyFrequency -ne 'frequent')) {
                        throw 'Both automatic drop settings must stay on Frequent.'
                    }
                    if ($FrequentDrops) {
                        $previewAutomaticFood = [Math]::Max($previewAutomaticFood, [int]$previewState.automaticFoodDrops)
                        $previewAutomaticShinies = [Math]::Max($previewAutomaticShinies, [int]$previewState.automaticShinyDrops)
                    }
                }
                if ($previewSamples.Count) { $previewGap = [Math]::Max($previewGap, ($previewElapsed - $previewSamples[-1].seconds)) }
                $previewSamples.Add(@{
                    seconds = $previewElapsed; birds = $previewStateCount; processes = $previewParts
                    privateWorkingSetBytes = ($previewParts.residentPrivate | Measure-Object -Sum).Sum
                    totalWorkingSetBytes = ($previewParts.workingSet | Measure-Object -Sum).Sum
                    privateCommitBytes = ($previewParts.privateCommit | Measure-Object -Sum).Sum
                    gdi = ($previewParts.gdi | Measure-Object -Sum).Sum
                    userObjects = ($previewParts.userObjects | Measure-Object -Sum).Sum
                    cpuSeconds = ($previewParts.cpuSeconds | Measure-Object -Sum).Sum
                    panelCycles = $previewState.panelCycles; cyclingPanelOpen = $previewState.cyclingPanelOpen
                })
                if ($previewSamples[0].seconds -gt 6) { throw "First sample took $($previewSamples[0].seconds)s (process launch $($previewLaunchSeconds)s); limit is 6s." }
                if ($previewGap -gt 6) { throw "Sampling gap reached ${previewGap}s; limit is 6s." }
                if ($previewSamples.Count % 8 -eq 1) {
                    Write-PreviewReport $previewStatus @{
                        status = 'running'; scenario = $Scenario; elapsed = $previewElapsed; samples = $previewSamples.Count
                        firstSampleSeconds = $previewSamples[0].seconds; maxGapSeconds = $previewGap
                    } -StatusOnly
                }
                if ($previewElapsed -ge ($Warmup + $Seconds)) { break }
                $previewDue += 2
                while ($previewDue -le $previewClock.Elapsed.TotalSeconds) { $previewDue += 2 }
                Start-Sleep -Milliseconds ([Math]::Max(1, [int](($previewDue - $previewClock.Elapsed.TotalSeconds) * 1000)))
            }
            $previewSteady = @($previewSamples | Where-Object { $_.seconds -ge $Warmup })
            $previewValid = $previewSteady.Count -ge [Math]::Ceiling($Seconds / 2 * .95) -and
                $previewGap -le 6 -and $previewSamples[0].seconds -le 6 -and $previewSteady[0].seconds -le $Warmup + 6
            $previewSorted = @($previewSteady.privateWorkingSetBytes | Sort-Object)
            $previewP95 = $previewSorted[[int][Math]::Ceiling($previewSorted.Count * .95) - 1]
            if ($CyclePanels -and ($previewSteady[-1].panelCycles -ne 20 -or $previewSteady[-1].cyclingPanelOpen)) {
                throw 'Expected 20 complete open-guide-close cycles.'
            }
            $previewClosedCycles = @($previewSteady | Where-Object { $_.panelCycles -gt 0 -and !$_.cyclingPanelOpen } |
                Group-Object panelCycles | ForEach-Object { $_.Group[-1] })
            $previewResult = [pscustomobject]@{
                status = 'complete'; scenario = $Scenario; birds = $previewCount; repeat = $previewRepeat; coveragePassed = $previewValid
                underBudget = $previewValid -and $previewP95 -lt 100000000
                startedUtc = $previewStart.ToString('o'); warmupSeconds = $Warmup; steadySeconds = $Seconds
                steadySamples = $previewSteady.Count; firstSampleSeconds = $previewSamples[0].seconds
                launchSeconds = $previewLaunchSeconds; maxGapSeconds = $previewGap; p95Bytes = $previewP95
                startupPeakBytes = ($previewSamples | Where-Object { $_.seconds -lt $Warmup } | ForEach-Object { $_.privateWorkingSetBytes } | Measure-Object -Maximum).Maximum
                steadyPeakBytes = $previewSorted[-1]
                frequentDrops = [bool]$FrequentDrops; automaticFoodDrops = $previewAutomaticFood; automaticShinyDrops = $previewAutomaticShinies
                steadyCommitPeakBytes = ($previewSteady.privateCommitBytes | Measure-Object -Maximum).Maximum
                cpuPercentOfOneCore = 100 * ($previewSteady[-1].cpuSeconds - $previewSteady[0].cpuSeconds) /
                    [Math]::Max(.01, $previewSteady[-1].seconds - $previewSteady[0].seconds)
                gdiPeak = ($previewSteady.gdi | Measure-Object -Maximum).Maximum
                completedPanelCycles = $previewState.panelCycles; closedPanelSamples = $previewClosedCycles
                sha256 = $previewSha; samples = $previewSamples
            }
            Write-PreviewReport (Join-Path $previewDir 'results.json') $previewResult
            Write-PreviewReport $previewStatus ($previewResult | Select-Object status,coveragePassed,underBudget,p95Bytes) -StatusOnly
            $previewResult | Select-Object scenario,birds,repeat,p95Bytes,underBudget,coveragePassed | Format-Table -AutoSize
            if (!$previewResult.underBudget) { $previewAllPassed = $false }
        } catch {
            Write-PreviewReport $previewStatus @{ status = 'failed'; message = $_.Exception.Message; samples = $previewSamples.ToArray() } -StatusOnly
            Write-Warning "Invalid $previewCount bird test: $($_.Exception.Message)"
            $previewAllPassed = $false
        } finally {
            if (!$previewProc.HasExited) { $previewProc.Kill($true); $previewProc.WaitForExit() }
            $previewProc.Dispose()
        }
    }
}
if (!$previewAllPassed) { throw "One or more measurements in $Run were invalid or exceeded the budget." }
