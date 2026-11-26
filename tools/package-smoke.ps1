param([string]$Executable)
$ErrorActionPreference = 'Stop'
$taskRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $Executable) { $taskVersion = (Get-Content -LiteralPath (Join-Path $taskRoot 'app/package.json') -Raw | ConvertFrom-Json).version; $Executable = Join-Path $taskRoot "output/Bird-$taskVersion-Windows.exe" }
$taskExe = (Resolve-Path -LiteralPath $Executable).Path
$taskQa = Join-Path $taskRoot 'output/qa'
$taskProfile = Join-Path $taskQa 'portable-smoke-profile'
$taskStdout = Join-Path $taskQa 'portable-smoke.stdout.log'
$taskStderr = Join-Path $taskQa 'portable-smoke.stderr.log'
$taskListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,0)
$taskListener.Start()
$taskPort = $taskListener.LocalEndpoint.Port
$taskListener.Stop()
$taskStarted = Get-Date
$taskProcess = Start-Process -FilePath $taskExe -ArgumentList @('--diagnostics',"--user-data-dir=$taskProfile",'--remote-debugging-address=127.0.0.1',"--remote-debugging-port=$taskPort") -WindowStyle Hidden -PassThru -RedirectStandardOutput $taskStdout -RedirectStandardError $taskStderr
try {
  $taskReady = $false
  for ($taskAttempt = 0; $taskAttempt -lt 300; $taskAttempt++) {
    Start-Sleep -Milliseconds 100
    # Inspect only the new process's loopback target list, never an existing
    # browser. NSIS GUI launchers do not reliably forward child stdout.
    try { $taskTargets = Invoke-RestMethod -Uri "http://127.0.0.1:$taskPort/json/list" -TimeoutSec 1; $taskPage = $taskTargets | Where-Object { $_.url -eq 'bird://app/index.html?desktop=1' -and $_.title -like 'Bird.exe*' }; if ($taskPage) { $taskReady = $true; break } } catch {}
    $taskProcess.Refresh()
    if ($taskProcess.HasExited) { throw "Portable launcher exited before startup: $($taskProcess.ExitCode)" }
  }
  if (-not $taskReady) { throw "Packaged app did not register its renderer page. Own target list: $($taskTargets | ConvertTo-Json -Compress)" }
  Start-Sleep -Seconds 2
  $taskLog = (Get-Content -LiteralPath $taskStdout -Raw) + (Get-Content -LiteralPath $taskStderr -Raw)
  if ($taskLog -match '\[Bird\.exe startup\]|\[Bird load failed\]|\[Bird preload\]|\[Bird request error\]') { throw 'Packaged app reported a startup/resource error' }
  @{passed=$true;executable=$taskExe;isolatedProfile=$taskProfile;startedAt=$taskStarted.ToString('o');checks=@('actual portable launcher','isolated loopback renderer endpoint','Bird.exe bird://app page registered');nativeInputMatrix='not performed';scope='Startup smoke only; full renderer assertions run separately against the packaged ASAR.'} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $taskQa 'portable-smoke-results.json') -Encoding utf8
  Write-Output 'Actual portable executable startup smoke check passed.'
} finally {
  $taskProcess.Refresh()
  if (-not $taskProcess.HasExited) { & taskkill.exe /PID $taskProcess.Id /T /F | Out-Null }
}
