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
$env:BC_TWO_TRACKS=Join-Path $env:RUNNER_TEMP 'two.mp4'
ffmpeg.exe -v error -y -i $env:BC_TEST_VIDEO -map 0:v -map 0:a -map 0:a -c copy $env:BC_TWO_TRACKS
if($LASTEXITCODE){throw 'Generate two tracks'}
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$test=Join-Path $env:TEMP ('PlayChecks-'+[guid]::NewGuid())
[void](New-Item $test -ItemType Directory)
Copy-Item "$App\*.dll","$App\BestClient.exe" $test
& "$fx\csc.exe" /nologo /platform:x64 "/out:$test\Check.exe" "/r:$test\BestClient.exe" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\System.Xaml.dll" "$PSScriptRoot\PlayChecks.cs" "$PSScriptRoot\PlaybookChecks.cs" "$PSScriptRoot\OrbitChecks.cs" "$PSScriptRoot\ClientChecks.cs"
if($LASTEXITCODE){throw 'Compile failed'}
# The test constructs a detached WPF tree. It never calls Shell.Main or launches the player.
$pr=Start-Process "$test\Check.exe" -WorkingDirectory $test -PassThru -WindowStyle Hidden -RedirectStandardOutput "$test\out.txt" -RedirectStandardError "$test\err.txt"
if(!$pr.WaitForExit(90000)){$pr.Kill();throw 'Check timed out'}
Get-Content "$test\out.txt"
if($pr.ExitCode){Get-Content "$test\err.txt";throw 'Play checks failed'}
foreach($script in "Voice95.js","Remote95.js"){
 node --check (Join-Path $env:RUNNER_TEMP $script)
 if($LASTEXITCODE){throw "JS syntax $script"}
}
$movie=Get-Content (Join-Path $env:RUNNER_TEMP render95.txt) -Raw
$dimensions=ffprobe.exe -v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 $movie
if($dimensions -ne '720,1280'){throw "Incorrect dimensions $dimensions"}
Write-Host "PASS ffprobe confirmed 720x1280"
