# Guided 10.5.0 -> 11.0.0 update. Both original MSI packages are checked before changing the installation.
[CmdletBinding()]
param()
function Get-BestPackage([string]$Version,[string]$Expected){
 $cache=Join-Path $env:LOCALAPPDATA 'BestClient\Packages'
 [void](New-Item $cache -ItemType Directory -Force)
 $name="BestClient-$Version-x64.msi"
 $file=Join-Path $cache $name
 if(!(Test-Path -LiteralPath $file)){
  $temp=$file+'.'+[guid]::NewGuid().ToString('N')+'.part'
  try{
   Invoke-WebRequest "https://github.com/alexxuforu-droid/BestClient/releases/download/v$Version/$name" -OutFile $temp -UseBasicParsing
   if((Get-FileHash $temp).Hash -ne $Expected){throw 'Download verification failed'}
   [IO.File]::Move($temp,$file)
  }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
 }
 if((Get-FileHash $file).Hash -ne $Expected){throw "Incorrect cached package hash at $file"}
 return $file
}
function Invoke-BestMsi([string]$Operation,[string]$Package,[string]$Expected){
 if((Get-FileHash $Package).Hash -ne $Expected){throw 'Package changed'}
 $job=Start-Process "$env:SystemRoot\System32\msiexec.exe" -ArgumentList "$Operation ""$Package"" /qn /norestart" -WindowStyle Hidden -PassThru -Wait
 if($job.ExitCode -ne 0){throw "Windows Installer returned $($job.ExitCode)"}
}
function Test-BestDesktop([string]$Path){
 $probe=Start-Process -FilePath $Path -ArgumentList '--startup-check' -WorkingDirectory (Split-Path $Path) -PassThru -WindowStyle Hidden
 if(!$probe.WaitForExit(45000)){
  $probe.Kill()
  $probe.WaitForExit()
  throw 'Startup check timed out'
 }
 if($probe.ExitCode -ne 0){throw "Startup check failed ($($probe.ExitCode))"}
}
function Update-BestClient {
 $ErrorActionPreference='Stop'
 $exe=Join-Path $env:LOCALAPPDATA 'BestClient Desktop\BestClient.exe'
 $prior='771FFF9863DF02F1B7C4E79091B415B1ECF78941AD4155BD1D595DA98FED7795'
 $next='57B04F65D0C7704583F00CBA97B68B2E16C5C9EBD5468935F71F57A440209A6F'
 if((Get-FileHash $exe).Hash -ne '2544DFB7A7D63617020F36E23B5830E8B6FC4123A099B1C1BF6428DEC4EF5A4D'){throw 'This upgrade requires the original 10.5.0 installation.'}
 $previous=Get-BestPackage '10.5.0' $prior
 $current=Get-BestPackage '11.0.0' $next
 if(Get-Process BestClient -ErrorAction SilentlyContinue){throw 'Close BestClient first'}
 Write-Host 'Both installers verified. Updating BestClient...'
 Invoke-BestMsi '/i' $current $next
 try{
  if((Get-Item $exe).VersionInfo.FileVersion -ne '11.0.0.0'){throw 'Unexpected installed version'}
  Test-BestDesktop $exe
 }catch{
  $problem=$_.Exception.Message
  Write-Warning "Health check failed. Restoring 10.5.0. $problem"
  Invoke-BestMsi '/x' $current $next
  Invoke-BestMsi '/i' $previous $prior
  if((Get-FileHash $exe).Hash -ne '2544DFB7A7D63617020F36E23B5830E8B6FC4123A099B1C1BF6428DEC4EF5A4D'){throw 'Rollback verification failed'}
  throw 'Upgrade stopped. Version 10.5.0 restored.'
 }
 Write-Host 'BestClient 11.0.0 installed. Desktop check passed.'
}
if($MyInvocation.InvocationName -ne '.'){Update-BestClient}
