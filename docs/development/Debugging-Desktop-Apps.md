<!--
[DOC-META-START]
- File Name: Debugging-Desktop-Apps.md
- Description: Why the WinUI 3 desktop apps must be debugged through their apphost EXE, the 0xc000027b startup crash caused by hosting the DLL with dotnet.exe, and the launch configurations that do it correctly.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 16-21: # Debugging the Desktop Apps
  - Line 22-36: ## The Crash This Prevents
  - Line 37-43: ## The Rule
  - Line 44-57: ## How to Start a Debug Session
  - Line 58-70: ## Checking a Suspect Build Without an IDE
  - Line 71-74: ## Change Record
[DOC-META-END]
-->

# Debugging the Desktop Apps

`MTM_Receiving_Application` and `MTM_Database_Deployment` are unpackaged WinUI 3 apps whose Windows
App SDK is self-contained. Both must be started through their apphost `.exe`; starting the managed
`.dll` with `dotnet` crashes before any logging exists.

## The Crash This Prevents

When the debugger is pointed at the DLL, it runs `dotnet MTM_Receiving_Application.dll`. The process
then exits immediately with `-1073741189` (`0xc000027b`, a stowed WinRT exception). The faulting
module in the Application event log is `Microsoft.UI.Xaml.dll`.

The stowed exception behind that exit code is `80040154` (`REGDB_E_CLASSNOTREG`, "Class not
registered"). WinUI's WinRT classes are resolved through registration-free COM entries declared in
the application manifest that the build embeds into the apphost `.exe` — the Debug build of the app
carries 2046 `activatableClass` entries. `dotnet.exe` has no such manifest, so the classes cannot be
resolved and `Microsoft.UI.Xaml.dll` fails during startup.

The same failure appears for the deployment tool when it is debugged from its DLL, so both apps have
a launch configuration.

## The Rule

- Start the **apphost `.exe`**, never `dotnet <app>.dll`.
- `dotnet run --project <csproj>` is safe because it launches the apphost.
- In VS Code, press **F5** and pick a launch configuration from `.vscode/launch.json`; the C# Dev
  Kit's auto-generated configuration targets the DLL and reproduces the crash.

## How to Start a Debug Session

- `MTM Receiving Application (Debug x64)` — builds `MTM_Receiving_Application.csproj` first
  (`build-app-debug`), then launches
  `bin/x64/Debug/net10.0-windows10.0.22621.0/MTM_Receiving_Application.exe`.
- `MTM Database Deployment (Debug x64)` — builds the deployment tool (`build-deployer-debug`), then
  launches `MTM_Database_Deployment/bin/x64/Debug/net10.0-windows10.0.22621.0/MTM_Database_Deployment.exe`.
- `Attach to MTM Receiving Application` and `Attach to MTM Database Deployment` — attach to an
  instance that is already running, which is useful for a crash that only reproduces in production
  mode.

Each launch configuration sets the working directory to the output folder, because Serilog writes to
the relative path `logs/app-.txt`.

## Checking a Suspect Build Without an IDE

Run these two commands from the output folder. The first must leave the window open; the second must
exit with `-1073741189`.

```powershell
.\MTM_Receiving_Application.exe
dotnet .\MTM_Receiving_Application.dll
```

If the EXE also exits, the problem is the app itself and the fatal exception is recorded in
`logs/app-<date>.txt`; if only the DLL form fails, the launch configuration is wrong.

## Change Record

- 2026-12-04 — Added `.vscode/launch.json` and the `build-app-debug` / `build-deployer-debug` tasks so
  F5 starts the apphost EXE for both apps instead of the DLL.
