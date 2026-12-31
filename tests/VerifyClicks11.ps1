param([string]$App)
$ErrorActionPreference='Stop'
if(!$IsWindows -or $env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Only for fresh GitHub-hosted Windows VMs'}
if(Test-Path 'Registry::HKEY_CLASSES_ROOT\roblox'){throw 'Existing player registration'}
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$test=Join-Path $env:RUNNER_TEMP ('Clicks11-'+[guid]::NewGuid())
[void](New-Item $test -ItemType Directory)
Copy-Item "$App\*.dll","$App\BestClient.exe" $test
$exe=Join-Path $test 'Clicks11.exe'
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 "/out:$exe" "/r:$test\BestClient.exe" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\System.Xaml.dll" "$PSScriptRoot\Clicks11.cs"
if($LASTEXITCODE){throw 'Compile failed'}
Copy-Item $exe "$test\RobloxPlayerBeta.exe"
try{
 $p=Start-Process $exe -WorkingDirectory $test -PassThru -WindowStyle Hidden
 if(!$p.WaitForExit(55000)){$p.Kill();throw 'Click test timeout'}
 if($p.ExitCode){throw "Click test failed $($p.ExitCode)"}
}finally{
 if(Test-Path "$test\click.txt"){Get-Content "$test\click.txt"}
 if(Test-Path "$test\events.txt"){Get-Content "$test\events.txt"|Select-Object -Last 12}
}
