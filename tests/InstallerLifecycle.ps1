param([ValidateSet('clean','upgrade','rollback','focus')][string]$Scenario='clean')
$ErrorActionPreference='Stop'
if(!$IsWindows -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only for fresh GitHub-hosted Windows VMs'}
Write-Host "System account $([Security.Principal.WindowsIdentity]::GetCurrent().IsSystem)"
$app="$env:LOCALAPPDATA\BestClient Desktop"
$exe="$app\BestClient.exe"
$old="$env:LOCALAPPDATA\Hopline"
$data="$env:LOCALAPPDATA\BestClient\Profile"
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'BestClient.lnk'
$reg='HKCU:\Software\BestClient\Desktop'
foreach($p in $old,$app,$data,$link,$reg){if(Test-Path $p){throw "Existing data at $p"}}
function Assert-Test($ok,$why){
 if(!$ok){throw $why}
 Write-Host "PASS $why"
}
$manifest=Get-Content "$PSScriptRoot\..\SHA256SUMS.txt"
$msi="$env:RUNNER_TEMP\BestClient-11.0.0-x64.msi"
Invoke-WebRequest 'https://github.com/alexxuforu-droid/BestClient/releases/download/v11.0.0/BestClient-11.0.0-x64.msi' -OutFile $msi
Assert-Test ((Get-FileHash $msi).Hash -eq ($manifest[0] -split '  ')[0]) 'Public MSI SHA-256'
$wi=New-Object -ComObject WindowsInstaller.Installer
$db=$wi.OpenDatabase($msi,0)
$query=$db.OpenView("SELECT Value FROM Property WHERE Property='ProductCode'")
[void]$query.Execute()
$product=$query.Fetch().StringData(1)
[void]$query.Close()
$issues=[Collections.Generic.List[string]]::new()
function Invoke-Package($stage,$action){
 $log="$env:RUNNER_TEMP\$stage.log"
 $process=Start-Process msiexec.exe -ArgumentList "$action ""$msi"" /qn /norestart /l*v ""$log""" -WindowStyle Hidden -PassThru -Wait
 if($process.ExitCode){
  Select-String -Path $log -Pattern 'Return value 3|Error [0-9]{4}' -Context 4,1|Select-Object -First 4
  throw "$stage failed $($process.ExitCode)"
 }
 Write-Host "$stage msiexec exit code $($process.ExitCode)"
 $install=$action -eq '/i'
 foreach($path in $link,$reg,$exe){Assert-Test ((Test-Path $path) -eq $install) "$stage $(Split-Path $path -Leaf)"}
 $state=$wi.ProductState($product)
 $paths=@('HKCU:\Software','HKLM:\Software','HKCU:\Software\WOW6432Node','HKLM:\Software\WOW6432Node')
 $entries=@(foreach($root in $paths){
  $key="$root\Microsoft\Windows\CurrentVersion\Uninstall\$product"
  if(Test-Path -LiteralPath $key){Write-Host "Registration $root";Get-ItemProperty -LiteralPath $key}
 })
 Write-Host "Windows Installer product state $state, registrations $($entries.Count)"
 if($install -and ($entries.Count -ne 1 -or $entries[0].DisplayName -ne 'BestClient' -or $state -ne 5) -or !$install -and ($entries.Count -gt 0 -or $state -ne -1)){
  Select-String -Path $log -Pattern 'PROPERTY CHANGE:.*ALLUSERS|RegisterProduct|ARPSYSTEMCOMPONENT|Property\(S\): ALLUSERS|Product is managed'|Select-Object -First 7|ForEach-Object {Write-Host $_.Line}
  $issues.Add("$stage product registration")
 }else{Write-Host "PASS $stage product registration"}
 foreach($line in $manifest[1..8]){
  $hash,$name=$line -split '  '
  $path=Join-Path $app (Split-Path $name -Leaf)
  if($install){if((Get-FileHash $path).Hash -ne $hash){throw "Wrong hash for $name"}}
  elseif(Test-Path $path){throw "Leftover $name"}
 }
 if($install){Assert-Test ((New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -eq $exe) "$stage shortcut target"}
 Assert-Test (!(Get-Process BestClient -ErrorAction SilentlyContinue)) "$stage eight payloads checked, no auto-launch"
}
if($Scenario -eq 'focus'){
 Invoke-Package Install /i
 try{ & "$PSScriptRoot\VerifyFocus.ps1" -App $app }
 finally{ Invoke-Package Cleanup /x }
 return
}
function Get-Snapshot($folder){
 $lines=Get-ChildItem $folder -Recurse -File -Force|Sort-Object FullName|ForEach-Object {$_.FullName.Substring($folder.Length)+' '+(Get-FileHash $_.FullName).Hash}
 if(!$lines){throw 'Empty snapshot'}
 return ($lines -join '|')
}
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class LifecycleWindow {
 delegate bool Callback(IntPtr window,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder title,int size);
 [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr window,int cmd);
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr window);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr window,Callback callback,IntPtr data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int n);
 public static void Describe(IntPtr h){
  var s=new StringBuilder(800);
  GetClassName(h,s,800); Console.WriteLine("Window class "+s);
  if(s.ToString()=="#32770")EnumChildWindows(h,delegate(IntPtr c,IntPtr tag){GetWindowText(c,s,800);Console.WriteLine(s);return true;},IntPtr.Zero);
 }
 public static IntPtr Find(int pid){
  IntPtr main=IntPtr.Zero;
  EnumWindows(delegate(IntPtr h,IntPtr data){
   uint id; GetWindowThreadProcessId(h,out id);
   if(id==pid){var s=new StringBuilder(240);GetWindowText(h,s,240);if(s.ToString()=="BestClient"){
    GetClassName(h,s,240);
    if(s.ToString().StartsWith("HwndWrapper[")){main=h;return false;}
    if(s.ToString()=="#32770")Describe(h);
   }}
   return true;
  },IntPtr.Zero);
  return main;
 }
}
"@
function Invoke-Desktop($step){
 $p=Start-Process $exe -WorkingDirectory $app -WindowStyle Hidden -PassThru
 $clock=[Diagnostics.Stopwatch]::StartNew()
 do{
  Start-Sleep -Milliseconds 400
  if($p.HasExited){throw "App exited early $($p.ExitCode)"}
  $hwnd=[LifecycleWindow]::Find($p.Id)
  if($clock.Elapsed.TotalSeconds -gt 40){throw "No WPF window, title $($p.MainWindowTitle)"}
 }while($hwnd -eq [IntPtr]::Zero)
 [LifecycleWindow]::Describe($hwnd)
 Start-Sleep -Seconds 2
 Write-Host "Exited $($p.HasExited)"
 if([LifecycleWindow]::Find($p.Id) -ne $hwnd){throw "Main window changed unexpectedly"}
 Assert-Test ((Get-Content "$data\sessions8.json" -Raw|ConvertFrom-Json).running -eq $true) "$step session open"
 if($Scenario -eq 'upgrade' -and $step -in 'Previous','First'){
  Start-Sleep -Seconds 6
  $p.Refresh()
  $start=$p.TotalProcessorTime.TotalMilliseconds
  $time=[Diagnostics.Stopwatch]::StartNew()
  $samples=foreach($sample in 1..30){
   Start-Sleep -Seconds 1
   $p.Refresh()
   $p.WorkingSet64/1MB
  }
  $stats=$samples|Measure-Object -Average -Maximum
  Write-Host ("MEMORY $step mean {0:N1} MiB, peak sample {1:N1} MiB" -f $stats.Average,$stats.Maximum)
  $p.Refresh()
  $cpu=100*($p.TotalProcessorTime.TotalMilliseconds-$start)/$time.ElapsedMilliseconds
  $working=$p.WorkingSet64/1MB
  $privateMem=$p.PrivateMemorySize64/1MB
  $line="IDLE $step 30 seconds, one-core CPU {0:N3}%, working set {1:N1} MiB, private {2:N1} MiB" -f $cpu,$working,$privateMem
  Write-Host $line
  Add-Content $env:GITHUB_STEP_SUMMARY $line
  Assert-Test ($working -lt 180 -and $cpu -lt 2) "$step idle budget"
  [void][LifecycleWindow]::ShowWindowAsync($hwnd,6)
  Start-Sleep -Seconds 8
  Assert-Test ([LifecycleWindow]::IsIconic($hwnd)) "$step minimized"
  $p.Refresh()
  $start=$p.TotalProcessorTime.TotalMilliseconds
  $time.Restart()
  $min=foreach($sample in 1..30){
   Start-Sleep -Seconds 1
   $p.Refresh()
   $p.WorkingSet64/1MB
  }
  $minstats=$min|Measure-Object -Average -Maximum
  $mincpu=100*($p.TotalProcessorTime.TotalMilliseconds-$start)/$time.ElapsedMilliseconds
  Write-Host ("MINIMIZED $step mean {0:N2} peak {1:N2} private {2:N2} MiB CPU {3:N3}%" -f $minstats.Average,$minstats.Maximum,($p.PrivateMemorySize64/1MB),$mincpu)
  Assert-Test ([LifecycleWindow]::IsIconic($hwnd)) "$step stayed minimized"
  if($step -eq 'First'){
   Assert-Test ($stats.Maximum -lt 120 -and $minstats.Maximum -lt 50) "10.5 working set targets"
   if($cpu -ge .3 -or $mincpu -ge .3){Write-Warning '10.5 one-core CPU target missed'}
  }
  [void][LifecycleWindow]::ShowWindowAsync($hwnd,9)
  Start-Sleep -Seconds 2
  Assert-Test (!$p.HasExited -and ![LifecycleWindow]::IsIconic($hwnd)) "$step restored"
 }
 if(![LifecycleWindow]::PostMessage($hwnd,16,0,0)){throw "Could not close app"}
 if(!$p.WaitForExit(20000)){throw "Close timed out, title $($p.MainWindowTitle)"}
 Assert-Test ($p.ExitCode -eq 0) "$step WPF clean exit"
 Assert-Test ((Get-Content "$data\sessions8.json" -Raw|ConvertFrom-Json).running -eq $false) "$step session saved"
}
function New-Visit($folder,$index){
 $id=[guid]::NewGuid()
 $time=[datetime]::UtcNow.AddMinutes($index-60).Ticks
 (@('123',$id,$time) -join [char]9)|Add-Content "$folder\excluded.tsv" -Encoding ascii
 ($id.ToString("N")+' 2')|Add-Content "$folder\outcomes.txt" -Encoding ascii
}
New-Item $old -ItemType Directory|Out-Null
1..31|ForEach-Object {New-Visit $old $_}
[byte[]]$bytes=1..166|ForEach-Object {[guid]::NewGuid().ToByteArray()}
[IO.File]::WriteAllBytes("$old\blocked.bin",$bytes)
@('','1','2','False','False','False','False')|Set-Content "$old\settings.txt"
'Fluid'|Set-Content "$old\island-style.txt"
'{"Theme":2,"Island":true,"Seconds":43,"Fav":["123"],"GameGain":76,"ClipLength":22,"ClearIndex":0,"desk":{"muted":"sample","sleep":true}}'|Set-Content "$old\hopline2.json"
'{"hunts":[{"goal":"Sample","attempts":4,"place":"123","seconds":44}],"elapsed":0,"running":false}'|Set-Content "$old\sessions8.json"
'{"aliases":{"12":"Scout"}}'|Set-Content "$old\field85.json"
if($Scenario -ne 'clean'){
 $before=Get-Content "$old\hopline2.json" -Raw|ConvertFrom-Json
 $before|Add-Member -NotePropertyName Defaults -NotePropertyValue @(1,2,0,0,0)
 $before|ConvertTo-Json -Depth 20|Set-Content "$old\hopline2.json"
 $previous="$env:RUNNER_TEMP\BestClient-10.5.0-x64.msi"
 Invoke-WebRequest 'https://github.com/alexxuforu-droid/BestClient/releases/download/v10.5.0/BestClient-10.5.0-x64.msi' -OutFile $previous
 Assert-Test ((Get-FileHash $previous).Hash -eq '771FFF9863DF02F1B7C4E79091B415B1ECF78941AD4155BD1D595DA98FED7795') 'Previous release SHA-256'
 $proc=Start-Process msiexec.exe -ArgumentList "/i ""$previous"" /qn /norestart" -PassThru -Wait -WindowStyle Hidden
 Assert-Test ($proc.ExitCode -eq 0 -and (Get-Item $exe).VersionInfo.FileVersion -eq '10.5.0.0') 'Previous version installed'
 Invoke-Desktop Previous
 $prior=Get-Snapshot $data
}
$original=Get-Snapshot $old
if($Scenario -eq 'rollback'){
 . "$PSScriptRoot\..\installer\Update-Safely.ps1"
 $realProbe=(Get-Command Test-BestDesktop).ScriptBlock
 $failed=$false
 try{
  & {
   function Test-BestDesktop([string]$Path){
    & $realProbe $Path
    Write-Host 'PASS candidate rendered before fault injection'
    throw 'Simulated failing post-update check'
   }
   Update-BestClient
  }
 }catch{
  if($_.Exception.Message -ne 'Upgrade stopped. Version 10.5.0 restored.'){throw}
  $failed=$true
 }
 Assert-Test ($failed -and (Get-Item $exe).VersionInfo.FileVersion -eq '10.5.0.0') 'Health failure restored previous build'
 Assert-Test ((Get-Snapshot $data) -ceq $prior) 'Rollback preserved every profile file'
 Invoke-Desktop RolledBack
 $prior=Get-Snapshot $data
 Update-BestClient
}else{Invoke-Package Install /i}
Assert-Test ((Get-Item $exe).VersionInfo.FileVersion -eq '11.0.0.0') 'Patched version installed'
if($Scenario -ne 'clean'){
 Assert-Test ($wi.ProductState('{E26A477C-EB31-431D-9AE1-79592471189A}') -eq -1) 'Old product unregistered'
 Assert-Test ((Get-Snapshot $data) -ceq $prior) 'Upgrade retained every profile file'
}else{Assert-Test (!(Test-Path $data)) 'Migration deferred until first launch'}
if($Scenario -eq 'clean'){
 & "$PSScriptRoot\verify.ps1" -App $app
 & "$PSScriptRoot\VerifyPlay.ps1" -App $app
 node "$PSScriptRoot\FriendsLive.test.cjs"
 if($LASTEXITCODE){throw "Friends checks failed"}
 $missing=Join-Path $app 'WebView2Loader.dll'
 $expected=(Get-FileHash $missing).Hash
 Move-Item -LiteralPath $missing -Destination (Join-Path $env:RUNNER_TEMP 'absent-loader.dll')
 $probe=Start-Process $exe -ArgumentList '--startup-check' -WindowStyle Hidden -PassThru
 Assert-Test ($probe.WaitForExit(60000) -and $probe.ExitCode -eq 0) 'Startup probe and missing DLL repair'
 Assert-Test ((Get-FileHash $missing).Hash -eq $expected) 'Repaired DLL hash'
}
Invoke-Desktop First
foreach($name in 'excluded.tsv','blocked.bin','outcomes.txt','settings.txt','island-style.txt','field85.json'){
 if((Get-FileHash "$data\$name").Hash -ne (Get-FileHash "$old\$name").Hash){
  if($name -eq 'settings.txt'){
   Write-Host "Before: $((Get-Content "$old\$name") -join '|')"
   Write-Host "After: $((Get-Content "$data\$name") -join '|')"
  }
  $issues.Add("Imported $name changed")
 }else{Write-Host "PASS Imported $name unchanged"}
}
$options=Get-Content "$data\hopline2.json" -Raw|ConvertFrom-Json
Assert-Test ($options.Theme -eq 2 -and $options.Seconds -eq 43 -and $options.Fav -contains '123' -and $options.desk.muted -eq 'sample' -and $options.GameGain -eq 76 -and $options.ClipLength -eq 22) 'Imported preferences'
New-Visit $data 32
Assert-Test (($options.Defaults -join ',') -eq '1,2,0,0,0') 'Legacy sort and seat requirement persisted'
$options.orbit.route='123/300,456/600'
$options.orbit.leg=1
$options.orbit.remaining=279
$options.orbit.data=[pscustomobject]@{'kit.123'='count|Rounds|5'; 'wiki.123.Guide'='Kept'}
$options.Seconds=87
$options.desk.laptop=2
$options.MinimizeOnHop=$false
$options.MinimumLobby=[pscustomobject]@{'123'=2}
$options.ClearReason='Manual / 3 visits'
$options.Fav+=@('456')
$options.desk.muted='after migration'
$options.client.accounts[1].name='Guest'
$options.client.accounts[1].fav=@('321')
$options.client.accounts[1].store=[pscustomobject]@{'budget'='45';'look.Blue'='11,12';'lens.123'='Coins 400';'edition'='on';'nav'='0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16'}
$options.client.reduce=$true
$options | ConvertTo-Json -Depth 50 -Compress |Set-Content "$data\hopline2.json"
'Prism'|Set-Content "$data\island-style.txt"
Invoke-Desktop Changed
$after=Get-Snapshot $data
$history=@{}
foreach($n in 'excluded.tsv','blocked.bin','outcomes.txt','settings.txt','island-style.txt','field85.json','imported-hopline-v1.txt','hopline2.json','sessions8.json'){$history[$n]=(Get-FileHash "$data\$n").Hash}
Invoke-Package Uninstall /x
Assert-Test ((Get-Snapshot $data) -ceq $after) 'Every profile file identical after removal'
Invoke-Package Reinstall /i
Assert-Test ((Get-Snapshot $data) -ceq $after) 'Every profile file identical after reinstall'
Invoke-Desktop Reopened
foreach($n in $history.Keys){Assert-Test ((Get-FileHash "$data\$n").Hash -eq $history[$n]) "Reopened $n unchanged"}
$settings=Get-Content "$data\hopline2.json" -Raw|ConvertFrom-Json
Assert-Test ($settings.client.accounts[1].store.'lens.123' -eq 'Coins 400' -and $settings.client.accounts[1].store.edition -eq 'on' -and $settings.client.accounts[1].store.nav.EndsWith('15,16')) 'Lens baseline, editorial and navigation layout survive reinstall'
Assert-Test ($settings.client.accounts[1].name -eq 'Guest' -and $settings.client.accounts[1].fav[0] -eq '321' -and $settings.client.accounts[1].store.'look.Blue' -eq '11,12' -and $settings.client.accounts[1].store.budget -eq '45' -and $settings.client.reduce) 'Secondary profile, outfit, budget and accessibility retained'
Assert-Test ($settings.orbit.remaining -eq 279 -and $settings.orbit.leg -eq 1 -and $settings.orbit.route -eq '123/300,456/600' -and $settings.orbit.data.'kit.123' -eq 'count|Rounds|5' -and $settings.orbit.data.'wiki.123.Guide' -eq 'Kept') 'Orbit route checkpoint, panel and wiki preserved'
Assert-Test ($settings.desk.laptop -eq 2 -and $settings.MinimizeOnHop -eq $false) "Laptop mode and focus setting retained"
Assert-Test ($settings.MinimumLobby.'123' -eq 2 -and $settings.ClearReason -eq 'Manual / 3 visits') 'Lobby limits and history diagnostics persisted'
Assert-Test ($settings.Seconds -eq 87 -and ($settings.Fav -join ',') -eq '123,456' -and $settings.desk.muted -eq 'after migration' -and $settings.GameGain -eq 76 -and $settings.ClipLength -eq 22) 'New and migrated settings survive reopening'
Assert-Test ((Get-Content "$data\sessions8.json" -Raw|ConvertFrom-Json).hunts[0].attempts -eq 4) 'Hunt retained'
Assert-Test ((Get-Content "$data\excluded.tsv").Count -eq 32 -and (Get-Item "$data\blocked.bin").Length -eq 2656) '32 visible records and 166 hidden IDs'
Invoke-Package Cleanup /x
Assert-Test ((Get-Snapshot $old) -ceq $original) 'Original profile untouched throughout'
if($issues.Count){throw ($issues -join ', ')}
