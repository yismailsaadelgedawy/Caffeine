# Caffeine

A tiny Windows system-tray utility that keeps your PC awake while a chosen executable is running. When the target is running, Caffeine asks Windows to stay awake and keep the display on. When the target stops, Caffeine releases the request.

## How it works

- Checks for the configured executable every 2 seconds.
- While it is running: calls [`SetThreadExecutionState`](https://learn.microsoft.com/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate) with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` and shows a green tray icon.
- When it stops: calls `SetThreadExecutionState(ES_CONTINUOUS)` and shows a red tray icon.
- A WinForms timer makes the calls on the UI thread, so the thread execution state is always owned by the same thread.
- No power-plan changes, no administrator rights, no external services, no third-party packages.

## Usage

1. Run `Caffeine.exe`. It appears in the notification area (the overflow menu on Windows 11) with a red icon until a target is configured.
2. Right-click the icon:
   - **Status** shows whether Caffeine is active and which executable it is watching. It is not clickable.
   - **Configure target executable...** opens a simple file picker. Caffeine stores the full path and matches running processes by file name.
   - **Launch at Windows startup** toggles a value in the current user's `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key. No administrator rights are needed.
   - **Exit** releases the sleep request and closes Caffeine.
3. Hover the icon to see the same status in the tooltip.

Green icon: Caffeine is actively preventing sleep and display timeout. Red icon: inactive (target not running, no target configured, or a recent Windows API call failed; the tooltip says which). A failed call is retried every 2 seconds.

The configuration lives at `%LOCALAPPDATA%\Caffeine\config.json`:

```json
{
  "targetPath": "C:\\Program Files\\Example\\example.exe"
}
```

The folder is created the first time you pick a target. A missing or malformed file is treated as "no target configured" and does not interrupt startup.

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

Tests cover the activity state machine (including native-call failures, retries, reset, and shutdown), config loading and saving, process detection, tray text, and startup registration (against a throwaway registry key, never the real Run key).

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
