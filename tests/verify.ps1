param([string]$App)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if(!$App){$App=Join-Path $root 'dist\app'}
$test=Join-Path ([IO.Path]::GetTempPath()) ('BestClient-check-'+[guid]::NewGuid().ToString('N'))
New-Item $test -ItemType Directory | Out-Null
Copy-Item -LiteralPath (Join-Path $App 'BestClient.exe') -Destination $test
$fx="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /r:System.IO.Compression.dll /platform:x64 "/out:$test\Check.exe" "/r:$test\BestClient.exe" "$PSScriptRoot\ProfileTests.cs"
if($LASTEXITCODE){throw 'Test compilation failed'}
& "$test\Check.exe"
if($LASTEXITCODE){throw 'Migration tests failed'}
