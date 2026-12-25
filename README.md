# BestClient

**A native Windows companion for Roblox.** Spend less time searching for servers and more time playing.

[**Download BestClient for Windows**](https://github.com/alexxuforu-droid/BestClient/releases/latest)

- **Smart Hop:** one-click public-server switching, ping/player filters, history, automatic timers and squad coordination.
- **Dynamic Island:** six native styles, fluid edge-aware motion, live activity controls and replay status.
- **Built-in tools:** replay capture/export, audio controls, game discovery and performance diagnostics.

## How it compares

| Workflow | BestClient | Baseline |
|---|---|---|
| Manual public server switch | 1 action with a selected game | 3 actions in an illustrative app-switch → Servers → Join workflow (**67% fewer actions**) |
| Timed hopping | 0 manual actions per hop after setup | Manual navigation each time |
| Capacity checks | Fresh listing, up to 300 results, extra open seat when feasible | Previous BestClient timed cache could be 60s old; current local observation limit is 5s (**92% lower age cap**) |

**Estimated hop time:** in an illustrative scenario with identical 10s Roblox loading, 4s manual navigation versus 0.4s to press Hop plus 0.35s for one fresh API page gives **14s vs 10.75s (~23% less total time)**. These are explicitly modeled assumptions, not measured live join times; network conditions, server availability and retries can change the outcome.

[Roblox](https://en.help.roblox.com/hc/en-us/articles/21416941036564-Recommendations-Search-and-Ranking-on-Roblox) already ranks public servers by factors including connection and fullness. [RoPro](https://ropro.io/) and [RoValra](https://www.rovalra.com/features/) offer server filters and quick joining; [Bloxstrap](https://github.com/BloxstrapLabs/Bloxstrap) and [Fishstrap](https://github.com/fishstrap/fishstrap) focus on launching and client enhancements. BestClient's focus is repeat hopping with live desktop controls and integrated capture. No verified head-to-head speed, ping or FPS benchmark is available.

**Verified:** 1,040 native/offline app checks, 10,042 deterministic capacity assertions and 52 installer checks passed. Fresh checks use at most 3 pages and an 8s budget. Roblox cannot reserve seats through these listings, so a server can still fill after checking.

## Install

Download `BestClient-Setup.exe` from Releases. Requires x64 Windows 10/11, .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and Roblox Player. FFmpeg/FFprobe are optional for media. Setup is per-user and unsigned; verify [SHA256SUMS.txt](SHA256SUMS.txt). No administrator access normally required.

Account sign-in uses Roblox's own web page. Local settings and recordings stay on your machine; optional Squads use an encrypted ntfy.sh relay that receives connection metadata. Follow platform/game rules.

Build on Windows with `./build.ps1`, then `./installer/build-setup.ps1` (see [installer](installer/README.md)). [Third-party notices](THIRD-PARTY-NOTICES.md).

Independent project, not affiliated with Roblox.
