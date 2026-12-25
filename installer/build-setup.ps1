[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $repo 'dist\app'
$icon = Join-Path $repo 'assets\BestClient.ico'
$manifest = Join-Path $PSScriptRoot 'Setup.manifest'
$work = Join-Path ([IO.Path]::GetTempPath()) ('BestClient-Setup-Build-'+[guid]::NewGuid().ToString('N'))
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc -PathType Leaf)) { throw 'The Windows .NET Framework x64 compiler is required.' }
$appNames = @('BestClient.exe','WebView2Loader.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','OFL.txt','Sora-license.txt','WebView2-license.txt','WebView2-NOTICE.txt')
$actual = @(Get-ChildItem -LiteralPath $dist -Force)
if ($actual.Count -ne $appNames.Count -or @($actual | Where-Object { $_.PSIsContainer -or $_.Name -cnotin $appNames }).Count) {
    throw 'dist/app must contain exactly the public BestClient program payload. Build the application first.'
}
foreach ($name in $appNames) {
    if (!(Test-Path -LiteralPath (Join-Path $dist $name) -PathType Leaf)) { throw "Missing $name" }
}
if (Test-Path -LiteralPath $work) { throw 'Temporary setup build folder already exists.' }
New-Item -ItemType Directory -Path $work | Out-Null
try {
$core = Join-Path $PSScriptRoot 'InstallerCore.cs'
$program = Join-Path $PSScriptRoot 'SetupProgram.cs'
$uninstall = Join-Path $work 'Uninstall.exe'
$common = @('/nologo','/target:winexe','/platform:x64','/optimize+','/debug-','/r:System.dll','/r:System.Core.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',"/win32manifest:$manifest","/win32icon:$icon","/resource:$icon,BestClient.Setup.Icon")
& $csc @common /define:UNINSTALLER "/out:$uninstall" $core $program
if ($LASTEXITCODE -ne 0) { throw 'Compiling BestClient Uninstall failed.' }
$payload = @($appNames | ForEach-Object { Join-Path $dist $_ }) + @($uninstall)
$list = @('BestClient installation v1','8.5.0.0')
$resources = @()
foreach ($file in $payload) {
    $item = Get-Item -LiteralPath $file
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Refusing linked payload file: $($item.Name)" }
    $sha = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    $list += "$($item.Name)`t$($item.Length)`t$sha"
    $resources += "/resource:$file,BestClient.Payload.$($item.Name)"
}
$inventory = Join-Path $work 'PayloadManifest.txt'
[IO.File]::WriteAllLines($inventory,[string[]]$list,(New-Object Text.UTF8Encoding($false)))
$resources += "/resource:$inventory,BestClient.Payload.Manifest"
$candidate = Join-Path $work 'BestClient-Setup.exe'
& $csc @common @resources /define:INSTALLER "/out:$candidate" $core $program
if ($LASTEXITCODE -ne 0) { throw 'Compiling BestClient Setup failed.' }
$setup = Join-Path $repo 'BestClient-Setup.exe'
Copy-Item -LiteralPath $candidate -Destination $setup -Force
Write-Output ("BestClient-Setup.exe: {0} bytes" -f (Get-Item -LiteralPath $setup).Length)
Write-Output ("SHA256: "+(Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash)
} finally {
    # This uniquely named folder was created by this invocation. Remove only
    # the three known build files; never recursively delete a user folder.
    foreach ($name in @('Uninstall.exe','PayloadManifest.txt','BestClient-Setup.exe')) {
        $file = Join-Path $work $name
        if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file -Force }
    }
    if ((Test-Path -LiteralPath $work -PathType Container) -and @(Get-ChildItem -LiteralPath $work -Force).Count -eq 0) { Remove-Item -LiteralPath $work }
}

