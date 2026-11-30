param([string]$Executable,[switch]$ExerciseUi,[switch]$ExerciseRestart)
$ErrorActionPreference = 'Stop'
$taskRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $Executable) {
  $taskPackage = Get-Content -LiteralPath (Join-Path $taskRoot 'app/package.json') -Raw | ConvertFrom-Json
  $taskArtifact = $taskPackage.build.win.artifactName.Replace('${version}', $taskPackage.version).Replace('${ext}', 'exe')
  $Executable = Join-Path (Join-Path $taskRoot 'output') $taskArtifact
}
$taskExe = (Resolve-Path -LiteralPath $Executable).Path
$taskQa = Join-Path $taskRoot 'output/qa'
$taskProfile = Join-Path $taskQa ('portable-smoke-profile-' + [guid]::NewGuid().ToString('N'))
$taskStdout = Join-Path $taskQa 'portable-smoke.stdout.log'
$taskStderr = Join-Path $taskQa 'portable-smoke.stderr.log'
$taskListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,0)
$taskListener.Start()
$taskPort = $taskListener.LocalEndpoint.Port
$taskListener.Stop()
$taskStarted = Get-Date
$taskProcess = Start-Process -FilePath $taskExe -ArgumentList @('--diagnostics',('"--user-data-dir='+$taskProfile+'"'),'--remote-debugging-address=127.0.0.1',"--remote-debugging-port=$taskPort") -WindowStyle Hidden -PassThru -RedirectStandardOutput $taskStdout -RedirectStandardError $taskStderr
try {
  $taskReady = $false
  for ($taskAttempt = 0; $taskAttempt -lt 300; $taskAttempt++) {
    Start-Sleep -Milliseconds 100
    # Inspect only the new process's loopback target list, never an existing
    # browser. NSIS GUI launchers do not reliably forward child stdout.
    try { $taskTargets = Invoke-RestMethod -Uri "http://127.0.0.1:$taskPort/json/list" -TimeoutSec 1; $taskPage = $taskTargets | Where-Object { $_.url -eq 'bird://app/index.html?desktop=1' -and $_.title -like 'Birdblob*' }; if ($taskPage) { $taskReady = $true; break } } catch {}
    $taskProcess.Refresh()
    if ($taskProcess.HasExited) { throw "Portable launcher exited before startup: $($taskProcess.ExitCode)" }
  }
  if (-not $taskReady) { throw "Packaged app did not register its renderer page. Own target list: $($taskTargets | ConvertTo-Json -Compress)" }
  Start-Sleep -Seconds 2
  $taskLog = (Get-Content -LiteralPath $taskStdout -Raw) + (Get-Content -LiteralPath $taskStderr -Raw)
  if ($taskLog -match '\[Bird\.exe startup\]|\[Bird load failed\]|\[Bird preload\]|\[Bird request error\]') { throw 'Packaged app reported a startup/resource error' }
  if ($ExerciseUi) {
    node (Join-Path $PSScriptRoot 'memory-driver.cjs') $taskPort 2 init portable
    if ($LASTEXITCODE -ne 0) { throw 'Portable UI initialization failed' }
    node (Join-Path $PSScriptRoot 'memory-driver.cjs') $taskPort 2 tour candidate-09-portable
    if ($LASTEXITCODE -ne 0) { throw 'Portable birdhouse/collection lifecycle failed' }
  }
  if ($ExerciseRestart) {
    node (Join-Path $PSScriptRoot 'portable-restart-qa.cjs') $taskPort (Join-Path $taskQa 'portable-restart-results.json')
    if ($LASTEXITCODE -ne 0) { throw 'Portable in-place restart regression failed' }
  }
  @{passed=$true;executable=$taskExe;isolatedProfile=$taskProfile;startedAt=$taskStarted.ToString('o');uiLifecycleTour=[bool]$ExerciseUi;restarts=[bool]$ExerciseRestart;checks=@('actual portable launcher','isolated loopback renderer endpoint','Birdblob bird://app page registered');nativeInputMatrix='not performed';scope='Startup smoke plus optional twenty birdhouse/collection cycles in owned renderer; not OS mouse acceptance.'} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $taskQa 'portable-smoke-results.json') -Encoding utf8
  Write-Output 'Actual portable executable startup smoke check passed.'
} finally {
  $taskProcess.Refresh()
  if (-not $taskProcess.HasExited) { & taskkill.exe /PID $taskProcess.Id /T /F | Out-Null }
}
