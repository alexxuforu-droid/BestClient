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

**End-to-end hop estimates (illustrative, not measured):**

| Scenario | Manual Roblox | BestClient | Time saved |
|---|---:|---:|---:|
| Fast | 23s | ~16s | ~7s (32%) |
| Mid-range | 47s | ~32s | ~15s (32%) |
| Slow | 82s | ~54s | ~29s (35%) |

The model includes switching to Roblox, loading the experience page and server list, selecting a server, and launching/connecting/loading the game. Assumed manual preparation: 8/17/32s (mid-range example: 5s switch, 4s experience page, 6s server list, 2s select/Join); one-click Hop and fresh query: 0.75/1.8/3.5s; shared game load: 15/30/50s. At 30 mid-range hops, that is about **7.6 minutes saved**. A failed full-server attempt can add another retry cycle; fresh capacity checks reduce stale-list exposure, but cannot eliminate failures. If the stock Join button is already visible, savings may be smaller or negative. No live join-speed claim.

[Roblox](https://en.help.roblox.com/hc/en-us/articles/21416941036564-Recommendations-Search-and-Ranking-on-Roblox) already ranks public servers by factors including connection and fullness. [RoPro](https://ropro.io/) and [RoValra](https://www.rovalra.com/features/) offer server filters and quick joining; [Bloxstrap](https://github.com/BloxstrapLabs/Bloxstrap) and [Fishstrap](https://github.com/fishstrap/fishstrap) focus on launching and client enhancements. BestClient's focus is repeat hopping with live desktop controls and integrated capture. No verified head-to-head speed, ping or FPS benchmark is available.

**Verified:** 1,040 native/offline app checks, 10,042 deterministic capacity assertions and 52 installer checks passed. Fresh checks use at most 3 pages and an 8s budget. Roblox cannot reserve seats through these listings, so a server can still fill after checking.

## Install

Download `BestClient-Setup.exe` from Releases. Requires x64 Windows 10/11, .NET Framework 4.8, [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) and Roblox Player. FFmpeg/FFprobe are optional for media. Setup is per-user and unsigned; verify [SHA256SUMS.txt](SHA256SUMS.txt). No administrator access normally required.

Account sign-in uses Roblox's own web page. Local settings and recordings stay on your machine; optional Squads use an encrypted ntfy.sh relay that receives connection metadata. Follow platform/game rules.

Build on Windows with `./build.ps1`, then `./installer/build-setup.ps1` (see [installer](installer/README.md)). [Third-party notices](THIRD-PARTY-NOTICES.md).

Independent project, not affiliated with Roblox.
