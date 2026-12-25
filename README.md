# BestClient

**A native Windows companion for Roblox.** Spend less time searching for servers and more time playing.

[**Download BestClient for Windows**](https://github.com/alexxuforu-droid/BestClient/releases/latest)

- **Smart Hop:** one-click public-server switching, ping/player filters, history, automatic timers and squad coordination.
- **Dynamic Island:** six native styles, fluid edge-aware motion, live activity controls and replay status.
- **Built-in tools:** replay capture/export, audio controls, game discovery and performance diagnostics.

## Why BestClient?

| Illustrative session | Manual Roblox | BestClient |
|---|---:|---:|
| Ordinary cold hop | 47s | ~32s |
| Searching for a good server | 75s | ~34s |
| High-friction search + 3 failed joins | 4m 33s | ~33s |

The difficult case models **up to 88% less elapsed time**, not a measured average. All cases include the same assumed 30s Roblox connection/loading time. BestClient checks fresh public capacity, applies player-count and reported-ping filters, avoids recorded servers, and aims to leave spare seats. It cannot guarantee admission or server uptime.

Compare **Axorin, Visor, RoPro, RoValra, RoGold, Hop Hub, RoSuite, server-hop-rs, Bloxstrap and Fishstrap** in the [detailed server-hop comparison and methodology](docs/COMPARISON.md).

**Verified:** 1,040 native/offline app checks, 10,042 deterministic capacity assertions and 52 installer checks passed. No live head-to-head speed, ping or FPS benchmark has been performed.

## Install

Download `BestClient-Setup.exe` from Releases. Requires x64 Windows 10/11, .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and Roblox Player. FFmpeg/FFprobe are optional for media. Setup is per-user and unsigned; verify [SHA256SUMS.txt](SHA256SUMS.txt). No administrator access normally required.

Account sign-in uses Roblox's own web page. Local settings and recordings stay on your machine; optional Squads use an encrypted ntfy.sh relay that receives connection metadata. Follow platform/game rules.

Build on Windows with `./build.ps1`, then `./installer/build-setup.ps1` (see [installer](installer/README.md)). [Third-party notices](THIRD-PARTY-NOTICES.md).

Independent project, not affiliated with Roblox.
