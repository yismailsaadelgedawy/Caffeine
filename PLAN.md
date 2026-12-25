# Build: Caffeine

Create a minimal Windows system-tray application using C# and .NET WinForms.

**Purpose:** Prevent Windows from entering sleep mode or turning off its display while a configurable target executable is running.

### Functionality

1. Monitor a configurable target process (e.g. `example.exe`) every 2 seconds.
2. When the process is detected:
   - Call Windows `SetThreadExecutionState()` with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED`.
   - Change the tray icon to the active logo (`assets/logo_active.svg`).
3. When the process is no longer detected:
   - Call `SetThreadExecutionState(ES_CONTINUOUS)` to release the execution requirements.
   - Change the tray icon to the inactive logo (`assets/logo_inactive.svg`).
4. Ensure the native API is called consistently from the same dedicated thread, or use a WinForms timer so calls remain on the UI thread.
5. Reset execution state when the application exits.

### System tray UI

Use `System.Windows.Forms.NotifyIcon`.

- Active logo when active.
- Inactive logo when inactive.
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
- **Icons:** two SVG coffee-bean logos in `assets/` supply all iconography. Generated multi-size ICO files (16, 20, 24, 32, 40, 48, 64, 96, 128, 256 px) are checked in next to them: `logo_active.ico` for the active tray state, `logo_inactive.ico` for the inactive tray state, and `app.ico` for the executable icon. The tray ICOs are rendered from the SVGs with a 1.5x center crop. The executable uses `app.ico`, generated from the inactive logo with a tighter 1.75x center crop so the bean fills more of the Explorer icon frame. The active ICO is embedded as a resource; the inactive ICO is embedded and set as `ApplicationIcon`. Tray icons load the frame matching `SystemInformation.SmallIconSize`. No em dash characters in any UI string.
- **Tooltip text:** always starts with `Caffeine:` and states Active/Inactive, the target file name, or the error. Text is truncated to fit NotifyIcon's 127 character limit.
- **Startup registration:** `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, value name `Caffeine`, data is the quoted path of the running executable (`Environment.ProcessPath`). The menu checkbox is refreshed from the registry whenever the menu opens. Registry failures are shown in a message box and do not crash the app.
- **Single instance:** a user-scoped named mutex prevents two tray icons and competing state owners. A second launch shows a short "already running" message and exits.
- **Unconfigured state:** inactive logo, tooltip "Caffeine: Inactive - no target configured", and the timer does nothing until a target is chosen.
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
  TrayIcons.cs                loads embedded SVG-derived tray icons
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
- [x] Stage 8: Replace the drawn circle icons with the supplied SVG logos: move them into `assets/`, generate multi-size ICOs, embed the tray icons, set the exe icon, test, republish, and verify live.
- [x] Stage 9: Enlarge the artwork inside the icon frames with a 1.5x center crop for both tray states and the exe icon; regenerate ICOs, republish, and verify live.
- [x] Stage 10: Give the executable its own larger `app.ico` (inactive logo at a 1.75x center crop) while keeping the tray icons at 1.5x; republish and verify.
- [x] Stage 11: Diagnose the exe icon still looking small in Explorer Details view; confirm the new frame is correct and refresh the shell icon cache.
- [x] Stage 12: Add the MIT license, sanitize local-only test notes from the unpushed history, create the public GitHub repository, and publish the v1.0.0 release with the exe and checksum assets.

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

### Stage 8: SVG logo icons (2026-12-26)

- Moved the supplied `logo_active.svg` and `logo_inactive.svg` into a new root `assets/` folder alongside their generated ICOs.
- Rasterized both SVGs at 1024x1024 with Edge headless in an isolated profile and with a transparent background. Verified that gradients, masks, and the active glow were preserved with alpha transparency. (PyMuPDF was rejected because it rendered flat silhouettes only.)
- Generated `assets/logo_active.ico` (131,120 bytes) and `assets/logo_inactive.ico` (108,641 bytes). Each contains ten frames: 16, 20, 24, 32, 40, 48, 64, and 96 px as 32-bit DIB frames, plus 128 and 256 px as PNG frames. Downsampling was done in premultiplied alpha space.
- Replaced the runtime-drawn circle icons in `TrayIcons` with an embedded-resource loader (`LoadActiveIcon`, `LoadInactiveIcon`) that picks the frame matching `Math.Max(16, SystemInformation.SmallIconSize.Width)`.
- `Caffeine.csproj`: added embedded resources `Caffeine.Assets.logo_active.ico` and `Caffeine.Assets.logo_inactive.ico`, and set `<ApplicationIcon>..\..\assets\logo_inactive.ico</ApplicationIcon>` for `Caffeine.exe`.
- Added two `TrayIconsTests` tests (distinct active/inactive icon content and system small-icon size); test suite now 34 passed, 0 failed. Build: 0 warnings, 0 errors.
- Republished `publish\Caffeine.exe` (49,401,257 bytes, SHA-256 `67304C69C9F764A553823711666A8F97CDC2837127C5D9C08851968DACDD92D6`). `Icon.ExtractAssociatedIcon` returns the brown coffee-bean logo.
- Live check on this PC: an existing old instance (started by the user at 23:00, config target an always-running app, HKCU Run value set) was gracefully exited, with its config backed up by SHA-256. Launched with that real config, the new build showed the golden active logo in the Windows 11 tray flyout and UI Automation read "Caffeine: Active - example.exe is running". Holding the config directory aside, a fresh unconfigured instance showed the brown inactive logo and "Caffeine: Inactive - no target configured". Both test instances exited cleanly. The user config was restored (hash matched), the updated exe was relaunched, and it is left running and active; the config and HKCU Run value are unchanged. Temporary build/render/test files and the config hold were removed.
- Not committed yet (per AGENTS.md).

### Stage 9: Bigger icons (2026-12-26)

- Windows fixes the tray and Explorer slot sizes, so the artwork itself was enlarged within each icon frame. Rendered 1.35x, 1.5x, 1.6x, and 1.7x center-crop previews from both SVGs; picked 1.5x as the best balance of legibility and padding. The source SVGs are unchanged.
- Rendered the 1.5x crops at 1024x1024 with Edge headless on a transparent background, then regenerated the ICOs with the same ten frames (16, 20, 24, 32, 40, 48, 64, 96 as 32-bit DIB; 128, 256 as PNG). New sizes: `logo_active.ico` 158,598 bytes; `logo_inactive.ico` 127,543 bytes.
- Build: 0 warnings, 0 errors. Tests: 34 passed, 0 failed.
- Republished `publish\Caffeine.exe` (49,517,391 bytes, SHA-256 `86DE17DFD46DAF0D9C8AACCB8339DA31603B6CC3D0BB86F4E7FE73E7AAB88FA0`). `Icon.ExtractAssociatedIcon` shows the larger brown bean.
- Live verification: the existing instance was gracefully exited, with the user config backed up by SHA-256. The updated build showed the larger golden bean and "Caffeine: Active - example.exe is running". With the config temporarily held aside, the unconfigured instance showed the larger brown bean and "Caffeine: Inactive - no target configured". Both test instances exited cleanly, the config was restored (hash matched), and the updated exe was relaunched and left running and active. The HKCU Run value is unchanged.
- Temporary zoom renders, previews, build helpers, screenshots, and the config backup were removed.
- Not committed yet (per AGENTS.md).

### Stage 10: Larger exe-only icon (2026-12-26)

- The tray icons at 1.5x were kept as requested. The executable icon now uses a separate `assets/app.ico` generated from `logo_inactive.svg` with a tighter 1.75x center crop. Previewed 1.6x, 1.7x, 1.75x, and 1.8x at 16 to 256 px on light and dark backgrounds; picked 1.75x so the bean fills the Explorer icon frame while keeping a small margin.
- `assets/app.ico`: 137,580 bytes, ten frames (16, 20, 24, 32, 40, 48, 64, 96, 128, 256 px). `Caffeine.csproj` now sets `<ApplicationIcon>..\..\assets\app.ico</ApplicationIcon>`. The embedded tray resources (`logo_active.ico`, `logo_inactive.ico`) are unchanged.
- Build: 0 warnings, 0 errors. Tests: 34 passed, 0 failed.
- Republished `publish\Caffeine.exe` (49,542,486 bytes, SHA-256 `646580E6A78D3B264F5031582DCEBB64E0E81F0F15514DEE9A732153A51CC44E`). `Icon.ExtractAssociatedIcon` returns the larger brown bean.
- The running instance was gracefully exited, with its config backed up by SHA-256; the republished build was launched with the restored config and verified Active ("Caffeine: Active - example.exe is running") through the Windows 11 tray flyout. The config hash matches the backup, the HKCU Run value is unchanged, and the updated app is left running.
- Temporary zoom renders, previews, helpers, screenshots, and the config backup were removed.
- Not committed yet (per AGENTS.md).

### Stage 11: Explorer Details view icon cache (2026-12-26)

- The exe icon looked unchanged in the user's File Explorer Details screenshot. `PrivateExtractIcons` from `publish\Caffeine.exe` confirmed the 16, 20, 24, 32, 48, and 256 px resources are present, and the 16 px resource is byte-identical to the `app.ico` frame. The shell's small-icon API also returned the current 16 px frame.
- Pixel measurement of the user's screenshot showed a 12x13 bean in a 24 px Details slot, which matches the original unzoomed 24 px frame from the first build, while a fresh Explorer window opened at `publish` showed a 21x22 bean matching the current 1.75x 24 px frame. The open Explorer window was showing a cached icon, not the new resource.
- Ran `ie4uinit.exe -show` and sent `SHChangeNotify` update notifications for the exe file, its folder, and associations to refresh the shell icon cache. Closed the temporary `publish` Explorer window; the user's Downloads window was left untouched.
- No code or asset changes were needed for this stage. Added a README note that an in-place exe replacement can leave an Explorer window showing the old cached icon until the window is reopened or the icon cache is refreshed.
- Temporary diagnostic images and scripts were removed. The app, its config, and the startup value remain unchanged and running.
- Not committed yet (per AGENTS.md).

### Stage 12: Public GitHub repository and v1.0.0 release (2026-12-26)

- Added the MIT `LICENSE` (Copyright 2026 yismailsaadelgedawy) and README Download and License sections (commit `364ac11`).
- Sanitized machine-specific test notes from `PLAN.md` (local Windows path and the name of the target app used in live checks) before the first push. The unpushed history was rewritten with `git filter-branch`; the original commits remain only in the local, unpushed branch `pre-sanitize-history`. Public `main` history is now `d972180` (Initial commit), `90b0545` (Implement Caffeine tray app for keeping Windows awake), `5aca0b7` (Use SVG coffee-bean logos for tray and exe icons), and `364ac11` (Add MIT license and release download link).
- Created the public repository https://github.com/yismailsaadelgedawy/Caffeine with description and topics `windows`, `system-tray`, `winforms`, `caffeine`, `keep-awake`, `dotnet`. GitHub reports `private=false`, `visibility=public`, `license=MIT`.
- Pushed `main` and the annotated tag `v1.0.0`. Created the release "Caffeine v1.0.0" (id 497771132): https://github.com/yismailsaadelgedawy/Caffeine/releases/tag/v1.0.0. It is neither draft nor prerelease.
- Uploaded release assets `Caffeine.exe` (49,542,486 bytes) and `Caffeine.exe.sha256` (79 bytes). The exe upload used a hash-verified temp copy because the running app locks `publish\Caffeine.exe`.
- Verified through the unauthenticated GitHub API and downloads: repo is public with MIT license; latest release is `v1.0.0`; downloaded asset SHA-256 is `646580e6a78d3b264f5031582dcebb64e0e81f0f15514dee9a732153a51cc44e`, identical to the local exe and to the asset digest; repository and release HTML URLs return HTTP 200.
- `publish\Caffeine.exe` stays git-ignored locally; the downloadable exe lives on the release page. The running app was not stopped for this stage. `AGENTS.md` remains untracked and unpublished.
