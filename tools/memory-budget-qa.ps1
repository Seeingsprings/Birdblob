param(
  [Parameter(Mandatory)][ValidatePattern('^[\w-]+$')][string]$Run,
  [Parameter(Mandatory)][string]$Executable,
  [ValidateSet(0,2,4,6)][int]$Birds=2,
  [switch]$Screening,
  [ValidateSet('Full','Small')][string]$BlankWindow
)
$ErrorActionPreference='Stop'
if($BlankWindow -and (!$Screening -or $Birds -ne 0)){throw 'Blank windows are diagnostics only: use -Screening -Birds 0'}
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskExe=(Resolve-Path -LiteralPath $Executable).Path
$taskDriver=Join-Path $PSScriptRoot 'memory-driver.cjs'
$taskOutput=Join-Path $taskRoot "output/qa/memory-$Run-$Birds"
$taskProfile="$taskOutput-$([guid]::NewGuid().ToString('N'))"
if(Test-Path -LiteralPath "$taskOutput-progress.json"){throw "Run name already exists: $Run/$Birds"}
$taskWarmup=60
$taskDuration=if($Screening){95}elseif($Birds -eq 2){1800}else{600}
$taskStep=5

function Measure-OwnedTree($Known){
  do {
    $taskFilter=($Known.Keys | ForEach-Object {"(ProcessId=$_ OR ParentProcessId=$_)"}) -join ' OR '
    $taskRows=@(Get-CimInstance Win32_Process -Filter $taskFilter)
    $taskParents=@{}
    foreach($taskRow in $taskRows){
      $taskId=[int]$taskRow.ProcessId
      if($Known.ContainsKey($taskId) -and $taskRow.CreationDate -eq $Known[$taskId]){$taskParents[$taskId]=$true}
    }
    $taskChanged=$false
    foreach($taskRow in $taskRows){
      $taskId=[int]$taskRow.ProcessId
      $taskParent=[int]$taskRow.ParentProcessId
      if(!$Known.ContainsKey($taskId) -and $taskParents.ContainsKey($taskParent) -and $taskRow.CreationDate -ge $Known[$taskParent]){
        $Known[$taskId]=$taskRow.CreationDate
        $taskChanged=$true
      }
    }
  } while($taskChanged)
  $taskLive=@($taskRows | Where-Object {$Known.ContainsKey([int]$_.ProcessId) -and $_.CreationDate -eq $Known[[int]$_.ProcessId]})
  if(!$taskLive.Count){throw 'Owned app process tree disappeared'}
  $taskFilter=($taskLive | ForEach-Object {"IDProcess=$($_.ProcessId)"}) -join ' OR '
  $taskCounters=@(Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter $taskFilter)
  if($taskCounters.Count -ne $taskLive.Count){return $null} # A process started or quit between snapshots.
  $taskBreakdown=@(foreach($taskProc in $taskLive){
    $taskCounter=$taskCounters | Where-Object IDProcess -eq $taskProc.ProcessId
    $taskKind=if(!$BlankWindow -and $taskProc.ProcessId -eq $taskLaunch.Id){'launcher'}elseif($taskProc.CommandLine -match '--type=([^ ]+)'){$Matches[1]}else{'main'}
    [pscustomobject]@{id=$taskProc.ProcessId;kind=$taskKind;privateWorkingSetBytes=$taskCounter.WorkingSetPrivate;privateCommitBytes=$taskCounter.PrivateBytes;cpuPercent=$taskCounter.PercentProcessorTime}
  })
  @{live=$taskLive;breakdown=$taskBreakdown}
}

function Invoke-BirdDriver([string]$Action){
  & node $taskDriver $taskPort $Birds $Action $Run
  if($LASTEXITCODE -ne 0){throw "Owned renderer check failed: $Action"}
}

$taskListener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
$taskListener.Start();$taskPort=$taskListener.LocalEndpoint.Port;$taskListener.Stop()
$taskKnown=@{}
$taskTour=$null
$taskRestore=$null
$taskLaunch=$null
try {
  $taskArgs=if($BlankWindow){
    $taskProbe=Join-Path $PSScriptRoot 'memory-blank-window.cjs'
    @("`"$taskProbe`"","--user-data-dir=`"$taskProfile`"","--bird-probe=$BlankWindow")
  }else{@('--diagnostics',"--user-data-dir=`"$taskProfile`"",'--remote-debugging-address=127.0.0.1',"--remote-debugging-port=$taskPort")}
  $taskLaunch=Start-Process -FilePath $taskExe -ArgumentList $taskArgs -WindowStyle Hidden -PassThru -RedirectStandardOutput "$taskOutput.stdout.log" -RedirectStandardError "$taskOutput.stderr.log"
  $taskRootProcess=Get-CimInstance Win32_Process -Filter "ProcessId=$($taskLaunch.Id)"
  if(!$taskRootProcess){throw 'Owned launcher did not start'}
  $taskKnown[[int]$taskLaunch.Id]=$taskRootProcess.CreationDate
  $taskProbeInfo=$null
  if($BlankWindow){
    $taskReady=Join-Path $taskProfile 'blank-probe-ready.json'
    for($taskAttempt=0;$taskAttempt -lt 300 -and !(Test-Path -LiteralPath $taskReady) -and !$taskLaunch.HasExited;$taskAttempt++){Start-Sleep -Milliseconds 50}
    if(!(Test-Path -LiteralPath $taskReady) -or $taskLaunch.HasExited){throw 'Owned blank control failed to start'}
    $taskProbeInfo=Get-Content -Raw -LiteralPath $taskReady | ConvertFrom-Json
  }else{Invoke-BirdDriver init}
  $taskClock=[Diagnostics.Stopwatch]::StartNew()
  $taskSamples=[Collections.Generic.List[object]]::new()
  $taskHiddenAt=$null
  $taskRestoreMs=$null
  $taskDue=0
  while($true){
    $taskTree=Measure-OwnedTree $taskKnown
    $taskNow=$taskClock.Elapsed.TotalSeconds
    if($taskTree){
      $taskParts=$taskTree.breakdown
      $taskSamples.Add([pscustomobject]@{
        seconds=[math]::Round($taskNow,2)
        privateWorkingSetBytes=($taskParts | Measure-Object privateWorkingSetBytes -Sum).Sum
        privateCommitBytes=($taskParts | Measure-Object privateCommitBytes -Sum).Sum
        cpuPercent=($taskParts | Measure-Object cpuPercent -Sum).Sum
        processes=$taskParts
      })
    }
    @{status='running';seconds=$taskNow;samples=$taskSamples.Count;latest=$taskSamples | Select-Object -Last 1} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$taskOutput-progress.json" -Encoding utf8
    if($Birds -gt 0 -and !$taskTour -and $taskNow -ge ($taskWarmup+20)){
      $taskTour=Start-Process -FilePath (Get-Command node).Source -ArgumentList @("`"$taskDriver`"",$taskPort,$Birds,'tour-hide',$Run) -WindowStyle Hidden -PassThru -RedirectStandardError "$taskOutput-tour.stderr.log"
    }
    if($taskTour -and $taskTour.HasExited -and $null -eq $taskRestoreMs){
      if($taskTour.ExitCode -ne 0){throw 'Panel and hide tour failed'}
      if($null -eq $taskHiddenAt){$taskHiddenAt=$taskNow}
      if($taskTree -and $taskNow-$taskHiddenAt -ge 15){
        $taskMain=@($taskTree.live | Where-Object { $_.ProcessId -ne $taskLaunch.Id -and $_.CommandLine -notmatch '--type=' -and $_.CommandLine -like "*$taskProfile*" -and $_.ExecutablePath -like '*.exe' })
        if($taskMain.Count -ne 1){throw 'Cannot identify the owned extracted executable for restore'}
        $taskRecoveryClock=[Diagnostics.Stopwatch]::StartNew()
        $taskRestore=Start-Process -FilePath $taskMain[0].ExecutablePath -ArgumentList "--user-data-dir=`"$taskProfile`"" -WindowStyle Hidden -PassThru
        Invoke-BirdDriver restore
        $taskRestoreMs=$taskRecoveryClock.ElapsedMilliseconds
      }
    }
    if($taskNow -ge ($taskWarmup+$taskDuration)){break}
    $taskDue+= $taskStep
    while($taskDue -lt $taskClock.Elapsed.TotalSeconds){$taskDue+=$taskStep}
    Start-Sleep -Milliseconds ([math]::Max(1,[int](($taskDue-$taskClock.Elapsed.TotalSeconds)*1000)))
  }
  if($Birds -gt 0 -and $null -eq $taskRestoreMs){throw 'Did not complete panel, hide and restore tour'}
  if(!$BlankWindow){Invoke-BirdDriver inspect}
  $taskSteady=@($taskSamples | Where-Object seconds -ge $taskWarmup)
  $taskSorted=@($taskSteady | ForEach-Object privateWorkingSetBytes | Sort-Object)
  if(!$taskSorted.Count){throw 'No steady samples'}
  $taskGap=0
  for($taskIndex=1;$taskIndex -lt $taskSteady.Count;$taskIndex++){$taskGap=[math]::Max($taskGap,$taskSteady[$taskIndex].seconds-$taskSteady[$taskIndex-1].seconds)}
  $taskCoverage=$taskSorted.Count -ge [math]::Ceiling($taskDuration/$taskStep*.8) -and $taskGap -le 15 -and $taskSteady[0].seconds -le ($taskWarmup+15) -and $taskSteady[-1].seconds -ge ($taskWarmup+$taskDuration-15)
  $taskP95=$taskSorted[[int][math]::Ceiling($taskSorted.Count*.95)-1]
  $taskResult=[pscustomobject]@{
    run=$Run;birds=$Birds;executable=$taskExe;screening=[bool]$Screening;blankControl=$taskProbeInfo;warmupSeconds=$taskWarmup;steadySeconds=$taskDuration;steadySamples=$taskSorted.Count;maximumGapSeconds=$taskGap
    medianBytes=$taskSorted[[int][math]::Floor(($taskSorted.Count-1)*.5)];p95Bytes=$taskP95;peakBytes=$taskSorted[-1];restoreProbeMs=$taskRestoreMs;coveragePassed=$taskCoverage
    gatePass=(!$Screening -and $Birds -eq 2 -and $taskCoverage -and $taskP95 -lt 100000000);samples=$taskSamples
  }
  $taskResult | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$taskOutput-results.json" -Encoding utf8
  @{status='complete';coveragePassed=$taskCoverage;gatePass=$taskResult.gatePass;p95Bytes=$taskP95} | ConvertTo-Json | Set-Content -LiteralPath "$taskOutput-progress.json" -Encoding utf8
  $taskResult | Select-Object run,birds,steadySamples,coveragePassed,p95Bytes,gatePass
  if(!$taskCoverage){throw 'Invalid sampling coverage'}
} catch {
  @{status='failed';message=$_.Exception.Message} | ConvertTo-Json | Set-Content -LiteralPath "$taskOutput-progress.json" -Encoding utf8
  throw
} finally {
  if($taskTour -and !$taskTour.HasExited){Stop-Process -InputObject $taskTour -Force}
  if($taskRestore -and !$taskRestore.HasExited){Stop-Process -InputObject $taskRestore -Force}
  if($taskLaunch -and !$taskLaunch.HasExited){& taskkill.exe /PID $taskLaunch.Id /T /F | Out-Null}
}
