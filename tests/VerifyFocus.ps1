param([string]$App)
$ErrorActionPreference='Stop'
if(!$IsWindows -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only for fresh GitHub-hosted Windows VMs'}
if(Test-Path 'Registry::HKEY_CLASSES_ROOT\roblox'){throw 'Existing player registration'}
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$test=Join-Path $env:RUNNER_TEMP ('FocusChecks-'+[guid]::NewGuid())
[void](New-Item $test -ItemType Directory)
Copy-Item "$App\*.dll","$App\BestClient.exe" $test
$exe=Join-Path $test 'FocusChecks.exe'
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 "/out:$exe" "/r:$test\BestClient.exe" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\System.Xaml.dll" "$PSScriptRoot\FocusChecks.cs"
if($LASTEXITCODE){throw 'Compile failed'}
# Disposable player stub receives only generated test URIs in this empty VM.
$key='HKCU:\Software\Classes\roblox'
[void](New-Item $key)
try{
 Set-Item $key -Value 'URL:BestClient VM fixture'
 [void](New-ItemProperty $key -Name 'URL Protocol' -Value '' -PropertyType String)
 [void](New-Item "$key\shell\open\command" -Force)
 Set-Item "$key\shell\open\command" -Value ('"'+$exe+'" "%1"')
 $p=Start-Process $exe -WorkingDirectory $test -PassThru -WindowStyle Hidden
 if(!$p.WaitForExit(125000)){$p.Kill();throw 'Focus check timed out'}
 if($p.ExitCode){throw "Focus check failed $($p.ExitCode)"}
}finally{
 Remove-Item -LiteralPath 'HKCU:\Software\Classes\roblox' -Recurse
 if(Test-Path "$test\focus.txt"){Get-Content "$test\focus.txt"}
}
