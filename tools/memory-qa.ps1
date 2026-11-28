param([string]$Phase='baseline',[string]$Executable,[int]$DefaultSeconds=60,[int]$ActiveSeconds=60,[int]$Interval=10)
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if(-not $Executable){$Executable=Join-Path $taskRoot 'output/Bird-0.6.2-Windows.exe'}
$taskExe=(Resolve-Path -LiteralPath $Executable).Path
$taskCases=@()
try {
 foreach($taskCount in @(2,4,6)){
  $taskListener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$taskListener.Start();$taskPort=$taskListener.LocalEndpoint.Port;$taskListener.Stop()
  $taskProfile=Join-Path $taskRoot ('output/qa/memory-'+$Phase+'-'+$taskCount+'-'+[guid]::NewGuid().ToString())
  $taskProcess=Start-Process -FilePath $taskExe -ArgumentList @('--diagnostics',"--user-data-dir=$taskProfile",'--remote-debugging-address=127.0.0.1',"--remote-debugging-port=$taskPort") -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $taskRoot "output/qa/memory-$Phase-$taskCount.stdout.log") -RedirectStandardError (Join-Path $taskRoot "output/qa/memory-$Phase-$taskCount.stderr.log")
  $taskCase=[pscustomobject]@{count=$taskCount;process=$taskProcess;port=$taskPort;started=Get-Date;duration=$(if($taskCount -eq 2){$DefaultSeconds}else{$ActiveSeconds});samples=[Collections.Generic.List[object]]::new();tour=$false;done=$false;ids=[Collections.Generic.HashSet[int]]::new()}
  [void]$taskCase.ids.Add($taskProcess.Id);$taskCases+=$taskCase
  node (Join-Path $PSScriptRoot 'memory-driver.cjs') $taskPort $taskCount init $Phase
  if($LASTEXITCODE -ne 0){throw 'Memory app initialization failed'}
  $taskCase.started=Get-Date
 }
 while(@($taskCases | Where-Object {-not $_.done}).Count){
  $taskAll=Get-CimInstance Win32_Process
  foreach($taskCase in $taskCases | Where-Object {-not $_.done}){
   do{$taskChanged=$false;foreach($taskProc in $taskAll){if($taskCase.ids.Contains([int]$taskProc.ParentProcessId) -and $taskCase.ids.Add([int]$taskProc.ProcessId)){$taskChanged=$true}}}while($taskChanged)
   $taskFilter=($taskCase.ids|ForEach-Object{'IDProcess='+$_}) -join ' OR '
   $taskCounters=Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter $taskFilter
   if(-not $taskCounters){throw 'Test process tree disappeared'}
   $taskElapsed=((Get-Date)-$taskCase.started).TotalSeconds
   $taskSample=[pscustomobject]@{seconds=[math]::Round($taskElapsed,1);processes=@($taskCounters).Count;privateWorkingSetBytes=($taskCounters|Measure-Object WorkingSetPrivate -Sum).Sum;workingSetBytes=($taskCounters|Measure-Object WorkingSet -Sum).Sum;privateCommitBytes=($taskCounters|Measure-Object PrivateBytes -Sum).Sum}
   $taskCase.samples.Add($taskSample)
   @{phase=$Phase;birds=$taskCase.count;elapsedSeconds=$taskElapsed;latest=$taskSample;samples=$taskCase.samples;passed=$false;status='running'}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $taskRoot "output/qa/memory-$Phase-$($taskCase.count)-progress.json") -Encoding utf8
   if(-not $taskCase.tour -and $taskElapsed -ge [math]::Min(60,$taskCase.duration/2)){
    node (Join-Path $PSScriptRoot 'memory-driver.cjs') $taskCase.port $taskCase.count tour $Phase
    if($LASTEXITCODE -ne 0){throw 'Screenshot/collection memory tour failed'}
    $taskCase.tour=$true
   }
   if($taskElapsed -ge $taskCase.duration){
    node (Join-Path $PSScriptRoot 'memory-driver.cjs') $taskCase.port $taskCase.count inspect $Phase
    if($LASTEXITCODE -ne 0){throw 'Final memory app inspection failed'}
    $taskDetails=@(foreach($taskCounter in $taskCounters){$taskInfo=$taskAll|Where-Object ProcessId -EQ $taskCounter.IDProcess|Select-Object -First 1;$taskKind=if($taskInfo.Name -like '*-Windows.exe'){'portable launcher'}elseif($taskInfo.CommandLine -match '--type=([^ ]+)'){$Matches[1]}else{'main'};@{pid=$taskCounter.IDProcess;kind=$taskKind;privateWorkingSetBytes=$taskCounter.WorkingSetPrivate;workingSetBytes=$taskCounter.WorkingSet;privateCommitBytes=$taskCounter.PrivateBytes}})
    $taskSorted=@($taskCase.samples.privateWorkingSetBytes | Sort-Object)
    $taskResult=@{phase=$Phase;birds=$taskCase.count;executable=$taskExe;elapsedSeconds=$taskElapsed;samples=$taskCase.samples;medianBytes=$taskSorted[[int][math]::Floor(($taskSorted.Count-1)*.5)];p95Bytes=$taskSorted[[int][math]::Floor(($taskSorted.Count-1)*.95)];peakBytes=$taskSorted[-1];targetBytes=100000000;passed=$true;tour=$taskCase.tour;finalProcesses=$taskDetails;targetMet=($taskSorted[-1] -lt 100000000);scope='Actual portable app, isolated profile, complete descendant process tree; Windows private working set. Shared working set and private commit reported separately.'}
    $taskResult|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $taskRoot "output/qa/memory-$Phase-$($taskCase.count)-results.json") -Encoding utf8
    @{phase=$Phase;birds=$taskCase.count;elapsedSeconds=$taskElapsed;passed=$true;status='complete';report="memory-$Phase-$($taskCase.count)-results.json"}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $taskRoot "output/qa/memory-$Phase-$($taskCase.count)-progress.json") -Encoding utf8
    Write-Output "Memory $Phase birds=$($taskCase.count): median=$([math]::Round($taskResult.medianBytes/1MB,1))MiB p95=$([math]::Round($taskResult.p95Bytes/1MB,1))MiB"
    $taskCase.done=$true
    & taskkill.exe /PID $taskCase.process.Id /T /F | Out-Null
   }
  }
  if(@($taskCases|Where-Object{-not $_.done}).Count){Start-Sleep -Seconds $Interval}
 }
}finally{foreach($taskCase in $taskCases){$taskCase.process.Refresh();if(-not $taskCase.process.HasExited){& taskkill.exe /PID $taskCase.process.Id /T /F | Out-Null}}}
