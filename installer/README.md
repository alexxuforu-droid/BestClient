# Windows installer

Version 11.0.0 installs eight files in %LOCALAPPDATA%\BestClient Desktop, registers a Start menu shortcut and writes per-user installer component records. It has no custom actions, services, automatic launch, elevated helper or network downloader. Uninstall through Windows Installed apps. The separate profile and recordings remain in place. The MSI does not execute or remove the former EXE installer.

## Verify the published MSI

In PowerShell, from the download directory, run the following command and compare against [SHA256SUMS.txt](../SHA256SUMS.txt).

    Get-FileHash .\BestClient-11.0.0-x64.msi -Algorithm SHA256

The other hashes describe the installed application files. A matching hash checks file integrity. The package is unsigned.

Microsoft Defender quarantined the earlier EXE setup as Trojan:Win32/Bearfoos.B!ml. The earlier detection remains unresolved. Do not restore or run that file. Defender with intelligence 1.467.168.0 reported no threats in the 8.5.2 MSI and application folder during the release check. Scans are point-in-time observations.

## Guided upgrade

Close BestClient 10.5.0. The optional [Update-Safely.ps1](https://github.com/alexxuforu-droid/BestClient/releases/download/v11.0.0/Update-Safely.ps1) is for the original installed 10.5.0 build only. Review it before running. Its SHA-256 is FFC168766F04C06F9E51E54CF0543DF618EDC42E9B75D45DDB1F7B8950B96B9B. If your PowerShell policy permits, run it from its folder with the following command.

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

For a signed build, supply -PublisherThumbprint to Build-Msi.ps1 with a verified code-signing certificate in the current user's personal store and Windows SDK SignTool installed. The build signs and timestamps both executable and MSI, then verifies signatures. Generate fresh release checksums and update the guided updater pins after signing. The published 11.0.0 build is unsigned.

## Release checks for 11.0

Two independent Windows Server runs used the public package and verified the SHA-256 digest. See [run A](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057028389) and [run B](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057039700). Both passed clean install, upgrade from 10.5, forced rollback, uninstall, reinstall and profile comparisons. The test data includes 32 visible records and 166 hidden IDs. Windows policy 1625 blocked the separate standard-user installations. Those paths remain unverified.

An external observer measured the installed app for 30 seconds in each state after warmup. Memory is the main process in MiB. CPU is the percentage of one core. Each pair is A / B.

| Version and state | Mean working set | Highest sample | CPU | Final private memory |
|---|---:|---:|---:|---:|
| 10.5 Home | 117.6 / 117.7 | 117.7 / 117.8 | 0.104% / 0.104% | 83.8 / 83.8 |
| 11.0 Home | 112.9 / 106.9 | 113.0 / 107.0 | 0.104% / 0.104% | 88.2 / 78.8 |
| 10.5 minimized | 9.83 / 9.74 | 11.14 / 10.43 | 0.052% / 0.000% | 83.85 / 83.46 |
| 11.0 minimized | 8.57 / 8.75 | 9.74 / 9.87 | 0.000% / 0.000% | 86.59 / 78.87 |

The two installed app samples met the targets of 120 MiB and 0.2% on Home and 50 MiB and 0.1% minimized. Windows trims the working set once on idle minimize. Private memory can remain much higher. A zero CPU reading means no measured CPU time in that interval.

The separate focus harness runs the UI and observer together. It measured 0.362% / 0.052% CPU on Home and 0.000% / 0.000% minimized. The [source harness](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057049466) measured 0.362% and 0.311%. These exceed some targets. The installed focus tests found zero unexpected activations in 742 / 734 observations and detected intentional activations. Roblox was simulated. Measurements exclude active gameplay, full video processing, child processes and hardware frame rate.

[Gateway and Pocket browser tests](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057198533) ran separately. Microsoft Defender reported no threats when scanning the 11.0 MSI and application directory during packaging. The MSI remains unsigned.

## Release checks for 10.5

[Installer run 1](https://github.com/alexxuforu-droid/BestClient/actions/runs/52051277292) · [Installer run 2](https://github.com/alexxuforu-droid/BestClient/actions/runs/52051286894) · [Desktop tests](https://github.com/alexxuforu-droid/BestClient/actions/runs/52051296781) · [Gateway and SDK tests](https://github.com/alexxuforu-droid/BestClient/actions/runs/52051458410)

Two independent sets of disposable Windows Server runners exercised installation, upgrade from 10.0, intentional startup failure and rollback, repair, removal and reinstall. Synthetic data included 32 visible visits, 166 hidden IDs, a second profile, Lens inventory, editorial settings and a custom navigation order. Profile files matched byte for byte after uninstall and reinstall. Standard user profile protection passed. MSI installation under standard accounts was blocked by Windows policy 1625.

Two installed focus checks detected no BestClient activation or foreground change across 1,478 samples during simulated hopping. Both detected a deliberate activation. The source checks exercised page layout, input rejection, widget and loading game cleanup, OCR text parsing, frame-time calculations, peer video, reactions and push-to-talk with synthetic media. Gateway checks ran in a local Windows VM over HTTP loopback. The server requires separate deployment for remote use.

Microsoft Defender reported no threats in the MSI or application folder at scan time. All eight extracted files matched the build. The unsigned installer has no custom actions or services.

### Resource measurements

A separate PowerShell observer sampled each installed desktop process once per second for 30 seconds in each state after warm-up. CPU is expressed relative to one core. Each VM tested both releases.

| Release and state | VM 1 mean / peak MiB | VM 2 mean / peak MiB | CPU VM 1 / VM 2 | Final private MiB VM 1 / VM 2 |
|---|---:|---:|---:|---:|
| 10.0 Home | 117.9 / 118.0 | 119.1 / 119.5 | 0.156% / 0.104% | 84.2 / 86.1 |
| 10.5 Home | 119.3 / 119.4 | 119.0 / 119.1 | 0.000% / 0.000% | 85.8 / 85.3 |
| 10.0 minimized | 115.33 / 115.37 | 116.82 / 116.86 | 0.104% / 0.000% | 84.11 / 86.05 |
| 10.5 minimized | 9.66 / 10.18 | 9.77 / 10.30 | 0.000% / 0.052% | 85.70 / 85.23 |

Both installed comparisons met the 125 MiB Home, 75 MiB minimized and 0.3% idle CPU targets. Zero indicates no measurable CPU increment in that short window. Idle minimization releases cached content and requests a one-time Windows working set trim. Private memory stays around 85 MiB. Restoring can incur page faults.

Separate tests sampled from inside a WPF focus harness, where the sampler runs in the measured process. Those installed assembly tests recorded Home CPU at 0.207% and 0.415%, with 0.103% and 0.311% minimized. The source harness recorded 0.259% and 0.207%. CPU can exceed the target. These measurements exclude active gameplay, streaming, browser children, recording, OCR, controller input and playback.

The tests use a stand-in player and synthetic media. They did not validate live Roblox accounts, multiplayer joins, physical devices, Windows caption support, remote translation, a deployed developer feed, production sync hosting or all combinations of tools. See the [feature guide](https://github.com/alexxuforu-droid/BestClient/blob/main/docs/BEYOND.md) for per-feature limitations.

## Release checks for 10.0

[Installed run 1](https://github.com/alexxuforu-droid/BestClient/actions/runs/52031299149) · [Installed run 2](https://github.com/alexxuforu-droid/BestClient/actions/runs/52031308977) · [Source checks](https://github.com/alexxuforu-droid/BestClient/actions/runs/52031319139)

The disposable Windows runners used synthetic profiles and a stand-in player. Clean install, upgrade from 9.5.0, forced startup failure and rollback, DLL repair, uninstall and reinstall passed. Profile files matched byte for byte immediately after removal and reinstallation. Reopening retained 32 visible visits, 166 hidden IDs, the secondary profile, an outfit, budget, accessibility options and earlier settings. The account protection tests passed. Windows Server policy 1625 blocked installation as a standard user.

The installed focus checks observed no app activation or foreground change across 1,492 samples during simulated hops. Both positive controls detected deliberate activation. Additional checks covered 25 page layouts, overlay dismissal, controller timer shutdown, malformed OBJ and budget inputs, profile and tab switching, private room permissions and moderation.

| Version | Mean idle working set | Peak sample | Mean idle CPU, one core | Mean final private bytes |
|---|---:|---:|---:|---:|
| 9.5.0 | 112.9 MiB | 113.6 MiB | 0.234% | 100.9 MiB |
| 10.0.0 | 117.4 MiB | 117.9 MiB | 0.260% | 84.3 MiB |

Each upgrade VM sampled the old and new desktop process once per second for 30 seconds after warm-up. These short runs exclude gameplay, capture, signed-in browsing, controller hardware, physical audio devices and live multiplayer. Microsoft Defender reported no threats in the MSI or app directory at scan time. The eight extracted files matched the build. The installer is unsigned.

## Release checks for 9.5

The published MSI was checked on fresh GitHub-hosted Windows VMs in [run 1](https://github.com/alexxuforu-droid/BestClient/actions/runs/52007882943) and [run 2](https://github.com/alexxuforu-droid/BestClient/actions/runs/52007896130). The [source checks](https://github.com/alexxuforu-droid/BestClient/actions/runs/52007909071) also exercise an independent QR encoder and a direct voice connection between two Edge sessions with synthetic audio.

The eight files extracted from the installer matched the release build. Microsoft Defender reported no threats in the MSI or app directory at scan time. The installer remains unsigned.

- Installation, upgrade from 9.0.0, startup failure rollback and retry, missing DLL repair, uninstall and reinstall used synthetic profile data. The tests compare all profile files across removal and reinstall. They also verify visible history, hidden IDs, a route checkpoint, a tool panel and a wiki page after reopening.
- The separate account protection tests passed. Windows Server policy 1625 blocked MSI setup by both standard users, leaving non-admin installation unverified.
- Two installed runs each exercised a native island click plus three manual and three timed launches with a stand-in player. Neither test detected a focus change across 1,486 combined observations. Both detected deliberate activation afterward.
- Other checks include all six Orbit layouts, rejection of an invalid phone token, an altered Passport, a forged leadership claim, insufficient server capacity, route warnings, snooze and stay, synthetic MP4 audio mixing and a 720 × 1280 export. The editor tests use a supplied subtitle cue. Whisper inference and GPU hardware were outside the VM tests.

### Idle resources

Each pair ran on the same VM with a six-second warmup followed by 30 seconds of idle sampling. CPU uses one logical core as 100%. The memory peak is the highest once-per-second observation.

| Run | Version | Idle CPU | Mean working set | Highest sample | Final private memory |
|---|---|---:|---:|---:|---:|
| 1 | 9.0.0 | 0.104% | 112.2 MiB | 112.5 MiB | 101.1 MiB |
| 1 | 9.5.0 | 0.260% | 112.0 MiB | 112.5 MiB | 100.5 MiB |
| 2 | 9.0.0 | 0.416% | 113.1 MiB | 113.3 MiB | 100.1 MiB |
| 2 | 9.5.0 | 0.208% | 111.4 MiB | 111.9 MiB | 99.9 MiB |

The means for 9.5 were 111.7 MiB and 0.234% of a core. The first CPU sample exceeded the 0.25% goal. Variation between runs exceeds the mean difference between builds.

Use these as short idle samples. Active gameplay, authenticated friends, a real phone network, voice over the internet, physical microphone, GPU recording, multi-monitor positioning and actual server acceptance are unverified. See [specific limitations](../docs/ORBIT.md).

## Release checks for 9.0

[Run 1](https://github.com/alexxuforu-droid/BestClient/actions/runs/51971148868) and [run 2](https://github.com/alexxuforu-droid/BestClient/actions/runs/51971184876) used fresh GitHub-hosted Windows VMs and the published MSI. Each run checked clean setup, upgrade from 8.7.1, startup failure rollback and retry, missing DLL repair, removal and reinstall. Synthetic profile files matched byte for byte across reinstall. Standard-user MSI coverage remains unavailable under Windows Server policy 1625. The separate account isolation checks passed.

| Run | Version | Idle CPU, one core | Mean working set | Highest sample | Final private memory |
|---|---|---:|---:|---:|---:|
| 1 | 8.7.1 | 0.104% | 113.0 MiB | 113.3 MiB | 102.4 MiB |
| 1 | 9.0.0 | 0.104% | 113.0 MiB | 113.6 MiB | 101.9 MiB |
| 2 | 8.7.1 | 0.208% | 112.5 MiB | 112.6 MiB | 100.5 MiB |
| 2 | 9.0.0 | 0.260% | 111.7 MiB | 112.1 MiB | 100.1 MiB |

Each measurement uses a six-second warmup and 30 one-second working-set samples. The small differences do not establish a performance improvement. Active gameplay, replay encoding and signed-in browsing have different costs.

Each focus test exercised the island and three manual and three timed launches with a stand-in protocol handler. Across 1,482 foreground observations, BestClient never took focus. Both tests caught a deliberate activation. Additional checks rendered all six Playbook pages, exercised synthetic votes and used generated media to verify waveform extraction, a masked export, source preservation and an output size limit. See [feature guide and limits](../docs/NEXT.md).

The eight MSI payloads matched the build. Defender reported no threats in the 9.0.0 installer or app folder at scan time. The release is unsigned.

## Release checks for 8.7

The public MSI was compared against the repository hash. Its eight extracted files matched the build. Microsoft Defender reported no threats in this MSI or the app directory at scan time. The installer remains unsigned.

The lifecycle jobs exercised installation, upgrade from 8.6.0, rollback after an injected startup failure, missing DLL repair, uninstall and reinstall. History and settings were checked with synthetic data. Windows Server policy 1625 blocked installation by the two non-admin test users. Profile migration and Windows account protection were checked separately.

### Idle measurements

Each VM ran the previous release and 8.7.1 with the island enabled. These are averages from 30 seconds after warmup. RAM is the main process working set sampled once a second. CPU is expressed as a percentage of one core.

| Upgrade job | 8.6.0 RAM | 8.7.1 RAM | 8.6.0 CPU | 8.7.1 CPU |
|---|---:|---:|---:|---:|
| [1](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967776562/job/160675446448) | 112.4 MiB | 111.3 MiB | 0.052% | 0.312% |
| [2](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967827915/job/160675611913) | 112.3 MiB | 112.2 MiB | 0.415% | 0.208% |

Across both samples, 8.7.1 averaged 111.75 MiB and 0.260% of one core. Memory stayed close to 8.6.0 and CPU varied between runs. This excludes live gameplay, WebView2 child processes and recording.

#### 8.7.0 prerelease baseline

Each row compares both versions on one Windows Server 2025 runner, with the island enabled. After an eight-second warmup, the test measured CPU time for 30 seconds and sampled the main process working set once per second. Values exclude browser child processes, gameplay and encoding.

| Upgrade job | 8.6 mean RAM | 8.7 mean RAM | 8.6 CPU, one core | 8.7 CPU, one core |
|---|---:|---:|---:|---:|
| [1](https://github.com/alexxuforu-droid/BestClient/actions/runs/51966978011/job/160672902326) | 112.3 MiB | 111.6 MiB | 0.311% | 0.104% |
| [2](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967099200/job/160673285331) | 112.4 MiB | 111.5 MiB | 0.156% | 0.156% |
| [3](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967194957/job/160673586156) | 112.3 MiB | 111.2 MiB | 0.208% | 0.259% |

### Focus checks

The [initial focus test](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967194957/job/160673585758) registered a disposable test player on a clean VM, then exercised the installed WPF code in a test process. Three manual and three timed launch calls sent the expected IDs. Windows added a trailing slash to the protocol argument, which the fixture permits. The app stayed minimized through simulated confirmations. Two observers detected a deliberate foreground change after 688 checks without an unexpected activation.

The [stronger 8.7.0 test](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967402791/job/160674237553) clicked the island with native mouse input while another process owned the foreground. That test reproduced the focus loss. Version 8.7.1 sets WS_EX_NOACTIVATE for normal island use and reserves keyboard focus for explicit Ctrl+Alt+I navigation.

The packaged fix passed two independent Windows Server 2025 runs. In each, a separate process owned the foreground. An actual mouse click on the visible Hop button used a synthetic listing. The WPF harness then called the installed launch method six times with three manual and three timed parameters. A disposable URI handler received each expected place and server ID. Confirmation was simulated. Both the Windows event hook and WPF activation listeners detected the intentional control activation afterward.

| Installer test | Foreground samples | Unexpected changes | Six handoffs | CPU, one core | Peak sampled RAM |
|---|---:|---:|---:|---:|---:|
| [1](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967776562/job/160675446640) | 728 | 0 | 10.4 s | 3.748% | 121.3 MiB |
| [2](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967827915/job/160675611571) | 753 | 0 | 10.4 s | 3.142% | 121.7 MiB |

Burst measurements include the test harness and its foreground checks. These are deliberately compressed requests without the normal scheduler or live player loading time. They cannot establish how the actual Roblox process manages focus on a gaming PC.

## Earlier installed application tests

The [8.6.0 lifecycle run](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894018265) repeated the checks below on fresh Windows Server 2025 machines. It added missing WebView2Loader.dll repair with a hash comparison, an 8.5.2 upgrade, a simulated failed check after a real WPF render, automatic rollback and a successful retry. The tests use synthetic profiles.

The [two-account test](https://github.com/alexxuforu-droid/BestClient/actions/runs/51894763205/job/160444235093) used two non-admin Windows accounts. Windows Server blocked MSI installation for both with error 1625. The test recorded warnings and separately ran the published application's migration code on distinct sample profiles. Both retained their own data. A Windows CurrentUser DPAPI sample was readable by the owner and rejected for the other account. This leaves non-admin install, removal, shortcut visibility and actual Roblox sign-in unverified.

### Earlier 8.6 measurements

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
