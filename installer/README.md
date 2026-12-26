# Windows installer

Version 8.6.0 installs eight files in %LOCALAPPDATA%\BestClient Desktop, registers a Start menu shortcut and writes per-user installer component records. It has no custom actions, services, automatic launch, elevated helper or network downloader. Uninstall through Windows Installed apps. The separate profile and recordings remain in place. The MSI does not execute or remove the former EXE installer.

## Verify the published MSI

In PowerShell, from the download directory, run the following command and compare against [SHA256SUMS.txt](../SHA256SUMS.txt).

    Get-FileHash .\BestClient-8.6.0-x64.msi -Algorithm SHA256

The other hashes describe the installed application files. A matching hash checks file integrity. The package is unsigned.

Microsoft Defender quarantined the earlier EXE setup as Trojan:Win32/Bearfoos.B!ml. The earlier detection remains unresolved. Do not restore or run that file. Defender with intelligence 1.467.168.0 reported no threats in the 8.5.2 MSI and application folder during the release check. Scans are point-in-time observations.

## Guided upgrade

Close BestClient 8.5.2. The optional [Update-Safely.ps1](https://github.com/alexxuforu-droid/BestClient/releases/download/v8.6.0/Update-Safely.ps1) is for the original installed 8.5.2 build only. Review it before running. Its SHA-256 is 85C79BE6AC690D8B525CCBBC4C3BAABC294E2E35E8B3F26EC4D88E4F641FD6BA. If your PowerShell policy permits, run it from its folder with the following command.

    .\Update-Safely.ps1

The script caches both official MSIs under %LOCALAPPDATA%\BestClient\Packages and checks pinned hashes before installation. It launches an isolated WPF rendering check. If that fails or times out after 45 seconds, it attempts to restore the previous package and verifies the old executable. Keep both packages for repair. The check cannot detect later gameplay, login or profile issues. Opening the MSI directly gives standard Windows Installer transaction rollback only.

At startup the installed app can request Windows Installer repair for missing WebView2 bridge DLLs. Keep the source MSI available. For a missing executable or unavailable source, use the matching MSI to repair or reinstall.

## Build from source

Use Windows x64, Windows SDK 10 or 11, .NET Framework 4.8 and PowerShell. The packaging script obtains the official WiX 3.14.1 binaries on the build machine and verifies the archive SHA-256 before extraction. To use a local toolset, supply an absolute directory with -WixPath.

    .\build.ps1
    .\tests\verify.ps1
    .\installer\Build-Msi.ps1
    .\installer\Verify-Msi.ps1

The last step inspects MSI tables and performs administrative extraction in a fresh temporary directory. It compares all eight payloads with the app output. It does not install the application. WiX may report ICE91 for the intentionally per-user files. The locally built MSI and EXE have new build identifiers, so their hashes can differ from release artifacts.

For a signed build, supply -PublisherThumbprint to Build-Msi.ps1 with a verified code-signing certificate in the current user's personal store and Windows SDK SignTool installed. The build signs and timestamps both executable and MSI, then verifies signatures. Generate fresh release checksums and update the guided updater pins after signing. The published 8.6.0 build is unsigned. The verification step rejected the unsigned executable during negative testing.

## Installed application tests

The [8.6.0 lifecycle run](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894018265) repeated the checks below on fresh Windows Server 2025 machines. It added missing WebView2Loader.dll repair with a hash comparison, an 8.5.2 upgrade, a simulated failed check after a real WPF render, automatic rollback and a successful retry. The tests use synthetic profiles.

The [two-account test](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894763205/job/160444235093) used two non-admin Windows accounts. Windows Server blocked MSI installation for both with error 1625. The test recorded warnings and separately ran the published application's migration code on distinct sample profiles. Both retained their own data. A Windows CurrentUser DPAPI sample was readable by the owner and rejected for the other account. This leaves non-admin install, removal, shortcut visibility and actual Roblox sign-in unverified.

### Idle measurements

Each pair ran on the same VM with a synthetic profile. Measurement started eight seconds after detecting the WPF window and lasted 20 seconds. CPU is process time divided by wall time, expressed as a percentage of one core. Memory values are end-of-sample snapshots of BestClient alone.

| Run | Build | CPU | Working set | Private bytes |
|---|---|---:|---:|---:|
| [1](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894018265) | 8.5.2 | 0.078% | 107.5 MiB | 97.2 MiB |
| 1 | 8.6.0 | 0.391% | 105.6 MiB | 95.6 MiB |
| [2](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894210650/job/160442446724) | 8.5.2 | 0.234% | 107.8 MiB | 97.0 MiB |
| 2 | 8.6.0 | 0.312% | 107.0 MiB | 96.8 MiB |
| [Final](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894763205) | 8.5.2 | 0.156% | 106.6 MiB | 96.3 MiB |
| Final | 8.6.0 | 0.312% | 106.7 MiB | 96.8 MiB |

CPU was slightly higher in these short samples. This test excludes WebView2 child processes, gameplay, replay encoding and active hopping. Use longer desktop traces to establish sustained usage.

### Earlier release

The [8.5.2 verification run](https://github.com/alexxuforu-droid/BestClient/actions/runs/51892870647) exercised the published MSI on two disposable Windows Server 2025 machines. One started with a synthetic Hopline profile, the other with 8.5.1 already installed and launched. Each VM installed 8.5.2, opened the desktop app, saved additional data, removed the app, reinstalled it, reopened it and uninstalled it again.

All profile files matched byte for byte immediately after removal and reinstallation. The tests compared the settings, visit records, outcomes, exclusion registry, island style, toolkit, sessions and import marker after reopening. They checked 31 original visits, one additional visit and 166 hidden exclusions. The suite also checked installed file hashes, the Start menu shortcut, product registration and clean application exit.

Run the Windows installer lifecycle workflow manually from GitHub Actions. Only run this script on a fresh hosted machine. Each job uses quiet MSI installation and an automated WPF launch and close. These tests do not cover the interactive setup UI, a standard non-admin desktop account, Windows 10/11, live Roblox sessions, WebView2 sign-in or live recording.
