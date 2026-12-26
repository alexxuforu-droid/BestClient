# Guided 8.5.2 -> 8.6.0 update. Both original MSI packages are checked before changing the installation.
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
 $prior='911EC6926480425203A8F60F24535012599BFCAFE5A2B6CF630F09D5B01390F4'
 $next='9F726DD5381EC230F12C4D75A1D96D16991C9733093F0CBB7F674AADB4A51883'
 if((Get-FileHash $exe).Hash -ne '2D74333F66B8D7609BFC5ECA3F47A835A6B786BB55B625C133B95DEF3D4BBD0F'){throw 'This upgrade requires the original 8.5.2 installation.'}
 $previous=Get-BestPackage '8.5.2' $prior
 $current=Get-BestPackage '8.6.0' $next
 if(Get-Process BestClient -ErrorAction SilentlyContinue){throw 'Close BestClient first'}
 Write-Host 'Both installers verified. Updating BestClient...'
 Invoke-BestMsi '/i' $current $next
 try{
  if((Get-Item $exe).VersionInfo.FileVersion -ne '8.6.0.0'){throw 'Unexpected installed version'}
  Test-BestDesktop $exe
 }catch{
  $problem=$_.Exception.Message
  Write-Warning "Health check failed. Restoring 8.5.2. $problem"
  Invoke-BestMsi '/x' $current $next
  Invoke-BestMsi '/i' $previous $prior
  if((Get-FileHash $exe).Hash -ne '2D74333F66B8D7609BFC5ECA3F47A835A6B786BB55B625C133B95DEF3D4BBD0F'){throw 'Rollback verification failed'}
  throw 'Upgrade stopped. Version 8.5.2 restored.'
 }
 Write-Host 'BestClient 8.6.0 installed. Desktop check passed.'
}
if($MyInvocation.InvocationName -ne '.'){Update-BestClient}
