# BestClient Setup

`BestClient-Setup.exe` is the native Windows x64, per-user installer. It includes the application, WebView2 SDK libraries, applicable license notices and a small native uninstaller. Installation works offline, requires no administrator privileges, and does not launch BestClient automatically.

## Build

From the repository root, build the application first, then the installer:

```powershell
.\build.ps1
.\installer\build-setup.ps1
```

The installer build uses the Windows .NET Framework x64 compiler and the exact eight-file `dist\app` payload. It writes `BestClient-Setup.exe` at the repository root and prints its SHA-256 hash. Browser-backed app features require the Microsoft Edge WebView2 Runtime on the target Windows installation; setup does not download prerequisites.

## Install and remove

Double-click the setup executable and choose **Install**. BestClient is installed in `%LOCALAPPDATA%\Programs\BestClient`. Start menu shortcuts are created automatically; the desktop shortcut and startup launch are optional and off by default. Updates preserve the previous choices unless changed. If the installed app is running, close it before retrying setup.

Remove BestClient from **Settings > Apps > Installed apps**, or choose **Uninstall BestClient** in the Start menu. This removes the managed program files and owned shortcuts, not personal data. The profile at `%LOCALAPPDATA%\BestClient\Profile`, older installations, and unrelated files are preserved.

This build is unsigned. Verify the setup hash from its trusted distribution source before running it.

## Unattended use

- `BestClient-Setup.exe /quiet` installs without an interactive window.
- Add `/desktop`, `/no-desktop`, `/startup` or `/no-startup` to explicitly choose optional shortcuts.
- `Uninstall.exe /quiet` removes the installed program via its temporary uninstall helper; personal data is preserved.
- `BestClient-Setup.exe /extract "C:\path\to\empty-folder"` only extracts the verified embedded files. Its parent folder must exist. It creates no shortcuts or uninstall registration and does not launch the app.

All installs validate the embedded package file sizes and SHA-256 hashes before replacing program files.
