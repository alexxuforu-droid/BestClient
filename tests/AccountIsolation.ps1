$ErrorActionPreference='Stop'
if(!$IsWindows -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only for fresh GitHub-hosted Windows VMs'}
$stage=Join-Path $env:PUBLIC ('Documents\BestClient-'+[guid]::NewGuid())
[void](New-Item $stage -ItemType Directory)
$msi=Join-Path $stage 'BestClient.msi'
Invoke-WebRequest 'https://github.com/alexxuforu-droid/BestClient/releases/download/v8.6.0/BestClient-8.6.0-x64.msi' -OutFile $msi
$expected=((Get-Content "$PSScriptRoot\..\SHA256SUMS.txt" -First 1) -split '  ')[0]
if((Get-FileHash $msi).Hash -ne $expected){throw 'Wrong MSI'}
$script=Join-Path $stage 'UserCheck.ps1'
@'
param($step,$name,$hash)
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
 $marker=Join-Path $homeDir 'BestClient\Profile\marker.txt'
 $product='{46CE6FB8-7A31-4DBB-9AC5-6BB3B832ABF6}'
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
  if($p.ExitCode){throw "msiexec returned $($p.ExitCode)"}
 }
 Add-Type -AssemblyName System.Security
 $scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
 $blob=Join-Path $PSScriptRoot 'sample.bin'
 if($step -eq 'Install'){
  Confirm-Install $false
  if(Test-Path $marker){throw 'Unexpected shared marker'}
  Run-Msi /i
  Confirm-Install $true
  [void](New-Item (Split-Path $marker) -ItemType Directory -Force)
  Set-Content $marker $name
  if($name -eq 'BCOne'){
   [IO.File]::WriteAllBytes($blob,[Security.Cryptography.ProtectedData]::Protect([byte[]](3,5,7),$null,$scope))
  }else{
   $bytes=[IO.File]::ReadAllBytes($blob)
   try{[void][Security.Cryptography.ProtectedData]::Unprotect($bytes,$null,$scope);throw 'Shared protected data'}catch [Security.Cryptography.CryptographicException]{}
  }
 }else{
  Confirm-Install $true
  if($name -eq 'BCOne'){
   if(([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($blob),$null,$scope) -join ',') -ne '3,5,7'){throw 'Owner decrypt failed'}
  }
  Run-Msi /x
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
  $p=Start-Process "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -Credential $users[$name] -LoadUserProfile -WindowStyle Hidden -WorkingDirectory $stage -ArgumentList "-NoProfile -File ""$script"" $step $name $expected" -PassThru -Wait
  if($p.ExitCode){Get-Content "$stage\$name.txt" -ErrorAction SilentlyContinue;throw "$name $step failed $($p.ExitCode)"}
  Write-Host "PASS standard user $name $step, shortcut, registration and profile isolation"
 }
}
