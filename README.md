# BestClient

**A native Windows companion for Roblox.** Spend less time searching for servers and more time playing.

[**Download BestClient for Windows**](https://github.com/alexxuforu-droid/BestClient/releases/latest)

- **Smart Hop:** one-click public-server switching, ping/player filters, history, automatic timers and squad coordination.
- **Dynamic Island:** six native styles, fluid edge-aware motion, live activity controls and replay status.
- **Built-in tools:** replay capture/export, audio controls, game discovery and performance diagnostics.

## Home and autoclicker changes in source

The current source opens on Servers with the horizontal 6.2 navigation. Select Home for the game carousel, recent games and shortcuts. Browse opens the other pages, including Eclipse, Beyond, Friends and client setup. Ctrl+K switches to universal search. Ctrl+L restores game and server ID entry. Game cards request the selected game's Roblox thumbnail, then its icon if needed. Unknown artwork leaves a neutral placeholder. **Console → Home downloads** controls automatic Home requests. The published 11.0.0 MSI and its screenshots predate these changes.

Open **Tools → Autoclicker** to check your saved bindings. The defaults are F9 to start or stop and F8 to capture a replacement point. Existing profiles keep their shortcuts. Hover over the target in Roblox Player and press Start once to capture and run. To change the point, stop first and use Capture. The preset applies repeating left clicks every 250 ms and an additional middle click every five seconds. Press F7 for emergency stop, or use the displayed Ctrl+Alt+S fallback if F7 is busy.

Background keeps the captured position while you switch windows. Keep Roblox unminimized. Focused requires the pointer to remain over the target in the foreground game and stops on focus loss. Both modes send Windows messages to the verified Roblox window only. A queued count does not confirm gameplay actions. Some experiences ignore these messages.

## New in 11.0 · Eclipse

![Eclipse Home on a Windows test machine](docs/eclipse11.png)

In the 11.0.0 MSI, open **Eclipse** in the sidebar. In the classic layout, select **Browse → Eclipse tools**. Fly through your library in **Star map**, investigate mechanics and game passes in **Game DNA**, or line up two takes of a run in **Cinema**. **Console** controls background activity, optional cover downloads and fullscreen startup.

The desktop stays native. Community features use a separate, optional private gateway. Some features rely on your own media, manual reports or third-party services. The [40-feature guide](docs/ECLIPSE.md) explains what runs locally, what needs a group and what the current version cannot do.

## Introduced in 10.5 · Beyond

![Beyond in a Windows test VM](docs/beyond105.png)

Open **Beyond** from Browse or the older sidebar for game channels, group planning, OCR, benchmark reports, a 3D room, transfers and creator tools. Right-click a supported game tile to follow its channel or attach a local MP4 preview.

[10.5 feature guide and limitations](docs/BEYOND.md) · [Data extension SDK](sdk/README.md) · [Private sync gateway](community/README.md)

Private sharing needs a server and invite. Gameplay still uses Roblox Player. Watch Together opens a separate browser call. End sharing there when finished.

## Introduced in 10.0

![BestClient Home on a Windows VM with test games](docs/home10.png)

Pick a game from Home, press **Ctrl+K** to search across the client, or keep several pages open with **Ctrl+T**. Use **Shift+Tab** during a detected Roblox session for quick actions. F11 opens Big Picture.

[Explore the 40 features and their limits](docs/CLIENT.md) · [Host an optional private Space](community/README.md)

The native Windows client uses the official Roblox Player for gameplay. Web profiles have separate sign-ins, but joining always uses Player's active account. The screenshot uses sample data and offline artwork.

## Introduced in 9.5

Open **Sessions → Orbit**. The [Orbit guide](docs/ORBIT.md) covers all 40 additions and their limits.

| Page | Start here |
|---|---|
| Workspace | Detach dashboard panels, save game profiles, pair a phone and move encrypted profiles between PCs. |
| Travel | Set a preferred lobby size, try two fresh server lists at once or schedule a multi-game route. |
| Together | Organize friends, compare shared likes, draw a plan or transfer party control. |
| Workshop | Build a custom panel, track upgrades, compare trades, mark a map and keep a game wiki. |
| Director | Save editing projects, mix tracks, suggest cuts, generate local subtitles and export vertical clips. |
| System | Benchmark encoders, review Windows errors and turn off optional modules. |

**Before pairing a phone**, use a trusted isolated network. Link uses unencrypted local HTTP. The separate browser voice tool requires a private exchange of connection details. Close the voice tab to end audio independently of BestClient.

## Introduced in 9.0

Open **Sessions → Playbook** or choose **Plan next hop** on the server dashboard. [Find all 40 features](docs/NEXT.md).

- Compare three lobbies, adjust the ping and population balance, repair a restrictive search or plan for group seats.
- Match games to your time budget, look up a past session, coordinate a ready check and share picks.
- Test your mic, trim by waveform, mask a private area or export a smaller copy. Media processing requires FFmpeg and FFprobe.
- Press Ctrl+Alt+U to mute Roblox when the shortcut is available. Set quiet hours, protect a HUD area and try temporary settings.

## Introduced in 8.7

- The island shows a hop in progress and the elapsed wait. Minimize on hop is on by default and can be changed in Settings. Switching games automatically keeps your current tab.
- Balanced ranks servers using reported ping plus 3 points per player, capped at 60 extra points. Unknown pings sort last. Auto hop uses this ranking. Quiet, Busy and Shuffle remain manual choices.
- Friends → Playing now loads an on-demand snapshot. Check seats looks at up to 100 public listings. A missing match leaves capacity unknown. Refresh after a minute to join through Roblox Player.
- Sessions → Hunt & timers → Compare shows play time, visits, visits per minute and outcomes. Session history starts with this version and retains 60 active sessions.
- Sessions → Performance → Laptop mode offers Off, On battery and Always. It reduces motion and limits artwork caching while keeping active tools available.

## Profile tools

- Set a minimum lobby size for each game. Choose Any, 2+, 5+, 10+ or 20+ players. Changing a conflicting minimum or maximum resets the opposite limit.
- Open History → Details to check the oldest dated visit, next scheduled clear, last recorded clear and exclusion count.
- Use Sessions → Performance → Preview ZIP to inspect a backup before restoring. BestClient saves a safety copy first.
- Upgrading from 10.5.0? The optional [guided updater](installer/README.md#guided-upgrade) can roll back a failed startup check.

## Why BestClient?

| Illustrative session | Manual Roblox | BestClient |
|---|---:|---:|
| Ordinary cold hop | 47s | ~32s |
| Searching for a good server | 75s | ~34s |
| High-friction search + 3 failed joins | 4m 33s | ~33s |

The difficult case models **up to 88% less elapsed time**, not a measured average. All cases include the same assumed 30s Roblox connection/loading time. BestClient checks fresh public capacity, applies player-count and reported-ping filters, avoids recorded servers, and aims to leave spare seats. It cannot guarantee admission or server uptime.

Compare **Axorin, Visor, RoPro, RoValra, RoGold, Hop Hub, RoSuite, server-hop-rs, Bloxstrap and Fishstrap** in the [detailed server-hop comparison and methodology](docs/COMPARISON.md).

## Install 11.0.0

Close earlier copies. Download [BestClient-11.0.0-x64.msi](https://github.com/alexxuforu-droid/BestClient/releases/download/v11.0.0/BestClient-11.0.0-x64.msi), open it and start BestClient from the Start menu. This unsigned per-user package installs in %LOCALAPPDATA%\BestClient Desktop. Windows may show an unknown publisher warning. See the [package and verification notes](installer/README.md) and [release hashes](SHA256SUMS.txt).

**Do not run the old BestClient-Setup.exe.** Microsoft Defender quarantined a copy from the old distribution. Its cause is unresolved. The new installer uses Windows Installer with no custom setup executable. Keep antivirus protection enabled.

Requires x64 Windows 10/11, .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) for Friends and Roblox Player. FFmpeg and FFprobe are optional for media. The MSI does not install these prerequisites or run the player.

[Clean installation and upgrade results](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057028389) · [9.5 feature guide](docs/ORBIT.md) · [9.0 feature guide](docs/NEXT.md)

## Upgrading from Hopline

On first standard launch, BestClient imports local history, exclusions, preferences, sessions, the island style and toolkit files. Your original folder stays intact. Existing destination preferences take priority. Cleared IDs stay excluded. Portable installations keep their separate Data folder. See [migration details](docs/UPGRADE.md).

**Sessions → Performance → History and backups** displays visible visits, total exclusions and migration status. Save a CSV for a readable activity report or a private ZIP for recovery. Never upload personal backups to a public issue.

Account sign-in uses Roblox's own web page. Local settings and recordings stay on your machine. Optional Squads use an encrypted ntfy.sh relay that receives connection metadata. Follow platform and game rules.

[Build and verify](installer/README.md) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Independent project, not affiliated with Roblox.
