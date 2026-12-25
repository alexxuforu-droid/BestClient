# BestClient

BestClient is an independent native Windows companion for Roblox. It brings public server discovery, session controls, server history, audio controls, replay and input tools together in one desktop app. The live Island can display active timers, replay status and other activities while you play.

### Install

1. Open `BestClient-Setup.exe` from the distribution.
2. Install for the current Windows user. The installer creates a Start menu shortcut; desktop and startup shortcuts are optional.
3. Start BestClient from the Start menu.

The setup and application are unsigned. Obtain them from a source you trust and verify the included release against [SHA256SUMS.txt](SHA256SUMS.txt) before running them. No administrator access is normally required for the per-user app installation.

### Requirements

- 64-bit Windows 11, or a supported, fully updated 64-bit Windows 10 release.
- [.NET Framework 4.8 or later](https://dotnet.microsoft.com/download/dotnet-framework).
- [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) for embedded account and browser panels. Install the official runtime if it is missing. The runtime itself is not packaged with BestClient.
- Roblox Player for in-game session and capture features.
- Optional: [FFmpeg and FFprobe](https://ffmpeg.org/download.html) for replay recording and media export. Install both together in a local directory on PATH (or use the standard WinGet installation). BestClient does not download FFmpeg.

Availability of Roblox services, graphics capture, audio and encoding depends on the system and installed dependencies.

### Get started

Use the server discovery and session tools to find public servers and manage your activity. The Island can be opened by hovering or clicking and pinned when needed. Right-click it to open Studio, then choose an Island style: Machined, Orbital Glass, Porcelain, Prism Fold, Complication, or Fluid. Fluid can attach to the available work-area edge and expand inward. Drag it away or use Recenter to restore its floating position.

Use **Hop** to request the next eligible public server without opening the Island's additional controls. When a game is selected and no other server request is running, Hop is also available from the main window. The public listing is checked again before an ordinary hop. When a server can accommodate an extra seat, ordinary hops require that headroom in addition to the joining player or squad. Joining a previously listed public server also requires a fresh check for that exact server; another server is never substituted for an explicit selection.

A public listing is only a snapshot: BestClient cannot reserve seats or prevent other players from filling a server after verification. If a listing is unavailable, public-server joining pauses rather than guessing that a candidate has room. Explicit join links and private or squad server IDs are separate: their capacity may be unverified, as indicated by the app.

Roblox account sign-in takes place through Roblox's own web pages in the embedded WebView2 browser. The application does not ask you to paste an account cookie or password. Follow Roblox and game-specific rules when using input tools; capture only content you are permitted to record.

### Data and privacy

No account, profile, history, browser session, replay clip, capture, or local settings are included in this repository or the setup.

- BestClient creates its local profile on first use at `%LOCALAPPDATA%\BestClient\Profile`. Settings, history, local session state and the embedded browser profile stay there. This is a fresh profile; previous BestClient profiles are not imported automatically. Local Roblox session logs are read separately as described below.
- The app reads local Roblox Player logs to recognize sessions and uses public Roblox service endpoints to display and join servers. Exported media is saved in the user's Videos folder under `BestClient`. Desktop server shortcuts are created only when requested.
- Creating or joining a Squad connects to `ntfy.sh`. Room payloads are encrypted; the relay still sees connection metadata and timing, and possession of a room code grants room access. Share codes only with the intended participants.
- WebView2 and Roblox are separate services with their own terms and privacy practices.

Uninstalling BestClient removes the installed program and its shortcuts, not your personal profile or exported clips. For portable use, create a file named `portable.flag` beside the executable; the app then stores its profile in a local `Data` directory. Do not share that directory or any personal profile.

### Build from source

Build on x64 Windows with .NET Framework 4.8 tools and a Windows 10/11 SDK containing `Windows.winmd`. Open a terminal in this repository and run:

```powershell
.\build.ps1
```

This compiles the native WPF application and stages its runtime files and license notices under `dist\app\`. The build locates the installed framework and SDK automatically. No dependencies are downloaded by the build. To choose another output directory, pass `-OutputPath`.

To rebuild the installer, first build the application, then run the installer build script in `installer\` (see its README). The setup generated from the application is placed at the repository root.

### Third-party components

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and the original terms in `licenses/`. The third-party notices do not grant rights to the BestClient application source itself; the app's own license is separate from the bundled component licenses.

BestClient is not affiliated with or endorsed by Roblox, Microsoft, or other platform and service providers.