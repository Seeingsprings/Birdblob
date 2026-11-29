param([string]$Dotnet='dotnet',[int]$TwoBirdSeconds=1800,[int]$SixBirdSeconds=600,[int]$WarmupSeconds=60,[int]$IntervalSeconds=2,[ValidateSet('2','6')][int[]]$BirdCounts=@(2,6))
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$taskDll=Join-Path $taskRoot 'output/native-prototype/Birdblob.NativePrototype.dll'
$taskOut=Join-Path $taskRoot 'output/qa'
if($IntervalSeconds -lt 1 -or $IntervalSeconds -gt 10){throw 'Sampling interval must be 1–10 seconds'}
# Query resident pages directly; Shared=0 is a private working-set page.
# This avoids slow WMI formatted-counter refreshes and their sparse-sample gaps.
Add-Type -TypeDefinition @'
using System;using System.Collections.Generic;using System.Runtime.InteropServices;using System.ComponentModel;
public static class BirdblobMemory {
 [StructLayout(LayoutKind.Sequential)]struct PMC {public uint cb,faults;public UIntPtr peakWS,workingSet,peakPaged,paged,peakNonPaged,nonPaged,pagefile,peakPagefile,privateBytes;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct PE {public uint size,usage,pid;public UIntPtr heap;public uint module,threads,parent;public int priority;public uint flags;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;}
 [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("psapi.dll",SetLastError=true)]static extern bool QueryWorkingSet(IntPtr process,IntPtr info,int size);
 [DllImport("psapi.dll",SetLastError=true)]static extern bool GetProcessMemoryInfo(IntPtr process,ref PMC counters,uint size);
 [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32FirstW(IntPtr snapshot,ref PE entry);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32NextW(IntPtr snapshot,ref PE entry);
 public static Dictionary<int,int> Parents(){var result=new Dictionary<int,int>();var h=CreateToolhelp32Snapshot(2,0);if(h==new IntPtr(-1))throw new Win32Exception();try{var p=new PE{size=(uint)Marshal.SizeOf<PE>()};if(Process32FirstW(h,ref p))do{result[(int)p.pid]=(int)p.parent;}while(Process32NextW(h,ref p));return result;}finally{CloseHandle(h);}}
 public static long[] Sample(int pid){var h=OpenProcess(0x410,false,pid);if(h==IntPtr.Zero)throw new Win32Exception();try{var c=new PMC{cb=(uint)Marshal.SizeOf<PMC>()};if(!GetProcessMemoryInfo(h,ref c,c.cb))throw new Win32Exception();int size=1024*1024;while(size<=64*1024*1024){var buffer=Marshal.AllocHGlobal(size);try{if(QueryWorkingSet(h,buffer,size)){long count=Marshal.ReadInt64(buffer);if(count<0||count>(size-8)/8)throw new InvalidOperationException("Invalid working-set count");long privatePages=0;for(int i=0;i<count;i++)if((Marshal.ReadInt64(buffer,8+i*8)&256)==0)privatePages++;return new[]{privatePages*Environment.SystemPageSize,(long)c.workingSet.ToUInt64(),(long)c.privateBytes.ToUInt64(),count};}if(Marshal.GetLastWin32Error()!=24&&Marshal.GetLastWin32Error()!=122)throw new Win32Exception();}finally{Marshal.FreeHGlobal(buffer);}size*=2;}throw new InvalidOperationException("Working-set query too large");}finally{CloseHandle(h);}}
}
'@
foreach($taskCount in $BirdCounts){
 $taskDirectory=Join-Path $taskOut ("native-memory-$taskCount-"+[guid]::NewGuid().ToString('N'));[void][IO.Directory]::CreateDirectory($taskDirectory)
 $taskResultFile=Join-Path $taskOut "native-memory-$taskCount-results.json"
 $taskDuration=if($taskCount -eq 2){$TwoBirdSeconds}else{$SixBirdSeconds}
 $taskStarted=[DateTime]::UtcNow;$taskClock=[Diagnostics.Stopwatch]::StartNew()
 $taskProcess=Start-Process -FilePath $Dotnet -ArgumentList @(('"'+$taskDll+'"'),"--birds=$taskCount",('"--diagnostics-dir='+$taskDirectory+'"')) -WindowStyle Hidden -PassThru
 $taskKnown=@{};$taskKnown[$taskProcess.Id]=$taskProcess.StartTime.ToUniversalTime().Ticks
 $taskSamples=[Collections.Generic.List[object]]::new();$taskNext=0.0
 try{
  while($taskClock.Elapsed.TotalSeconds -lt $WarmupSeconds+$taskDuration){
   $taskProcess.Refresh();if($taskProcess.HasExited){throw "Prototype exited early; see $taskDirectory"}
   $taskParents=[BirdblobMemory]::Parents()
   foreach($taskKnownId in @($taskKnown.Keys)){try{$taskExisting=Get-Process -Id $taskKnownId -ErrorAction Stop;if($taskExisting.StartTime.ToUniversalTime().Ticks -ne $taskKnown[$taskKnownId]){$taskKnown.Remove($taskKnownId)}}catch{$taskKnown.Remove($taskKnownId)}}
   do{$taskChanged=$false;foreach($taskPair in $taskParents.GetEnumerator()){if($taskKnown.ContainsKey($taskPair.Value)-and -not $taskKnown.ContainsKey($taskPair.Key)){try{$taskChild=Get-Process -Id $taskPair.Key -ErrorAction Stop;$taskKnown[$taskPair.Key]=$taskChild.StartTime.ToUniversalTime().Ticks;$taskChanged=$true}catch{}}}}while($taskChanged)
   $taskPrivate=0L;$taskWorking=0L;$taskCommit=0L;$taskDetails=@()
   foreach($taskOwnedId in @($taskKnown.Keys)){try{$taskMemory=[BirdblobMemory]::Sample($taskOwnedId);$taskPrivate+=$taskMemory[0];$taskWorking+=$taskMemory[1];$taskCommit+=$taskMemory[2];$taskDetails+=@{pid=$taskOwnedId;privateWorkingSetBytes=$taskMemory[0];workingSetBytes=$taskMemory[1];privateCommitBytes=$taskMemory[2]}}catch{if($taskOwnedId -eq $taskProcess.Id){throw}}}
   $taskElapsed=$taskClock.Elapsed.TotalSeconds
   $taskStateFile=Join-Path $taskDirectory 'state.json';$taskState=$null
   if(Test-Path -LiteralPath $taskStateFile){
    # Report writes can briefly overlap this read. Retry the actual file; never
    # convert a partial JSON read into an apparent one-bird/hidden sample.
    for($taskRead=0;$taskRead -lt 5;$taskRead++){try{$taskState=Get-Content -LiteralPath $taskStateFile -Raw -Encoding utf8|ConvertFrom-Json;if($null -eq $taskState.birds){throw 'Incomplete state report'};break}catch{if($taskRead -eq 4){throw};Start-Sleep -Milliseconds 10}}
   }
   if($taskElapsed -ge $WarmupSeconds -and ($null -eq $taskState -or ([DateTime]::UtcNow-(Get-Item -LiteralPath $taskStateFile).LastWriteTimeUtc).TotalSeconds -gt 5)){throw 'Missing or stale prototype state report'}
   $taskSamples.Add(@{seconds=$taskElapsed;privateWorkingSetBytes=$taskPrivate;workingSetBytes=$taskWorking;privateCommitBytes=$taskCommit;processes=$taskDetails;birds=$(@($taskState.birds).Count);hidden=$taskState.hidden})
   if($taskSamples.Count%5 -eq 0){@{status='running';birds=$taskCount;elapsedSeconds=$taskElapsed;latest=$taskSamples[-1];sampleCount=$taskSamples.Count;directory=$taskDirectory}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $taskOut "native-memory-$taskCount-progress.json") -Encoding utf8}
   $taskNext+=$IntervalSeconds;$taskWait=[Math]::Max(1,[Math]::Round(($taskNext-$taskClock.Elapsed.TotalSeconds)*1000));Start-Sleep -Milliseconds ([Math]::Min(10000,$taskWait))
  }
  $taskSteady=@($taskSamples|Where-Object{$_.seconds -ge $WarmupSeconds});$taskValues=@($taskSteady.privateWorkingSetBytes|Sort-Object);$taskGaps=@(for($i=1;$i -lt $taskSamples.Count;$i++){$taskSamples[$i].seconds-$taskSamples[$i-1].seconds});$taskMaxGap=($taskGaps|Measure-Object -Maximum).Maximum
  $taskCoverage=($taskSteady.Count -ge [Math]::Floor($taskDuration/$IntervalSeconds*.95))-and ($taskMaxGap -le $IntervalSeconds*3)-and ($taskSamples[0].seconds -le 10)-and (@($taskSteady|Where-Object{$_.hidden -or $_.birds -ne $taskCount}).Count -eq 0)
  $taskP95=$taskValues[[Math]::Max(0,[int][Math]::Ceiling($taskValues.Count*.95)-1)]
  $taskReport=@{passed=$taskCoverage;targetMet=($taskCoverage -and $taskP95 -lt 100000000);birds=$taskCount;startedAt=$taskStarted.ToString('o');elapsedSeconds=$taskClock.Elapsed.TotalSeconds;warmupSeconds=$WarmupSeconds;measuredSeconds=$taskDuration;sampleCount=$taskSamples.Count;steadySamples=$taskSteady.Count;maximumGapSeconds=$taskMaxGap;p95Bytes=$taskP95;medianBytes=$taskValues[[int][Math]::Floor(($taskValues.Count-1)/2)];startupPeakBytes=(@($taskSamples|Where-Object{$_.seconds -lt $WarmupSeconds}).privateWorkingSetBytes|Measure-Object -Maximum).Maximum;steadyPeakBytes=$taskValues[-1];targetBytes=100000000;samples=$taskSamples;dllSHA256=(Get-FileHash -LiteralPath $taskDll -Algorithm SHA256).Hash;directory=$taskDirectory;metric='Complete owned process tree private resident pages from QueryWorkingSet (Shared bit unset), plus working set and private commit. 100MB=100000000 bytes.'}
  $taskReport|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $taskResultFile -Encoding utf8
  Write-Output "Native memory birds=$taskCount valid=$taskCoverage p95=$taskP95 bytes"
  if(-not $taskCoverage){throw "Insufficient sample coverage: $taskResultFile"}
  if($taskCount -eq 2 -and $taskP95 -ge 100000000){throw 'Two-bird prototype missed the agreed target; discuss before migration.'}
 }finally{$taskProcess.Refresh();if(-not $taskProcess.HasExited){$taskProcess.Kill($true);$taskProcess.WaitForExit()}}
}
