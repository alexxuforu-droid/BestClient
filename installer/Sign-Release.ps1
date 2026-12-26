[CmdletBinding()]
param(
 [Parameter(Mandatory)][string]$File,
 [Parameter(Mandatory)][ValidatePattern('^[0-9A-Fa-f]{40}$')][string]$PublisherThumbprint,
 [switch]$VerifyOnly
)
$ErrorActionPreference='Stop'
$tool=Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin\*\x64\signtool.exe' -File|Sort-Object FullName -Descending|Select-Object -First 1
if(!$tool){throw 'Install Windows SDK Signing Tools'}
$path=(Resolve-Path -LiteralPath $File).Path
if(!$VerifyOnly){
 $cert=Get-Item -LiteralPath "Cert:\CurrentUser\My\$PublisherThumbprint" -ErrorAction Stop
 if(!$cert.HasPrivateKey -or $cert.Subject -eq $cert.Issuer -or !$cert.Verify() -or $cert.EnhancedKeyUsageList.ObjectId -notcontains '1.3.6.1.5.5.7.3.3'){throw 'Trusted code signing identity required'}
 & $tool.FullName sign /sha1 $PublisherThumbprint /s My /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 $path
 if($LASTEXITCODE){throw 'Signing or timestamp failed'}
}
& $tool.FullName verify /pa /all /tw $path
if($LASTEXITCODE){throw 'Authenticode verification failed'}
$sig=Get-AuthenticodeSignature -LiteralPath $path
if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $PublisherThumbprint -or !$sig.TimeStamperCertificate -or $sig.SignerCertificate.Subject -eq $sig.SignerCertificate.Issuer){throw 'Wrong identity or missing timestamp'}
Write-Host "Verified signed and timestamped $path"
