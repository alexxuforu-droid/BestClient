# BestClient

**A native Windows companion for Roblox.** Spend less time searching for servers and more time playing.

[**Download BestClient for Windows**](https://github.com/alexxuforu-droid/BestClient/releases/latest)

- **Smart Hop:** one-click public-server switching, ping/player filters, history, automatic timers and squad coordination.
- **Dynamic Island:** six native styles, fluid edge-aware motion, live activity controls and replay status.
- **Built-in tools:** replay capture/export, audio controls, game discovery and performance diagnostics.

## New in 8.7

- The island shows a hop in progress and the elapsed wait. Minimize on hop is on by default and can be changed in Settings. Switching games automatically keeps your current tab.
- Balanced ranks servers using reported ping plus 3 points per player, capped at 60 extra points. Unknown pings sort last. Auto hop uses this ranking. Quiet, Busy and Shuffle remain manual choices.
- Friends → Playing now loads an on-demand snapshot. Check seats looks at up to 100 public listings. A missing match leaves capacity unknown. Refresh after a minute to join through Roblox Player.
- Sessions → Hunt & timers → Compare shows play time, visits, visits per minute and outcomes. Session history starts with this version and retains 60 active sessions.
- Sessions → Performance → Laptop mode offers Off, On battery and Always. It reduces motion and limits artwork caching while keeping active tools available.

## Profile tools

- Set a minimum lobby size for each game. Choose Any, 2+, 5+, 10+ or 20+ players. Changing a conflicting minimum or maximum resets the opposite limit.
- Open History → Details to check the oldest dated visit, next scheduled clear, last recorded clear and exclusion count.
- Use Sessions → Performance → Preview ZIP to inspect a backup before restoring. BestClient saves a safety copy first.
- Upgrading from 8.6.0? The optional [guided updater](installer/README.md#guided-upgrade) can roll back a failed startup check.

## Why BestClient?

| Illustrative session | Manual Roblox | BestClient |
|---|---:|---:|
| Ordinary cold hop | 47s | ~32s |
| Searching for a good server | 75s | ~34s |
| High-friction search + 3 failed joins | 4m 33s | ~33s |

The difficult case models **up to 88% less elapsed time**, not a measured average. All cases include the same assumed 30s Roblox connection/loading time. BestClient checks fresh public capacity, applies player-count and reported-ping filters, avoids recorded servers, and aims to leave spare seats. It cannot guarantee admission or server uptime.

Compare **Axorin, Visor, RoPro, RoValra, RoGold, Hop Hub, RoSuite, server-hop-rs, Bloxstrap and Fishstrap** in the [detailed server-hop comparison and methodology](docs/COMPARISON.md).

## Install 8.7.1

Close earlier copies. Download [BestClient-8.7.1-x64.msi](https://github.com/alexxuforu-droid/BestClient/releases/download/v8.7.1/BestClient-8.7.1-x64.msi), open it and start BestClient from the Start menu. This unsigned per-user package installs in %LOCALAPPDATA%\BestClient Desktop. Windows may show an unknown publisher warning. See the [package and verification notes](installer/README.md) and [release hashes](SHA256SUMS.txt).

**Do not run the old BestClient-Setup.exe.** Microsoft Defender quarantined a copy from the old distribution. Its cause is unresolved. The new installer uses Windows Installer with no custom setup executable. Keep antivirus protection enabled.

Requires x64 Windows 10/11, .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) for Friends and Roblox Player. FFmpeg and FFprobe are optional for media. The MSI does not install these prerequisites or run the player.

[Clean installation and upgrade results](https://github.com/alexxuforu-droid/BestClient/actions/runs/51967776562) · [Proposed follow-ups](docs/NEXT.md)

## Upgrading from Hopline

On first standard launch, BestClient imports local history, exclusions, preferences, sessions, the island style and toolkit files. Your original folder stays intact. Existing destination preferences take priority. Cleared IDs stay excluded. Portable installations keep their separate Data folder. See [migration details](docs/UPGRADE.md).

**Sessions → Performance → History and backups** displays visible visits, total exclusions and migration status. Save a CSV for a readable activity report or a private ZIP for recovery. Never upload personal backups to a public issue.

Account sign-in uses Roblox's own web page. Local settings and recordings stay on your machine. Optional Squads use an encrypted ntfy.sh relay that receives connection metadata. Follow platform and game rules.

[Build and verify](installer/README.md) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Independent project, not affiliated with Roblox.
