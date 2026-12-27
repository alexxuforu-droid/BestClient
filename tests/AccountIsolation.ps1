$ErrorActionPreference='Stop'
if(!$IsWindows -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only for fresh GitHub-hosted Windows VMs'}
$stage=Join-Path $env:PUBLIC ('Documents\BestClient-'+[guid]::NewGuid())
[void](New-Item $stage -ItemType Directory)
$msi=Join-Path $stage 'BestClient.msi'
Invoke-WebRequest 'https://github.com/alexxuforu-droid/BestClient/releases/download/v10.5.0/BestClient-10.5.0-x64.msi' -OutFile $msi
$expected=((Get-Content "$PSScriptRoot\..\SHA256SUMS.txt" -First 1) -split '  ')[0]
if((Get-FileHash $msi).Hash -ne $expected){throw 'Wrong MSI'}
$extract=Join-Path $stage 'Extract'
[void](New-Item $extract -ItemType Directory)
$proc=Start-Process msiexec.exe -ArgumentList "/a ""$msi"" /qn /norestart TARGETDIR=""$extract""" -Wait -PassThru -WindowStyle Hidden
if($proc.ExitCode){throw 'Extraction failed'}
$binary=Get-ChildItem $extract -Filter BestClient.exe -Recurse -File
$appHash=((Get-Content "$PSScriptRoot\..\SHA256SUMS.txt")[1] -split '  ')[0]
if((Get-FileHash $binary.FullName).Hash -ne $appHash){throw 'Wrong executable'}
Copy-Item $binary.FullName $stage
$script=Join-Path $stage 'UserCheck.ps1'
@'
param($step,$name,$hash,$appHash)
$ErrorActionPreference='Stop'
try{
 $env:PSModulePath="$PSHOME\Modules"
 $id=[Security.Principal.WindowsIdentity]::GetCurrent()
 if(([Security.Principal.WindowsPrincipal]$id).IsInRole('Administrators') -or $id.Name -ne "$env:COMPUTERNAME\$name"){throw 'Wrong user'}
 # Start-Process inherits the runner environment even with -LoadUserProfile.
 $env:USERPROFILE=(Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\$($id.User.Value)").ProfileImagePath
 $env:USERNAME=$name
 $env:LOCALAPPDATA=Join-Path $env:USERPROFILE 'AppData\Local'
 $env:APPDATA=Join-Path $env:USERPROFILE 'AppData\Roaming'
 $env:TEMP=$env:TMP=Join-Path $env:LOCALAPPDATA 'Temp'
 [void][IO.Directory]::CreateDirectory($env:TEMP)
 $homeDir=$env:LOCALAPPDATA
 if($homeDir -notlike "*\$name\AppData\Local"){throw "Unexpected profile root $homeDir"}
 $app=Join-Path $homeDir 'BestClient Desktop\BestClient.exe'
 $link=Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\BestClient.lnk'
 $marker=Join-Path $homeDir 'BestClient\Profile\island-style.txt'
 $product='{E26A477C-EB31-431D-9AE1-79592471189A}'
 $wi=New-Object -ComObject WindowsInstaller.Installer
 $msi=Join-Path $PSScriptRoot 'BestClient.msi'
 $sha=[Security.Cryptography.SHA256]::Create()
 $digest=[BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($msi))).Replace('-','')
 $sha.Dispose()
 if($digest -ne $hash){throw 'Package mismatch'}
 function Confirm-Install($present){
  if((Test-Path $app) -ne $present -or (Test-Path $link) -ne $present -or ($wi.ProductState($product) -eq 5) -ne $present){throw "Expected $present, app $(Test-Path $app), link $(Test-Path $link), product $($wi.ProductState($product))"}
 }
 function Run-Msi($action){
  $p=Start-Process msiexec.exe -ArgumentList "$action ""$msi"" /qn /norestart" -WindowStyle Hidden -Wait -PassThru
  if($p.ExitCode -eq 1625 -and $action -eq '/i'){
   [IO.File]::WriteAllText("$PSScriptRoot\$name.policy",'1625')
   return
  }
  if($p.ExitCode){throw "msiexec returned $($p.ExitCode)"}
 }
 Add-Type -AssemblyName System.Security
 $scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
 $blob=Join-Path $PSScriptRoot 'sample.bin'
 if($step -eq 'Install'){
  Confirm-Install $false
  if(Test-Path $marker){throw 'Unexpected shared marker'}
  Run-Msi /i
  Confirm-Install (!(Test-Path "$PSScriptRoot\$name.policy"))
  $bytes=[IO.File]::ReadAllBytes("$PSScriptRoot\BestClient.exe")
  if([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($bytes)).Replace('-','') -ne $appHash){throw 'Wrong release binary'}
  [void][Reflection.Assembly]::Load($bytes)
  $legacy=Join-Path $homeDir 'Hopline'
  [void][IO.Directory]::CreateDirectory($legacy)
  [IO.File]::WriteAllText("$legacy\island-style.txt",$name)
  if([Hopline.ProfileUpgrade]::Prepare($homeDir,$PSScriptRoot) -ne (Split-Path $marker)){throw 'Wrong destination'}
  if($name -eq 'BCOne'){
   [IO.File]::WriteAllBytes($blob,[Security.Cryptography.ProtectedData]::Protect([byte[]](3,5,7),$null,$scope))
  }else{
   $bytes=[IO.File]::ReadAllBytes($blob)
   try{[void][Security.Cryptography.ProtectedData]::Unprotect($bytes,$null,$scope);throw 'Shared protected data'}catch [Security.Cryptography.CryptographicException]{}
  }
 }else{
  $installed=!(Test-Path "$PSScriptRoot\$name.policy")
  Confirm-Install $installed
  if($name -eq 'BCOne'){
   if(([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($blob),$null,$scope) -join ',') -ne '3,5,7'){throw 'Owner decrypt failed'}
  }
  if($installed){Run-Msi /x}
  Confirm-Install $false
 }
 if((Get-Content $marker) -ne $name){throw 'Wrong user marker'}
}catch{[IO.File]::WriteAllText("$PSScriptRoot\$name.txt",$_.Exception.Message);exit 1}
'@|Set-Content $script
$users=@{}
Start-Service seclogon
foreach($name in 'BCOne','BCTwo'){
 $secret=ConvertTo-SecureString ('G3!'+[guid]::NewGuid().ToString('N')+'x') -AsPlainText -Force
 $user=New-LocalUser -Name $name -Password $secret
 Add-LocalGroupMember -Group Users -Member $user
 $users[$name]=[pscredential]::new("$env:COMPUTERNAME\$name",$secret)
}
foreach($step in 'Install','Remove'){
 foreach($name in 'BCOne','BCTwo'){
  $p=Start-Process "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -Credential $users[$name] -LoadUserProfile -WindowStyle Hidden -WorkingDirectory $stage -ArgumentList "-NoProfile -File ""$script"" $step $name $expected $appHash" -PassThru -Wait
  if($p.ExitCode){Get-Content "$stage\$name.txt" -ErrorAction SilentlyContinue;throw "$name $step failed $($p.ExitCode)"}
  if(Test-Path "$stage\$name.policy"){
   Write-Host "::warning::Standard user $name MSI installation blocked by Windows policy 1625. Install and uninstall coverage unavailable for this account."
  }else{Write-Host "PASS standard user $name $step, shortcut and registration"}
  Write-Host "PASS $name $step profile and account protection checks"
 }
}
