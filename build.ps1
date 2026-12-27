[CmdletBinding()]
param([string]$OutputPath)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputPath)) { $OutputPath = Join-Path $root 'dist\app' }
$out = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory($out) | Out-Null
if (-not [Environment]::Is64BitOperatingSystem) { throw 'BestClient requires 64-bit Windows.' }
$fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $csc -PathType Leaf)) { throw 'Install the .NET Framework 4.8 build tools (x64).' }
$kits = $null
try { $kits = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots' -Name KitsRoot10 -ErrorAction Stop).KitsRoot10 } catch {}
if ([string]::IsNullOrWhiteSpace($kits)) {
    $pf86 = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFilesX86)
    $kits = Join-Path $pf86 'Windows Kits\10'
}
$metadataRoot = Join-Path $kits 'UnionMetadata'
if (!(Test-Path -LiteralPath $metadataRoot -PathType Container)) { throw 'Install the Windows 10 or Windows 11 SDK.' }
$metadata = Get-ChildItem -LiteralPath $metadataRoot -Filter 'Windows.winmd' -File -Recurse |
    Sort-Object Length -Descending | Select-Object -First 1
if ($null -eq $metadata) { throw 'The Windows SDK is missing Windows.winmd.' }
$sourceNames = @(
    'ReplayControl.cs',
    'Motion.cs',
    'Dials.cs',
    'Planet.cs',
    'OrbitUI.cs',
    'Mixer.cs',
    'WindowsAudio.cs',
    'Core.cs',
    'ProfileUpgrade.cs',
    'Recovery.cs',
    'Startup.cs',
    'PlayInsights.cs',
    'Playbook9.cs',
    'Shell10.cs',
    'Home10.cs',
    'Exchange10.cs',
    'Collection10.cs',
    'Spaces10.cs',
    'Desktop10.cs',
    'World10.cs',
    'Beyond105.cs',
    'Lens105.cs',
    'Pulse105.cs',
    'Gather105.cs',
    'Bridge105.cs',
    'Eclipse11.cs',
    'Atlas11.cs',
    'Scout11.cs',
    'Network11.cs',
    'Lab11.cs',
    'Progress11.cs',
    'Theater11.cs',
    'Console11.cs',
    'Studio105.cs',
    'Orbit95.cs',
    'Bench95.cs',
    'Travel95.cs',
    'Link95.cs',
    'Party95.cs',
    'Film95.cs',
    'System95.cs',

    'Discover9.cs',
    'Group9.cs',
    'Desktop9.cs',
    'Studio9.cs',
    'FriendsLive.cs',
    'Window.cs',
    'Hub.cs',
    'Discovery.cs',
    'Picks.cs',
    'Social.cs',
    'Connections.cs',
    'Extras.cs',
    'Sessions.cs',
    'Lab.cs',
    'Capture85.cs',
    'Media85.cs',
    'Party85.cs',
    'Budget.cs',
    'Radar.cs',
    'RoomSync.cs',
    'Video.cs',
    'Island.cs',
    'IslandHull.cs',
    'IslandInstruments.cs',
    'IslandStyles.cs',
    'StyleOrbital.cs',
    'StylePorcelain.cs',
    'StylePrism.cs',
    'MechanicalCase.cs',
    'MechanicalModels.cs',
    'FluidStyle.cs',
    'FluidMotion.cs',
    'FluidEdgePlacement.cs',
    'Atmosphere.cs',
    'Companion.cs',
    'Direct.cs',
    'Views.cs',
    'Deck.cs',
    'Tools.cs',
    'Auto.cs',
    'Retry.cs',
    'MouseTools.cs',
    'ToolViews.cs',
    'Replay.cs'
)
$source = @($sourceNames | ForEach-Object {
    $p = Join-Path (Join-Path $root 'src') $_
    if (!(Test-Path -LiteralPath $p -PathType Leaf)) { throw "Required source file not found: $_" }
    $p
})
$resource = Join-Path ([IO.Path]::GetTempPath()) ('BestClient-' + [Guid]::NewGuid().ToString('N') + '.resources')
$openStreams = New-Object 'System.Collections.Generic.List[System.IO.Stream]'
$writer = $null
try {
    $writer = New-Object System.Resources.ResourceWriter($resource)
    foreach ($font in @('SpaceGrotesk-Bold.ttf','Sora400.ttf','Sora700.ttf')) {
        $fs = [IO.File]::OpenRead((Join-Path (Join-Path $root 'assets\fonts') $font))
        $openStreams.Add($fs)
        $writer.AddResource($font.ToLowerInvariant(),$fs)
    }
    $licenseStream = [IO.File]::OpenRead((Join-Path $root 'licenses\Sora-license.txt'))
    $openStreams.Add($licenseStream)
    $writer.AddResource('sora-license.txt',$licenseStream)
    $writer.Generate()
    $writer.Close()
    $writer = $null
    $refs = @(
        (Join-Path $fx 'System.Runtime.WindowsRuntime.dll'),
        (Join-Path $fx 'System.Runtime.dll'),
        (Join-Path $fx 'System.Runtime.InteropServices.WindowsRuntime.dll'),
        (Join-Path $fx 'System.Security.dll'),
        (Join-Path $fx 'WPF\PresentationFramework.dll'),
        (Join-Path $fx 'WPF\PresentationCore.dll'),
        (Join-Path $fx 'WPF\WindowsBase.dll'),
        (Join-Path $fx 'System.Xaml.dll'),
        (Join-Path $fx 'System.Net.Http.dll'),
        (Join-Path $fx 'System.Web.Extensions.dll'),
        (Join-Path $fx 'WPF\WindowsFormsIntegration.dll'),
        (Join-Path $root 'vendor\WebView2\Microsoft.Web.WebView2.Core.dll'),
        (Join-Path $root 'vendor\WebView2\Microsoft.Web.WebView2.Wpf.dll'),
        $metadata.FullName
    )
    $icon = Join-Path $root 'assets\BestClient.ico'
    $cscArgs = @(
        '/nologo','/target:winexe','/platform:x64','/optimize+','/debug-',
        "/out:$(Join-Path $out 'BestClient.exe')",
        "/win32icon:$icon",
        "/resource:$resource,BestClient.g.resources",
        "/resource:$(Join-Path $root 'licenses\OFL.txt'),OFL.txt",
        "/resource:$icon,BestClient.ico",
        "/resource:$(Join-Path $root 'assets\fonts\Sora400.ttf'),Sora400.ttf",
        "/resource:$(Join-Path $root 'assets\fonts\Sora700.ttf'),Sora700.ttf",
        "/resource:$(Join-Path $root 'assets\Echo.png'),Echo.png",
        "/resource:$(Join-Path $root 'assets\Orbit.png'),Orbit.png",
        '/r:System.IO.Compression.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:Microsoft.VisualBasic.dll'
    )
    foreach($reference in $refs) {
        if (!(Test-Path -LiteralPath $reference -PathType Leaf)) { throw "Required Windows build reference not found: $([IO.Path]::GetFileName($reference))" }
        $cscArgs += "/r:$reference"
    }
    $cscArgs += $source
    & $csc @cscArgs
    if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed.' }
    foreach($n in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll'){
        Copy-Item -LiteralPath (Join-Path (Join-Path $root 'vendor\WebView2') $n) -Destination $out -Force
    }
    foreach($n in 'OFL.txt','Sora-license.txt','WebView2-license.txt','WebView2-NOTICE.txt'){
        Copy-Item -LiteralPath (Join-Path (Join-Path $root 'licenses') $n) -Destination $out -Force
    }
    Write-Host ('Built: ' + (Join-Path $out 'BestClient.exe'))
} finally {
    if($null -ne $writer){$writer.Dispose()}
    foreach($fs in $openStreams){$fs.Dispose()}
    if(Test-Path -LiteralPath $resource -PathType Leaf){[IO.File]::Delete($resource)}
}