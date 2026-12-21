$ErrorActionPreference = 'Stop'
$account = "$env:COMPUTERNAME\BirdblobStartupQA"
if ([Security.Principal.WindowsIdentity]::GetCurrent().Name -ine $account) {
    throw "Run this only from the dedicated local Windows account: $account"
}

$root = Join-Path $env:LOCALAPPDATA 'BirdblobStartupLoginQA'
$stateFile = Join-Path $root 'state.json'
$install = Join-Path $root 'installed'
$appName = 'Birdblob.NativePreview'
$portable = Join-Path $PSScriptRoot "portable\$appName.exe"
$installed = Join-Path $install "current\$appName.exe"
$setup = Join-Path $PSScriptRoot 'installer\Birdblob.StartupLoginQA-win-x64-Setup.exe'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$startupDir = Join-Path $env:LOCALAPPDATA 'Birdblob Startup'
$reportFile = Join-Path $PSScriptRoot 'login-results.json'
$logon = (& whoami.exe /logonid | Out-String).Trim()
if ($logon -notmatch '^S-1-5-5-\d+-\d+$') { throw 'Cannot identify the current Windows logon.' }
$session = (Get-Process -Id $PID).SessionId
$logonEvents = Join-Path $root "launches\$logon"

$steps = @(
    @{ Name = 'Portable on'; App = $portable; Kind = 'portable'; Enabled = $true },
    @{ Name = 'Portable off'; App = $portable; Kind = 'portable'; Enabled = $false },
    @{ Name = 'Installed on'; App = $installed; Kind = 'installed'; Enabled = $true },
    @{ Name = 'Installed off'; App = $installed; Kind = 'installed'; Enabled = $false }
)

function Get-Entry {
    if (Test-Path -LiteralPath $runKey) { (Get-ItemProperty -LiteralPath $runKey).Birdblob }
}

function Get-Birdblob {
    Get-Process -Name $appName -ErrorAction SilentlyContinue | Where-Object SessionId -eq $session
}

function Confirm-Entry($step) {
    $expected = if ($step.Enabled) {
        if ($step.Kind -eq 'portable') { '"{0}" --startup-guard' -f (Join-Path $startupDir 'Birdblob.Startup.exe') }
        else { '"{0}" --startup=installed' -f $step.App }
    }
    if ((Get-Entry) -ine $expected) {
        throw "Windows startup selection does not match '$($step.Name)'. Check settings before signing out."
    }
    if ($step.Enabled -and $step.Kind -eq 'portable') {
        $selection = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $startupDir 'selection.json') | ConvertFrom-Json
        if ($selection.Installed -or $selection.Executable -ine $step.App -or !$selection.FileIdentity) {
            throw 'The portable guard does not point to the selected QA copy.'
        }
    }
}

function Write-Json($value, [string]$path) {
    $temp = $path + '.tmp'
    $value | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $temp -Encoding UTF8
    Move-Item -LiteralPath $temp -Destination $path -Force
}

function Save-State {
    Write-Json $state $stateFile
    Write-Json ([pscustomobject]@{
        account = $account; completed = $state.completed; results = @($state.results)
    }) $reportFile
}

function Confirm-Report {
    $report = Get-Content -Raw -LiteralPath $reportFile | ConvertFrom-Json
    $rows = @($report.results)
    if (!$report.completed -or $rows.Count -ne $steps.Count -or
        @($rows.logonId | Sort-Object -Unique).Count -ne $steps.Count) {
        throw "Incomplete results in $reportFile. Leave the test account open."
    }
    for ($i = 0; $i -lt $steps.Count; $i++) {
        $step = $steps[$i]
        $row = $rows[$i]
        $paths = @($row.processPaths)
        $events = @($row.startEvents)
        if (!$row.passed -or $row.scenario -cne $step.Name -or
            ($step.Enabled -and ($paths.Count -ne 1 -or $paths[0] -ine $step.App -or !$row.desktopVisible -or
                $events.Count -ne 1 -or $events[0].path -ine $step.App -or
                "--startup=$($step.Kind)" -cnotin $events[0].args)) -or
            (!$step.Enabled -and ($paths.Count -ne 0 -or $events.Count -ne 0))) {
            throw "The saved result did not match '$($step.Name)'. Leave the test account open."
        }
    }
    Write-Host "All four real Windows logon checks passed: $reportFile"
}

if (!(Test-Path -LiteralPath $stateFile)) {
    if ((Get-Entry) -or @(Get-Birdblob).Count -ne 0 -or
        (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'Birdblob Native')) -or
        (Test-Path -LiteralPath $startupDir) -or (Test-Path -LiteralPath $root)) {
        throw 'This is not a fresh test profile. No settings were changed.'
    }
    New-Item -ItemType Directory -Path $root | Out-Null
    $p = Start-Process -FilePath $setup -ArgumentList @('--silent', '--installto', ('"' + $install + '"')) -WindowStyle Hidden -PassThru
    if (!$p.WaitForExit(90000) -or $p.ExitCode -ne 0 -or !(Test-Path -LiteralPath $installed)) {
        throw 'The isolated QA installation did not finish.'
    }
    $state = [pscustomobject]@{ bundle = $PSScriptRoot; index = 0; pending = $null; completed = $false; results = @() }
    Save-State
} else {
    $state = Get-Content -Raw -LiteralPath $stateFile | ConvertFrom-Json
    if ($state.bundle -ine $PSScriptRoot) { throw 'Use the same QA bundle for all rounds.' }
}

if ($state.completed) {
    Confirm-Report
    exit 0
}

if ($state.pending) {
    if ($state.pending -eq $logon) { throw 'Sign out of the test account and back in before continuing.' }
    $step = $steps[[int]$state.index]
    Confirm-Entry $step
    Write-Host "Observing '$($step.Name)' for 90 seconds. Do not open Birdblob."
    Start-Sleep -Seconds 90
    $apps = @(Get-Birdblob)
    $eventFiles = @(Get-ChildItem -LiteralPath $logonEvents -Filter '*.json' -File -ErrorAction SilentlyContinue)
    $events = @($eventFiles | ForEach-Object { Get-Content -Raw -Encoding UTF8 -LiteralPath $_.FullName | ConvertFrom-Json })
    $incomplete = @(Get-ChildItem -LiteralPath $logonEvents -Filter '*.tmp' -File -ErrorAction SilentlyContinue)
    $matches = if ($step.Enabled) {
        $apps.Count -eq 1 -and $apps[0].Path -ieq $step.App -and $events.Count -eq 1 -and
            $events[0].pid -eq $apps[0].Id -and $events[0].path -ieq $step.App -and
            "--startup=$($step.Kind)" -cin $events[0].args -and
            (Test-Path -LiteralPath ([IO.Path]::ChangeExtension($eventFiles[0].FullName, '.ready')))
    } else { $apps.Count -eq 0 -and $events.Count -eq 0 }
    $visible = $false
    if ($matches -and $step.Enabled) {
        $visible = (Read-Host 'Did the bird appear on the desktop without opening Birdblob yourself? [y/N]') -ieq 'y'
    }
    $row = [pscustomobject]@{
        scenario = $step.Name; logonId = $logon; passed = ($matches -and !$incomplete.Count -and (!$step.Enabled -or $visible))
        processPaths = @($apps | ForEach-Object Path); startEvents = $events; desktopVisible = $visible
        observedUtc = [DateTime]::UtcNow.ToString('o')
    }
    $state.results += $row
    $state.pending = $null
    if (!$row.passed) {
        Save-State
        throw "Failed '$($step.Name)'. See $reportFile. Leave the test account open."
    }
    $state.index++
    $state.completed = $state.index -eq $steps.Count
    Save-State
    Write-Host "Passed: $($step.Name)"
    if ($state.completed) {
        Confirm-Report
        $updater = Join-Path $install 'Update.exe'
        $p = Start-Process -FilePath $updater -ArgumentList @('uninstall', '--silent') -WindowStyle Hidden -PassThru
        if (!$p.WaitForExit(90000) -or $p.ExitCode -ne 0) { Write-Warning 'The test installer did not uninstall.' }
        Write-Host 'You can now sign out of the test account.'
        exit 0
    }
}
if (@($state.results | Where-Object { !$_.passed }).Count) { throw "A round failed. See $reportFile." }

$step = $steps[[int]$state.index]
$running = @(Get-Birdblob)
if (@($running | Where-Object Path -ine $step.App).Count) {
    throw "Quit the other QA copy, then rerun this launcher to configure '$($step.Name)'."
}
if ($running.Count -eq 0) { Start-Process -FilePath $step.App }
$choice = if ($step.Enabled) { 'Use this copy' } else { 'Off' }
Write-Host "Next: $($step.Name). In Birdblob Settings > Appearance and display > Start with Windows, choose '$choice' and Save."
[void](Read-Host 'Press Enter after saving the setting')
Confirm-Entry $step
$state.pending = $logon
Save-State
Write-Host 'Sign out of the TEST ACCOUNT, sign back in, then run this launcher again. Do not manually open Birdblob after signing in.'
