[CmdletBinding()]
param([string]$Msi)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if(!$Msi){$Msi=Join-Path $root 'dist\msi\BestClient-10.0.0-x64.msi'}
$Msi=(Resolve-Path $Msi).Path
$wi=New-Object -ComObject WindowsInstaller.Installer
$db=$wi.OpenDatabase($Msi,0)
function Read-Column([string]$sql) {
 $view=$db.OpenView($sql)
 [void]$view.Execute()
 while($row=$view.Fetch()){$row.StringData(1)}
 [void]$view.Close()
}
$tables=Read-Column 'SELECT * FROM _Tables'
foreach($table in 'CustomAction','Binary','ServiceInstall','ServiceControl','Environment','SelfReg','MoveFiles','RemoveRegistry','IniFile','DuplicateFile'){
 if($tables -contains $table){throw "Unexpected table $table"}
}
$names=@('BestClient.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','OFL.txt','Sora-license.txt','WebView2-license.txt','WebView2-NOTICE.txt')
$files=@(Read-Column 'SELECT FileName FROM File'|ForEach-Object {($_ -split '\|')[-1]})
if(Compare-Object $names $files){throw 'Unexpected MSI files'}
$values=Read-Column 'SELECT Root FROM Registry'
if(@($values).Count -ne 8 -or ($values|Where-Object {$_ -ne '1'})){throw 'Invalid per-user scope'}
if(Read-Column "SELECT Value FROM Property WHERE Property='ALLUSERS'"){throw 'Machine-wide package'}
if((Read-Column 'SELECT Target FROM Shortcut') -ne '[#File0]'){throw 'Invalid shortcut'}
if((Read-Column 'SELECT Cabinet FROM Media') -notlike '#*'){throw 'Missing internal cabinet'}
Write-Output 'PASS per-user scope, shortcut, embedded payload, no custom actions or services'
$extract=Join-Path ([IO.Path]::GetTempPath()) ('BestClient-msi-'+[guid]::NewGuid().ToString('N'))
New-Item $extract -ItemType Directory|Out-Null
$proc=Start-Process -FilePath "$env:WINDIR\System32\msiexec.exe" -ArgumentList "/a ""$Msi"" /qn /norestart TARGETDIR=""$extract"" /l*v ""$extract\verify.log""" -Wait -PassThru -WindowStyle Hidden
if($proc.ExitCode){throw "MSI extraction failed $($proc.ExitCode) in $extract"}
foreach($name in $names){
 $got=@(Get-ChildItem -LiteralPath $extract -Recurse -File|Where-Object Name -eq $name)
 if($got.Count -ne 1 -or (Get-FileHash $got[0].FullName).Hash -ne (Get-FileHash "$root\dist\app\$name").Hash){throw "Payload mismatch for $name"}
}
Write-Output 'PASS all eight extracted payloads match build hashes'
