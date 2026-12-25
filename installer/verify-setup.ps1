[CmdletBinding()]
param([switch]$KeepFixture)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$setup = Join-Path $repo 'BestClient-Setup.exe'
if (!(Test-Path -LiteralPath $setup -PathType Leaf)) { throw 'Build BestClient Setup first.' }
$base = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$work = Join-Path $base ('BestClient-Setup-Verify-'+[guid]::NewGuid().ToString('N'))
if (Test-Path -LiteralPath $work) { throw 'Temporary verification folder already exists.' }
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $extract = Join-Path $work 'Extracted'
    $proc = Start-Process -FilePath $setup -ArgumentList @('/extract',('"{0}"' -f $extract)) -WindowStyle Hidden -Wait -PassThru
    if ($proc.ExitCode -ne 0) { throw "Silent extraction failed: $($proc.ExitCode)" }
    $manifestAssembly = [Reflection.Assembly]::LoadFile($setup)
    $resource = $manifestAssembly.GetManifestResourceStream('BestClient.Payload.Manifest')
    if ($null -eq $resource) { throw 'Missing package manifest.' }
    $reader = New-Object IO.StreamReader($resource)
    try { $lines = $reader.ReadToEnd() -split "\r?\n" } finally { $reader.Dispose() }
    $entries = @($lines | Select-Object -Skip 2 | Where-Object { $_ -ne '' })
    if ($entries.Count -ne 9 -or @(Get-ChildItem -LiteralPath $extract -Force).Count -ne 9) { throw 'Wrong extracted payload count.' }
    foreach ($line in $entries) {
        $parts = $line -split "`t"
        $name = $parts[0];$file = Join-Path $extract $name
        if ((Get-Item -LiteralPath $file).Length -ne [long]$parts[1] -or (Get-FileHash -LiteralPath $file).Hash -ine $parts[2]) { throw "Bad extracted file: $name" }
        if ($name -ne 'Uninstall.exe' -and (Get-FileHash -LiteralPath (Join-Path (Join-Path $repo 'dist\app') $name)).Hash -ine $parts[2]) { throw "Extract does not match app payload: $name" }
    }
    $second = Start-Process -FilePath $setup -ArgumentList @('/extract',('"{0}"' -f $extract)) -WindowStyle Hidden -Wait -PassThru
    if ($second.ExitCode -eq 0) { throw 'Extraction allowed a non-empty destination.' }
    Write-Output 'PASS actual silent extraction and non-empty destination refusal; all nine hashes verified.'
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $harness = Join-Path $work 'InstallerTests.exe'
    & $csc /nologo /target:exe /platform:x64 /optimize+ /debug- /r:System.dll /r:System.Core.dll "/out:$harness" (Join-Path $PSScriptRoot 'InstallerCore.cs') (Join-Path $PSScriptRoot 'InstallerTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Compiling isolated installer checks failed.' }
    & $harness $setup (Join-Path $work 'Fixture')
    if ($LASTEXITCODE -ne 0) { throw 'Isolated installer checks failed.' }
} finally {
    if ($KeepFixture) { Write-Output "Verification files: $work" }
    else {
        $resolved = [IO.Path]::GetFullPath($work)
        if ((Split-Path -Parent $resolved) -ine $base -or !(Split-Path -Leaf $resolved).StartsWith('BestClient-Setup-Verify-', [StringComparison]::Ordinal)) { throw 'Refusing unexpected verification cleanup path.' }
        $linked = @(Get-ChildItem -LiteralPath $resolved -Recurse -Force -ErrorAction Stop | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 })
        if ($linked.Count) { throw "Verification fixture contains links and was retained: $resolved" }
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
