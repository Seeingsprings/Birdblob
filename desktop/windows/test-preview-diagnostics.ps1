param([string]$Executable = '', [switch]$CheckSpeech)
$ErrorActionPreference = 'Stop'
$previewRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if (!$Executable) { $Executable = Join-Path $previewRoot 'output/native-preview/Birdblob.NativePreview.exe' }
$previewExe = (Resolve-Path -LiteralPath $Executable).Path
$previewId = 'diagnostics-test-' + [guid]::NewGuid().ToString('N')
$previewTest = Join-Path $previewRoot "output/qa/$previewId"
[void][IO.Directory]::CreateDirectory($previewTest)
$previewReadyFile = Join-Path $previewTest 'state.ndjson'
[IO.File]::WriteAllText($previewReadyFile, '{"interrupted":')

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class PreviewDiagnosticWindows
{
    private delegate bool Inspect(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Inspect visit, IntPtr data);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll", EntryPoint="GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    public static int[] VisibleLayeredStyles(int wanted)
    {
        var results = new List<int>();
        EnumWindows((window, data) => {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == (uint)wanted && IsWindowVisible(window)) {
                int style = GetWindowLong(window, -20);
                if ((style & 0x80000) != 0) results.Add(style);
            }
            return true;
        }, IntPtr.Zero);
        return results.ToArray();
    }
}
'@

# Holding a read handle without delete sharing must not prevent fresh records.
$previewReadHandle = [IO.File]::Open($previewReadyFile, 'Open', 'Read', [IO.FileShare]::ReadWrite)
try {
    $previewArgs = @('--birds=6', '--measure-memory', '--exit-after=6', ('"--diagnostics-dir=' + $previewTest + '"'))
    if ($CheckSpeech) { $previewArgs += '--visual-check' }
    $previewApp = Start-Process -FilePath $previewExe -ArgumentList $previewArgs -WindowStyle Hidden -PassThru
    try {
        $previewWait = [Diagnostics.Stopwatch]::StartNew()
        do {
            $previewStyles = @([PreviewDiagnosticWindows]::VisibleLayeredStyles($previewApp.Id))
            $wanted = if ($CheckSpeech) { $previewStyles.Count -ge 8 -and (Test-Path (Join-Path $previewTest 'bubble-2.png')) } else { $previewStyles.Count -eq 6 }
            if ($wanted) { break }
            Start-Sleep -Milliseconds 50
        } while (!$previewApp.HasExited -and $previewWait.Elapsed.TotalSeconds -lt 10)
        if (!$wanted -or @($previewStyles | Where-Object { !($_ -band 0x20) -or !($_ -band 0x08000000) }).Count) {
            throw 'Expected visible layered birds and requested speech surfaces with mouse pass-through and no activation.'
        }
        if (!$previewApp.WaitForExit(20000) -or $previewApp.ExitCode -ne 0) { throw 'The preview did not exit normally under a concurrent reader.' }
    } finally {
        if (!$previewApp.HasExited) { $previewApp.Kill($true); $previewApp.WaitForExit() }
        $previewApp.Dispose()
    }
} finally { $previewReadHandle.Dispose() }
$previewRecords = @(Get-Content -LiteralPath $previewReadyFile | ForEach-Object {
    if ($_.StartsWith('{')) { try { $_ | ConvertFrom-Json -ErrorAction Stop } catch {} }
})
if ($previewRecords.Count -lt 3 -or @($previewRecords | Where-Object { @($_.birds).Count -ne 6 -or $_.heartbeat -le 0 }).Count) {
    throw 'A concurrent reader prevented complete six-bird heartbeat records.'
}

# Block append completely. The app must stay running and the actual sampler must reject the stale data.
$previewMeasure = Join-Path $PSScriptRoot 'measure-preview.ps1'
$previewShell = (Get-Process -Id $PID).Path
$previewRun = Join-Path $previewRoot "output/qa/native-preview/$previewId/birds-6-run-1"
$previewBlockedFile = Join-Path $previewRun 'state.ndjson'
$previewSampler = Start-Process -FilePath $previewShell -ArgumentList @(
    '-NoProfile', '-File', ('"' + $previewMeasure + '"'), '-Run', $previewId, '-BirdCounts', '6',
    '-Executable', ('"' + $previewExe + '"'), '-Warmup', '15', '-Seconds', '10'
) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $previewTest 'sampler.stdout.log') -RedirectStandardError (Join-Path $previewTest 'sampler.stderr.log')
$previewBlocker = $null
try {
    $previewWait = [Diagnostics.Stopwatch]::StartNew()
    while ($null -eq $previewBlocker -and $previewWait.Elapsed.TotalSeconds -lt 10 -and !$previewSampler.HasExited) {
        try { $previewBlocker = [IO.File]::Open($previewBlockedFile, 'Open', 'Read', [IO.FileShare]::Read) }
        catch [IO.IOException] { Start-Sleep -Milliseconds 20 }
    }
    if ($null -eq $previewBlocker) { throw 'Could not open the isolated heartbeat to exercise stale sampling.' }
    if (!$previewSampler.WaitForExit(30000)) { throw 'Sampler did not reject the stale heartbeat.' }
    $previewStatus = Get-Content -LiteralPath (Join-Path $previewRun 'progress.json') -Raw | ConvertFrom-Json
    if ($previewSampler.ExitCode -eq 0 -or $previewStatus.status -ne 'failed' -or
        $previewStatus.message -ne 'Preview heartbeat is missing or stale.' -or (Test-Path (Join-Path $previewRun 'error.txt'))) {
        throw "Expected the sampler to reject a stale heartbeat while the app remained running; got $($previewStatus.message)"
    }
} finally {
    if ($previewBlocker) { $previewBlocker.Dispose() }
    if (!$previewSampler.HasExited) { $previewSampler.Kill($true); $previewSampler.WaitForExit() }
    $previewSampler.Dispose()
}
'Visible measurement windows, concurrent readings, and deliberate heartbeat loss passed.'
