# Caffeine

A tiny Windows system-tray utility that keeps your PC awake while a chosen executable is running. When the target is running, Caffeine asks Windows to stay awake and keep the display on. When the target stops, Caffeine releases the request.

## Download

Get the latest Windows x64 build from the [Releases page](https://github.com/yismailsaadelgedawy/Caffeine/releases/latest). Download `Caffeine.exe`; it is self-contained and needs no separate .NET runtime install. A `.sha256` checksum file is attached to each release.

## How it works

- Checks for the configured executable every 2 seconds.
- While it is running: calls [`SetThreadExecutionState`](https://learn.microsoft.com/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate) with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` and shows the active coffee-bean logo in the tray.
- When it stops: calls `SetThreadExecutionState(ES_CONTINUOUS)` and switches the tray icon to the inactive coffee-bean logo.
- A WinForms timer makes the calls on the UI thread, so the thread execution state is always owned by the same thread.
- No power-plan changes, no administrator rights, no external services, no third-party packages.

## Usage

1. Run `Caffeine.exe`. It appears in the notification area (the overflow menu on Windows 11) with the inactive coffee-bean icon until a target is configured.
2. Right-click the icon:
   - **Status** shows whether Caffeine is active and which executable it is watching. It is not clickable.
   - **Configure target executable...** opens a simple file picker. Caffeine stores the full path and matches running processes by file name.
   - **Launch at Windows startup** toggles a value in the current user's `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key. No administrator rights are needed.
   - **Exit** releases the sleep request and closes Caffeine.
3. Hover the icon to see the same status in the tooltip.

Active logo (glowing golden bean): Caffeine is actively preventing sleep and display timeout. Inactive logo (brown bean): inactive (target not running, no target configured, or a recent Windows API call failed; the tooltip says which). A failed call is retried every 2 seconds.

The configuration lives at `%LOCALAPPDATA%\Caffeine\config.json`:

```json
{
  "targetPath": "C:\\Program Files\\Example\\example.exe"
}
```

The folder is created the first time you pick a target. A missing or malformed file is treated as "no target configured" and does not interrupt startup.

## Icons

The source logos are [logo_active.svg](assets/logo_active.svg) and [logo_inactive.svg](assets/logo_inactive.svg). Each has a generated multi-size Windows icon next to it: [logo_active.ico](assets/logo_active.ico) and [logo_inactive.ico](assets/logo_inactive.ico), with 16, 20, 24, 32, 40, 48, 64, 96, 128, and 256 px frames.

The tray ICOs are rendered from the SVGs with a 1.5x center crop so the bean fills the small tray icon frames. The executable uses a separate [app.ico](assets/app.ico), generated from the inactive logo with a tighter 1.75x center crop so the bean fills more of the Explorer icon frame.

The active icon is embedded as the tray icon while a target is running. The inactive icon is embedded for the inactive tray state. `app.ico` is set as the `Caffeine.exe` application icon.

When `Caffeine.exe` is replaced in place while a File Explorer window is open, Windows can keep showing the previously cached icon in that window. Close and reopen the window (or refresh the shell icon cache) to see an updated icon.

## Build

Requires the .NET 10 SDK and Windows x64. Builds and tests run locally; there is no CI.

```powershell
dotnet build Caffeine.sln -c Release
```

## Test

The test project has no third-party dependencies and runs as a console app:

```powershell
dotnet run --project tests/Caffeine.Tests/Caffeine.Tests.csproj -c Release
```

Tests cover the activity state machine (including native-call failures, retries, reset, and shutdown), config loading and saving, process detection, tray text, icon loading, and startup registration (against a throwaway registry key, never the real Run key).

## Publish

```powershell
dotnet publish src/Caffeine/Caffeine.csproj -c Release -p:PublishProfile=win-x64
```

This produces a self-contained, single-file Windows x64 executable at `publish\Caffeine.exe` (about 47 MB). Copy that one file anywhere; no .NET runtime install is required. The publish settings live in [win-x64.pubxml](src/Caffeine/Properties/PublishProfiles/win-x64.pubxml).

## Notes and limits

- The target is matched by image name (the executable's file name without `.exe`, case-insensitive) among all running processes. The stored full path is not compared, so another process with the same file name also counts.
- `SetThreadExecutionState` affects sleep and display timeout for the current session while Caffeine is running. It does not change power plans and does not override explicit sleep requests such as closing the lid when your power settings say to sleep.
- Only one instance runs at a time. A second launch shows a short message and exits.
- Caffeine targets .NET 10, which Microsoft supports on Windows 11 and on Windows 10 LTSC/Enterprise editions. See the [.NET 10 supported OS list](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).

## License

MIT. See [LICENSE](LICENSE).
