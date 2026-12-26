# Windows installer

Version 8.5.1 installs eight files in %LOCALAPPDATA%\BestClient Desktop, registers a Start menu shortcut and writes per-user installer component records. It has no custom actions, services, automatic launch, elevated helper or network downloader. Uninstall through Windows Installed apps. The separate profile and recordings remain in place. The MSI does not execute or remove the former EXE installer.

## Verify the published MSI

In PowerShell, from the download directory, run the following command and compare against [SHA256SUMS.txt](../SHA256SUMS.txt).

    Get-FileHash .\BestClient-8.5.1-x64.msi -Algorithm SHA256

The other hashes describe the installed application files. A matching hash checks file integrity. The package is unsigned.

Microsoft Defender quarantined the earlier EXE setup as Trojan:Win32/Bearfoos.B!ml. The earlier detection remains unresolved. Do not restore or run that file. Defender with intelligence 1.467.168.0 reported no threats in the 8.5.1 MSI and application folder during the release check. Scans are point-in-time observations.

## Build from source

Use Windows x64, Windows SDK 10 or 11, .NET Framework 4.8 and PowerShell. The packaging script obtains the official WiX 3.14.1 binaries on the build machine and verifies the archive SHA-256 before extraction. To use a local toolset, supply an absolute directory with -WixPath.

    .\build.ps1
    .\tests\verify.ps1
    .\installer\Build-Msi.ps1
    .\installer\Verify-Msi.ps1

The last step inspects MSI tables and performs administrative extraction in a fresh temporary directory. It compares all eight payloads with the app output. It does not install the application. WiX may report ICE91 for the intentionally per-user files. The locally built MSI and EXE have new build identifiers, so their hashes can differ from release artifacts.

Application regression tests run against temporary synthetic profiles. The package checks do not exercise an interactive install, upgrade from an installed legacy product, or uninstall. No live performance comparisons were run for 8.5.1.
