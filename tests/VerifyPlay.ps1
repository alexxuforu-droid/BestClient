param([string]$App)
$ErrorActionPreference='Stop'
if(!$App){$App=Join-Path $PSScriptRoot '..\dist\play'}
if($env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or $env:GITHUB_ACTIONS -ne 'true'){throw 'Only run play tests in disposable GitHub Windows VMs'}
if(!(Get-Command ffmpeg.exe -ErrorAction SilentlyContinue)){
 choco install ffmpeg --yes --no-progress
 if($LASTEXITCODE){throw 'FFmpeg test dependency unavailable'}
}
$env:BC_TEST_VIDEO=Join-Path $env:RUNNER_TEMP 'fixture.mp4'
ffmpeg.exe -v error -y -f lavfi -i "color=c=white:size=480x270:rate=30" -f lavfi -i "sine=frequency=200:duration=3" -t 3 -c:v libx264 -threads 2 -c:a aac $env:BC_TEST_VIDEO
if($LASTEXITCODE){throw 'Generate synthetic audiovisual fixture'}
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$test=Join-Path $env:TEMP ('PlayChecks-'+[guid]::NewGuid())
[void](New-Item $test -ItemType Directory)
Copy-Item "$App\*.dll","$App\BestClient.exe" $test
& "$fx\csc.exe" /nologo /platform:x64 "/out:$test\Check.exe" "/r:$test\BestClient.exe" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\System.Xaml.dll" "$PSScriptRoot\PlayChecks.cs" "$PSScriptRoot\PlaybookChecks.cs"
if($LASTEXITCODE){throw 'Compile failed'}
# The test constructs a detached WPF tree. It never calls Shell.Main or launches the player.
$pr=Start-Process "$test\Check.exe" -WorkingDirectory $test -PassThru -WindowStyle Hidden -RedirectStandardOutput "$test\out.txt" -RedirectStandardError "$test\err.txt"
if(!$pr.WaitForExit(30000)){$pr.Kill();throw 'Check timed out'}
Get-Content "$test\out.txt"
if($pr.ExitCode){Get-Content "$test\err.txt";throw 'Play checks failed'}
