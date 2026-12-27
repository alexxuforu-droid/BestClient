# Guided 10.0.0 -> 10.5.0 update. Both original MSI packages are checked before changing the installation.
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
 $prior='89AB8B0BCFEB99D2E5F55E8076773BEF11F8804F24F6503E2AE64FF271D7EE51'
 $next='771FFF9863DF02F1B7C4E79091B415B1ECF78941AD4155BD1D595DA98FED7795'
 if((Get-FileHash $exe).Hash -ne 'C2B4475128985087E9CD499437006C4858ED0FA52A4D10F6F5360ADD19218097'){throw 'This upgrade requires the original 10.0.0 installation.'}
 $previous=Get-BestPackage '10.0.0' $prior
 $current=Get-BestPackage '10.5.0' $next
 if(Get-Process BestClient -ErrorAction SilentlyContinue){throw 'Close BestClient first'}
 Write-Host 'Both installers verified. Updating BestClient...'
 Invoke-BestMsi '/i' $current $next
 try{
  if((Get-Item $exe).VersionInfo.FileVersion -ne '10.5.0.0'){throw 'Unexpected installed version'}
  Test-BestDesktop $exe
 }catch{
  $problem=$_.Exception.Message
  Write-Warning "Health check failed. Restoring 10.0.0. $problem"
  Invoke-BestMsi '/x' $current $next
  Invoke-BestMsi '/i' $previous $prior
  if((Get-FileHash $exe).Hash -ne 'C2B4475128985087E9CD499437006C4858ED0FA52A4D10F6F5360ADD19218097'){throw 'Rollback verification failed'}
  throw 'Upgrade stopped. Version 10.0.0 restored.'
 }
 Write-Host 'BestClient 10.5.0 installed. Desktop check passed.'
}
if($MyInvocation.InvocationName -ne '.'){Update-BestClient}
