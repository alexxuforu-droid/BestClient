# BestClient

**A native Windows companion for Roblox.** Find suitable public servers, manage game sessions, record clips and access desktop tools without leaving your game.

[**Download BestClient for Windows**](https://github.com/alexxuforu-droid/BestClient/releases/latest)

![BestClient Home on a Windows test machine with sample games](docs/home10.png)

## Install

1. Install Roblox Player, .NET Framework 4.8 and [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) if they are missing.
2. Download the Windows x64 MSI from the [latest releases page](https://github.com/alexxuforu-droid/BestClient/releases/latest). Compare its SHA-256 with the checksum listed for that release.
3. Close any running BestClient window, open the MSI, then start BestClient from the Windows Start menu.

BestClient requires 64-bit Windows 10 or 11. The installer is unsigned and Windows may show an unknown publisher warning. See the [installation and verification notes](installer/README.md) for details. Keep antivirus protection enabled. The retired `BestClient-Setup.exe` was flagged by Microsoft Defender; that detection remains unresolved. Do not run or restore it.

[FFmpeg and FFprobe](https://ffmpeg.org/) are optional dependencies for media processing.

## Getting started

- **Home:** Choose a Roblox game or use the search bar. Press Ctrl+K to search, Ctrl+T to open another tab, or F11 for fullscreen Big Picture mode.
- **Servers:** Filter public lobbies by population and reported ping. Select a server to join through Roblox Player. BestClient checks available capacity and keeps a local history to avoid repeat visits.
- **Dynamic Island:** A floating desktop control for quick actions, live hop and replay status. Choose from six styles and customize its position.
- **Recordings:** Capture gameplay clips, review recordings and export media.
- **Sessions:** View play time, server visits, timers, bookmarks and group planning tools. Laptop mode reduces optional motion and artwork caching.
- **Settings:** Customize shortcuts and preferences. Use History → Details to review visits and exclusions, and Sessions → Performance → Preview ZIP to inspect or restore backups.

## Explore the tools

| Area | What it does |
|---|---|
| [Eclipse](docs/ECLIPSE.md) | 3D game library map, gameplay previews, game comparison, practice drills, a journal and Cinema for comparing local recordings. |
| [Beyond](docs/BEYOND.md) | Game channels, group planning, image-to-text recognition (OCR), performance reports, shared rooms and creator tools. |
| [Desktop and overlay](docs/CLIENT.md) | Search, tabs, web profiles, fullscreen mode and the in-game quick-action overlay (Shift+Tab). |
| [Orbit](docs/ORBIT.md) | Per-game workspaces, routes, friend groups, editing projects and performance diagnostics. |
| [Playbook](docs/NEXT.md) | Lobby previews, group seat planning, discovery, session history and media editing. |

![Eclipse game library on a Windows test machine](docs/eclipse11.png)

## Server-hop comparison

| Illustrative session | Manual Roblox | BestClient |
|---|---:|---:|
| Ordinary cold hop | 47s | ~32s |
| Searching for a good server | 75s | ~34s |
| High-friction search + 3 failed joins | 4m 33s | ~33s |

The difficult case models **up to 88% less elapsed time**, not a measured average. All cases assume the same 30s Roblox connection/loading time. BestClient checks fresh public capacity, applies player-count and reported-ping filters, avoids recorded servers and aims to leave spare seats. It cannot guarantee admission or server uptime.

Compare **Axorin, Visor, RoPro, RoValra, RoGold, Hop Hub, RoSuite, server-hop-rs, Bloxstrap and Fishstrap** in the [detailed server-hop comparison and methodology](docs/COMPARISON.md).

## Accounts, privacy and optional features

Gameplay uses the official Roblox Player and its active account. Web profiles have separate sign-ins through Roblox's own web page. Local settings and recordings remain on your machine. Some features require your own media or manual reports.

Optional squad coordination uses an encrypted ntfy.sh relay that receives connection metadata. Community features require a separate [private sync gateway](community/README.md) and an invite; they do not depend on an existing community. Phone pairing uses unencrypted local HTTP, so only pair on a trusted isolated network. Watch Together opens a separate browser call; end sharing and calls there when finished.

Follow [Roblox's rules for third-party tools](https://devforum.roblox.com/t/a-reminder-about-third-party-apps-launchers-and-extensions/5027773/1) and the rules of the games you play. Do not use gameplay automation.

## Development and verification

[Build and verify](installer/README.md) · [Data extension SDK](sdk/README.md) · [Third-party notices](THIRD-PARTY-NOTICES.md)

[Windows installation and upgrade tests](https://github.com/alexxuforu-droid/BestClient/actions/runs/52057028389) use synthetic profiles and simulated gameplay. See the linked feature guides for requirements and limitations.

Independent project, not affiliated with Roblox.
