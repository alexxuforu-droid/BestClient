# Windows installer

Version 8.5.2 installs eight files in %LOCALAPPDATA%\BestClient Desktop, registers a Start menu shortcut and writes per-user installer component records. It has no custom actions, services, automatic launch, elevated helper or network downloader. Uninstall through Windows Installed apps. The separate profile and recordings remain in place. The MSI does not execute or remove the former EXE installer.

## Verify the published MSI

In PowerShell, from the download directory, run the following command and compare against [SHA256SUMS.txt](../SHA256SUMS.txt).

    Get-FileHash .\BestClient-8.5.2-x64.msi -Algorithm SHA256

The other hashes describe the installed application files. A matching hash checks file integrity. The package is unsigned.

Microsoft Defender quarantined the earlier EXE setup as Trojan:Win32/Bearfoos.B!ml. The earlier detection remains unresolved. Do not restore or run that file. Defender with intelligence 1.467.168.0 reported no threats in the 8.5.2 MSI and application folder during the release check. Scans are point-in-time observations.

## Build from source

Use Windows x64, Windows SDK 10 or 11, .NET Framework 4.8 and PowerShell. The packaging script obtains the official WiX 3.14.1 binaries on the build machine and verifies the archive SHA-256 before extraction. To use a local toolset, supply an absolute directory with -WixPath.

    .\build.ps1
    .\tests\verify.ps1
    .\installer\Build-Msi.ps1
    .\installer\Verify-Msi.ps1

The last step inspects MSI tables and performs administrative extraction in a fresh temporary directory. It compares all eight payloads with the app output. It does not install the application. WiX may report ICE91 for the intentionally per-user files. The locally built MSI and EXE have new build identifiers, so their hashes can differ from release artifacts.

## Installed application tests

The [8.5.2 verification run](https://github.com/alexxuforu-droid/BestClient/actions/runs/51892870647) exercised the published MSI on two disposable Windows Server 2025 machines. One started with a synthetic Hopline profile, the other with 8.5.1 already installed and launched. Each VM installed 8.5.2, opened the desktop app, saved additional data, removed the app, reinstalled it, reopened it and uninstalled it again.

All profile files matched byte for byte immediately after removal and reinstallation. The tests compared the settings, visit records, outcomes, exclusion registry, island style, toolkit, sessions and import marker after reopening. They checked 31 original visits, one additional visit and 166 hidden exclusions. The suite also checked installed file hashes, the Start menu shortcut, product registration and clean application exit.

Run the Windows installer lifecycle workflow manually from GitHub Actions. Only run this script on a fresh hosted machine. Each job uses quiet MSI installation and an automated WPF launch and close. These tests do not cover the interactive setup UI, a standard non-admin desktop account, Windows 10/11, live Roblox sessions, WebView2 sign-in or live recording.
