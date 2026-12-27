[CmdletBinding()]
param([string]$WixPath,[string]$PublisherThumbprint)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$work=Join-Path $root 'dist\msi'
$app=Join-Path $root 'dist\app'
New-Item $work -ItemType Directory -Force | Out-Null
if(!$WixPath){
 $zip=Join-Path $work 'wix314-binaries.zip'
 Invoke-WebRequest 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip' -OutFile $zip
 if((Get-FileHash $zip).Hash -ne '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'){throw 'Unexpected WiX toolset hash'}
 $WixPath=Join-Path $work ('wix-'+[guid]::NewGuid().ToString('N'))
 Expand-Archive $zip $WixPath
}
if($PublisherThumbprint){& "$PSScriptRoot\Sign-Release.ps1" -File "$app\BestClient.exe" -PublisherThumbprint $PublisherThumbprint}
else{Write-Warning 'Unsigned build. No publisher identity supplied.'}
$obj=Join-Path $work 'BestClient.wixobj'
$package=Join-Path $work 'BestClient-10.5.0-x64.msi'
& "$WixPath\candle.exe" -nologo -arch x64 "-dApp=$app" "-dIcon=$root\assets\BestClient.ico" -out $obj "$PSScriptRoot\BestClient.wxs"
if($LASTEXITCODE){throw 'WiX compile failed'}
& "$WixPath\light.exe" -nologo -out $package $obj
if($LASTEXITCODE){throw 'WiX link failed'}
if($PublisherThumbprint){
 & "$PSScriptRoot\Sign-Release.ps1" -File $package -PublisherThumbprint $PublisherThumbprint
 & "$PSScriptRoot\Sign-Release.ps1" -File "$app\BestClient.exe" -PublisherThumbprint $PublisherThumbprint -VerifyOnly
}
Get-FileHash $package
