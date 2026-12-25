# Build: Caffeine

Create a minimal Windows system-tray application using C# and .NET WinForms.

**Purpose:** Prevent Windows from entering sleep mode or turning off its display while a configurable target executable is running.

### Functionality

1. Monitor a configurable target process (e.g. `example.exe`) every 2 seconds.
2. When the process is detected:
   - Call Windows `SetThreadExecutionState()` with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`.
   - Change the tray icon to green.
3. When the process is no longer detected:
   - Call `SetThreadExecutionState(ES_CONTINUOUS)` to release the execution requirements.
   - Change the tray icon to red.
4. Ensure the native API is called consistently from the same dedicated thread, or use a WinForms timer so calls remain on the UI thread.
5. Reset execution state when the application exits.

### System tray UI

Use `System.Windows.Forms.NotifyIcon`.

- Green icon when active.
- Red icon when inactive.
- Tooltip displays current status.
- Right-click context menu:
  - Current status (non-clickable).
  - Configure target executable.
  - Launch at Windows startup (toggle).
  - Exit.

The target executable should be configurable through a simple file picker. Store its process name/path in a lightweight configuration file.

### Startup

Implement launch-at-login using the current user's HKCU Run registry key. No administrator privileges required.

### Technical requirements

- Target: Windows 10/11.
- Use native Windows P/Invoke for SetThreadExecutionState.
- No simulated mouse or keyboard input.
- No unnecessary dependencies or external services.
- No console window.
- Minimal memory and CPU usage.
- Handle missing processes and API failures gracefully.
- Release execution state on application shutdown.
- Publish as a self-contained, single-file Windows x64 executable.

### Design philosophy

Keep everything extremely lightweight and straightforward. No dashboard, no database, no logging framework, no unnecessary abstractions. This should be a tiny utility that quietly lives in the system tray.

## Refinements and decisions

These decisions fill in details the original brief left open. They keep the app small and testable without adding runtime dependencies.

- **Framework:** `net10.0-windows` (current LTS), WinForms, nullable reference types enabled, output type `WinExe` so no console window appears. No NuGet packages. Microsoft supports .NET 10 on Windows 11 and on Windows 10 LTSC/Enterprise editions; the self-contained publish needs no installed runtime.
- **Publish settings:** kept in a publish profile (`src/Caffeine/Properties/PublishProfiles/win-x64.pubxml`) so normal builds stay framework-dependent and the test project can reference the app. One command produces `publish\Caffeine.exe`: `dotnet publish src/Caffeine/Caffeine.csproj -c Release -p:PublishProfile=win-x64`.
- **Configuration location and format:** `%LOCALAPPDATA%\Caffeine\config.json` containing `{ "targetPath": "C:\\path\\example.exe" }`. The full path is stored for editing/display; the process name is derived from its file name. A missing, unreadable, or malformed file is treated as "no target configured" without interrupting startup. Saves create the directory if needed and write atomically (temp file then move).
- **Process matching:** the target counts as running when any process has the same image name as the configured file (file name without `.exe`, matched case-insensitively). The stored full path is not used for matching because opening another process's image path can fail for elevated or protected processes. Only file names appear in status text, so this limitation is visible.
- **State transitions:** a `System.Windows.Forms.Timer` ticks every 2 seconds on the UI thread. `SetThreadExecutionState` is called only when the logical state changes (target starts or stops), not on every tick. Calls therefore always happen on the same UI thread, and the idle application does no native calls.
- **API failure handling:** `SetThreadExecutionState` returning 0 counts as failure. A failed acquire leaves the app inactive, records an error for the tooltip/status, and retries on the next tick. A failed release keeps the active state so it is retried on the next tick. Errors clear when the call succeeds or the target is no longer running.
- **Shutdown:** stop the timer and release execution state on the UI thread when Exit is chosen, on `ApplicationExit` as a fallback, and in a `finally` block in `Main`. Releasing twice is harmless.
- **Icons:** both icons are drawn at runtime as small anti-aliased circles (green active, red inactive, dark outline for contrast), so there are no image resources or asset files. No em dash characters in any UI string.
- **Tooltip text:** always starts with `Caffeine:` and states Active/Inactive, the target file name, or the error. Text is truncated to fit NotifyIcon's 127 character limit.
- **Startup registration:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value name `Caffeine`, data is the quoted path of the running executable (`Environment.ProcessPath`). The menu checkbox is refreshed from the registry whenever the menu opens. Registry failures are shown in a message box and do not crash the app.
- **Single instance:** a user-scoped named mutex prevents two tray icons and competing state owners. A second launch shows a short "already running" message and exits.
- **Unconfigured state:** red icon, tooltip "Caffeine: Inactive - no target configured", and the timer does nothing until a target is chosen.
- **Tests:** a dependency-free console test project (`tests/Caffeine.Tests`) with a tiny assertion runner, run locally with `dotnet run` (never in CI). Tests cover configuration round-trip/corruption handling, process matching, controller transitions and failures, tooltip text limits, and startup-registration logic against a throwaway HKCU test key (never the real Run key).

## Planned structure

```
Caffeine.sln
README.md
PLAN.md
.gitignore
src/Caffeine/
  Caffeine.csproj
  app.manifest
  Properties/PublishProfiles/win-x64.pubxml   self-contained single-file publish settings
  Program.cs                  entry point, single instance, message loop
  TrayApplicationContext.cs   NotifyIcon, menu, timer wiring
  ActivityController.cs       transition state machine (testable)
  ExecutionState.cs           SetThreadExecutionState P/Invoke wrapper
  ProcessDetector.cs          process-name lookup
  AppConfig.cs                config model and path/name helpers
  ConfigStore.cs              JSON load/save
  StartupRegistration.cs      HKCU Run value
  TrayIcons.cs                runtime-drawn green/red icons
  TrayText.cs                 status/tooltip text
tests/Caffeine.Tests/
  Caffeine.Tests.csproj
  TestRunner.cs
  Program.cs
```

## Stages

- [x] Stage 1: Refine plan, scaffold app and test projects, add `.gitignore`.
- [x] Stage 2: Implement core logic (config, process detection, execution state wrapper, activity controller, startup registration, tray text).
- [x] Stage 3: Implement tray UI, runtime icons, entry point, single instance, shutdown cleanup.
- [x] Stage 4: Write and run the local test suite; fix failures.
- [x] Stage 5: Publish the self-contained single-file win-x64 executable and verify the artifact with a smoke launch.
- [x] Stage 6: Update README with usage/build instructions, run final checks, document completion.
- [x] Stage 7: Live-test the published executable on the desktop: tray menu, configuration dialog, icon states, transitions, startup toggle, single instance, exit, and cleanup.

## Progress log

### Stage 0: Plan review

- Reviewed the original plan. Added refinements above (configuration details, matching semantics, failure retry behavior, shutdown paths, single instance, local tests).
- Environment found to have .NET 10 runtimes but no .NET SDK and no C# compiler. SDK install permission requested before scaffolding/building.

### Stage 1: Scaffold

- Installed the .NET 10 SDK (10.0.405) user-locally under `%LOCALAPPDATA%\Microsoft\dotnet` with Microsoft's `dotnet-install.ps1`, after explicit permission. No admin rights or system-wide changes.
- Added `Caffeine.sln`, `src/Caffeine/Caffeine.csproj` (WinExe, `net10.0-windows`, WinForms, nullable, no packages), `src/Caffeine/app.manifest` (asInvoker, Windows 10/11 supported OS), and `.gitignore`.
- Added `tests/Caffeine.Tests/Caffeine.Tests.csproj`, a console test runner with zero NuGet dependencies.
- First build failed with NETSDK1151 (a framework-dependent test project cannot reference a self-contained executable). Fixed by moving RuntimeIdentifier/SelfContained/PublishSingleFile into a `win-x64` publish profile; normal builds are framework-dependent again.
- `dotnet build Caffeine.sln -c Release`: 0 warnings, 0 errors.

### Stage 2: Core logic

- `AppConfig`: stores `targetPath`; derives display file name and image name (without extension); handles null/blank/trailing-separator paths.
- `ConfigStore`: `%LOCALAPPDATA%\Caffeine\config.json`, camelCase JSON, tolerant reads, missing/malformed files become "no target", atomic save through a `.tmp` file.
- `ExecutionState`: `IExecutionState` plus `WindowsExecutionState` P/Invoke of `kernel32!SetThreadExecutionState`; acquire uses `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`, release uses `ES_CONTINUOUS`; return value 0 is failure. Verified the native call returns nonzero and releases correctly in this environment.
- `ActivityController`: native calls only on transitions; retries failed acquire and failed release on the next tick; exposes IsActive/Error; Reset releases on target change; Shutdown is final and idempotent.
- `ProcessDetector`: `Process.GetProcessesByName` with graceful handling of invalid names; disposing returned Process objects.
- `StartupRegistration`: HKCU Run value `Caffeine` with quoted current exe path; parameterizable key/value for isolated tests.
- `TrayText`: status and tooltip strings, errors take precedence, tooltip truncated to 127 characters without splitting a surrogate pair, no em dash.

### Stage 3: Tray UI and entry point

- `TrayApplicationContext`: NotifyIcon with runtime icon swap, disabled status menu item, Configure target executable dialog, checked Launch at Windows startup item (refreshed from the registry whenever the menu opens), Exit.
- 2 second `System.Windows.Forms.Timer`; process check and `SetThreadExecutionState` both run on the UI thread; an immediate check runs at startup.
- Configure dialog pre-selects the current target, saves atomically, releases the old state, and re-checks the new target immediately. Save/dialog failures show a message box and leave the old configuration in effect.
- `TrayIcons`: 16px (or system small icon size) anti-aliased green/red circles drawn at runtime; icon handles are cloned and destroyed properly.
- `Program`: single-instance mutex (`Local\Caffeine.SingleInstance`), PerMonitorV2 DPI via source-generated `ApplicationConfiguration.Initialize()`, no console window.
- Shutdown release happens on Exit, on `ApplicationExit`, and in `Dispose` (called by `Main` after the message loop ends).

### Stage 4: Tests

- Added 32 dependency-free tests in `tests/Caffeine.Tests`: activity controller transitions, retry/error/reset/shutdown behavior, config round-trip and malformed input, path/process-name derivation, process detection (including case-insensitive match), tray text limits and no em dash, startup registration against a throwaway HKCU key (never the real Run key).
- `dotnet run --project tests/Caffeine.Tests/Caffeine.Tests.csproj -c Release`: 32 passed, 0 failed. Tests run locally, not in CI.

### Stage 5: Publish and smoke verification

- `dotnet publish src/Caffeine/Caffeine.csproj -c Release -p:PublishProfile=win-x64` succeeded. Output folder `publish\` contains only `Caffeine.exe` (49,135,152 bytes, about 46.9 MiB); no loose DLLs or PDB.
- PE header check: machine `0x8664` (x64), subsystem 2 (Windows GUI, so no console window).
- Smoke launch of the published exe with no configuration: stayed alive for 4 seconds (two timer ticks), no visible window (MainWindowHandle 0), no config file created on disk, about 112 MB working set while self-contained WinForms was running. Posting WM_QUIT to the UI thread ended the process cleanly with exit code 0 and no stray process remained.
- Active-path smoke launch: created a temporary `%LOCALAPPDATA%\Caffeine\config.json` pointing at the running `explorer.exe`, launched the published exe, and confirmed it stayed alive past startup plus two timer ticks with no window (about 114 MB working set) and exited with code 0 on WM_QUIT. This exercised config load, process detection, the real `SetThreadExecutionState` acquire, and the green active UI path. The temporary config file and folder were removed afterward; neither existed before the test.
- SHA-256 of the published exe: `B23965CD5ADF4385113FCE6AE57C340FE7C86FFB7E06E2A8C40A13137445AC38`.
- Platform note checked against the .NET 10 supported OS list: .NET 10 is supported on Windows 11 and on Windows 10 LTSC/Enterprise editions.

### Stage 6: Documentation and final checks

- README rewritten with usage, the context menu, configuration location and format, build/test/publish commands, and notes/limits (file-name matching, what SetThreadExecutionState can and cannot do, single instance, .NET 10 platform support).
- Final `dotnet build Caffeine.sln -c Release`: 0 warnings, 0 errors.
- Final `dotnet run --project tests/Caffeine.Tests/Caffeine.Tests.csproj -c Release`: 32 passed, 0 failed.
- Checked source and test files for em dash characters: none. Checked for stray Caffeine processes: none.
- The .NET 10 SDK was installed only under `%LOCALAPPDATA%\Microsoft\dotnet` and was not added to PATH; use that `dotnet.exe` directly to rebuild (for example `& "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" build Caffeine.sln -c Release`).
- Nothing was committed (per AGENTS.md).

### Stage 7: Live test on this PC (2026-12-25)

- Tested the published `publish\Caffeine.exe` on the live Windows desktop. The CUA provider does not expose the taskbar, so the tray context menu was opened through the app's own NotifyIcon callback and its items were read and invoked with UI Automation. The Windows 11 hidden-icons flyout and icon colors were checked with small crops of the tray area (screenshots were temporary and deleted).
- Baseline captured and later restored: `%LOCALAPPDATA%\Caffeine` did not exist, the HKCU Run value `Caffeine` did not exist, and no Caffeine process was running.
- Launch with no configuration: the live context menu showed the disabled `Status: Inactive - no target configured` item, `Configure target executable...`, `Launch at Windows startup` (toggle Off), and `Exit`.
- Live configuration: started a private target `CaffeineTestTarget.exe` (a copy of `ping.exe` kept alive with a long loop, hidden, in the temp test folder). Choosing `Configure target executable...` opened the real file dialog titled "Choose the executable Caffeine should watch". Entering the target path and confirming Open saved `%LOCALAPPDATA%\Caffeine\config.json` with the full target path. Within one 2 second tick the menu changed to `Status: Active - CaffeineTestTarget.exe is running` and the tray flyout showed the icon as green.
- Target stop: stopping the target flipped the menu to `Status: Inactive - CaffeineTestTarget.exe is not running` and the flyout icon to red. Starting the target again returned the menu to Active.
- Startup toggle: Off -> click -> HKCU Run value became `"C:\path\to\repo\publish\Caffeine.exe"`; reopening the menu showed On; clicking again removed the value; reopening showed Off.
- Single instance: launching a second copy showed the message box "Caffeine is already running in the system tray."; clicking OK ended the second process and left the original running.
- Exit: choosing Exit in the live menu removed the tray icon and ended the process and its windows; the config file remained.
- Cleanup: removed the test config folder (it did not exist before the test), stopped the test target, and deleted the temp test directory (helper scripts, target copy, screenshots). Verified the HKCU Run value is absent, the config folder is absent, no Caffeine, test target, or helper processes remain, and the overflow flyout is closed.
- Not directly verified: `powercfg /requests` requires administrator elevation and was not run, so actual sleep and display timeout behavior was not measured over time. The Active state and green icon only occur after the real `SetThreadExecutionState` call returns nonzero.
