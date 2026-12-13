# Developer Toolchain Compatibility

Last Updated: 2026-12-12

Compatibility findings for the tools in
[developer-toolchain-inventory.md](./developer-toolchain-inventory.md), verified against this machine
(VS Code 1.149.1, .NET SDK 10.0.404, Windows 11 x64) and this repository
(`net10.0-windows10.0.22621.0`, x64 only).

Status values: Fully Compatible, Compatible With Configuration, Partially Compatible, Incompatible,
Optional / Not Installed.

## Matrix

| Tool | OS | VS Code | Agent host | .NET | Runtime | Status |
| --- | --- | --- | --- | --- | --- | --- |
| C# Dev Kit 11.15.36 | Windows x64 | 1.149.1 (engine ^1.125) | n/a | 10.0.404 | .NET SDK | Fully Compatible |
| MSBuild Binlog Analyzer 2.0.0 | Windows x64 | 1.149.1 | Copilot CLI | 10.0.404 | .NET tool | Compatible With Configuration (preview; declares a Copilot Chat dependency, but its MCP tools work with the CLI host) |
| Serena 2.1.0 | Windows x64 | n/a | Copilot CLI | Roslyn via uv/Python | Python 3.13 | Fully Compatible |
| csharp-xaml-graph 0.8.2 | Windows x64 | 1.149.1 | n/a | n/a | Node 24 | Fully Compatible (local build only) |
| Microsoft Learn MCP | any | n/a | Copilot CLI | n/a | remote HTTP | Fully Compatible |
| Context7 MCP 4.9.9 | Windows x64 | n/a | Copilot CLI | n/a | Node >= 20.18.1 | Fully Compatible |
| WinApp MCP 2.0.0 | Windows 10/11 x64 | n/a | Copilot CLI | n/a | Node >= 18 | Fully Compatible |
| MySQL client 9.0.3 | Windows x64 | 1.149.1 (engine ^1.68) | n/a | n/a | none | Fully Compatible |
| SpecKit Companion 0.42.0 | Windows x64 | 1.149.1 | Copilot CLI | n/a | Python (bundled scripts) | Fully Compatible |
| Semgrep extension 1.17.0 | Windows x64 (needs 1.6.2+) | 1.149.1 (engine ^1.86) | n/a | n/a | bundled CLI 1.189.0 | Fully Compatible |
| Trivy 0.77.0 | Windows x64 | n/a | n/a | n/a | Go binary | Fully Compatible |
| SonarQube for IDE 6.5.0 | Windows x64 | 1.149.1 (engine ^1.100) | n/a | n/a | Java bundled | Compatible (connected mode to the local server; complements the server-side scan) |
| SonarQube MCP | Windows (container) | n/a | Copilot CLI | n/a | Docker + SonarQube Server | Fully Compatible (configured through `sonar integrate copilot`; MCP runtime READY on Docker) |
| CodeQL 1.17.8 | Windows x64 | 1.149.1 (engine ^1.90) | n/a | C# needs a traced build | CodeQL CLI | Optional / Not Installed (heavy; commercial terms) |
| GitHub MCP 2.3.0 | Windows (Docker) | n/a | Copilot CLI | n/a | Docker or remote endpoint | Optional / Not Installed (`gh` CLI covers the same ground) |
| NDepend MCP | Windows x64 | n/a | Copilot CLI | 10.0 SDK | NDepend license | Optional / Not Installed (commercial licence plus evaluation registration) |
| Structured Log Viewer 2.3.269 | Windows x64 | n/a | n/a | .NET Framework 4.7.2 | installer | Optional / Not Installed (binlog MCP and `binlogtool` cover analysis) |
| Meziantou.Analyzer 3.0.350 | Windows x64 | n/a | n/a | 10.0.404 | n/a | Compatible, never installed (measured only on 2026-12-10); not an option while SonarQube is the only analyzer |
| Roslynator.Analyzers | Windows x64 | n/a | n/a | 10.0.404 | n/a | Removed 2026-12-12 (SonarQube is the only analyzer) |
| NuGet MCP supply-chain tool | Windows x64 | n/a | Copilot CLI | 10.0.404 | n/a | Incompatible (`NuGet.Frameworks 7.9.0.0` load failure) |

## Measured baseline

| Measurement | Value |
| --- | --- |
| `dotnet build MTM_Receiving_Application.slnx` (cold, after clearing `obj`/`bin`) | 54.7 s, 0 errors, 51 warnings |
| `dotnet build MTM_Receiving_Application.slnx` (warm) | ~39 s, 0 errors |
| `dotnet build MTM_Receiving_Application.slnx` (after the `.editorconfig` key repair) | 0 errors, 388 warnings |
| `dotnet build MTM_Receiving_Application.slnx` (after suppressing `CA1062`, 2026-12-10) | 0 errors, 36 warnings |
| `dotnet build MTM_Receiving_Application.slnx` (Roslynator removed, SDK analyzers off, 2026-12-12) | 0 errors; the only remaining warnings are `MVVMTK0045` and `CsWinRT103x`, which ship inside the CommunityToolkit and CsWinRT packages rather than from an installed linter |
| Test project build | 50.3 s, 0 errors, 21 warnings |
| `dotnet test` (test project) | 2426 passed, 0 failed, 292 skipped, 6 s |
| `dotnet list package --vulnerable --include-transitive` | No vulnerable packages (app and tests) |
| Trivy `vuln,misconfig,secret,license` | 0 findings across 5 `deps.json` targets |

Two label-geometry probes are among the 292 skips rather than failures. They compare what a printer
driver reports against the media this application prints on (8.5 x 11, 6 x 4 thermal label, 8.5 x 11
thick label), and this machine's default driver reports A4 geometry on a Letter page:

- `PreviewPrintControllerProbeTests.Print_ShouldKeepTheLabelOnTheSheet_WhenTheLabelIsDrawnThroughThePreviewController`
- `Service_SharedPrintPreviewLauncherTests.ShowAsync_ShouldShowTheReferenceLayout_WhenAReceivingTagIsPreviewed`

Each skip message names the observed area, so the reason is visible in the run. The same rules run
deterministically with no printer installed in `Helper_PrinterGeometryTests` (11 cases across the three
media, in both driver units). Configure a printer for one of those media and the two probes execute
instead of skipping.

## Conflicts and interactions

- **Two C# language servers** run at once by design: Serena starts its own Roslyn server while
  C# Dev Kit provides the editor language service. Serena owns symbol editing; the editor owns
  diagnostics.
- **A second C# analyzer** is the only way duplicate C# diagnostics could appear, and none is
  installed: Roslynator was removed on 2026-12-12 and `EnableNETAnalyzers` is off, so SonarQube owns
  every C# finding. The legacy Roslynator VS Code extension must not be installed either; it requires
  OmniSharp and conflicts with C# Dev Kit.
- **Duplicate MCP registrations** are avoided by leaving `.vscode/mcp.json` empty; the binlog server is
  owned by its extension.
- **CodeQL, SonarQube, and Semgrep** overlap on security findings. Semgrep and SonarQube are the two
  in use: Semgrep runs locally with no account needed, while SonarQube runs as the on-demand
  server-side analysis through `Invoke-SonarScan.ps1` and is the only analyzer for C#. CodeQL is not
  adopted (heavy, needs a traced build, commercial terms). SonarQube's analysis scope is narrow by
  design — see `SonarQube.Analysis.xml`.

## Analyzer configuration finding

**Resolved on 2026-12-12 by removing the analyzers.** `.editorconfig` no longer carries any analyzer
severity key, the `Roslynator.Analyzers` package is gone, and `Directory.Build.props` sets
`EnableNETAnalyzers=false`; SonarQube is now the only source of C# findings. The history below is kept
because it explains why several catch blocks and null guards look the way they do.

`.editorconfig` contained ten `dotnet_diagnostic. <ID>.severity` keys with a space after the dot. The
.NET SDK ignores those lines silently, so ten rules the file claimed to configure were never applied.
The keys were corrected on 2026-12-10. Consequences:

- `RCS1075` (avoid an empty catch of `System.Exception`) immediately produced four build errors. All
  four catch blocks were intentional best-effort handlers, so each now writes the exception to
  `System.Diagnostics.Debug` instead of discarding it. Those blocks are unchanged by the removal.
- `CA1062` (validate arguments of public methods) produced 352 warnings, so the key was set to `none`.
  With the analyzers gone the key is gone too, and the rule is SonarQube's to report.
- `RCS1146` (use conditional access) and `RCS1213` (remove unused member) were the remaining warning
  sources; they disappeared with the package.

## Deferred updates

Detailed steps, risk and sources for each deferred move are in
[package-upgrade-plan.md](./package-upgrade-plan.md).

| Package | Installed | Available | Reason deferred |
| --- | --- | --- | --- |
| `MediatR` | 14.1.0 | 15.0.0 | Technically safe; the dual licence from v13 needs an owner decision first |
| `MySql.Data` | 9.7.0 | 26.10.0 | Renumbering plus bug fixes; pending a stored-procedure smoke test |
| `Microsoft.Data.SqlClient` | 7.1.2 | 8.0.0 | Changes `MultiSubnetFailover` and pool-wait defaults on the read-only Visual connection |
| `Microsoft.WindowsAppSDK` | 2.7.0 | 2.7.2 | Patch is safe but unrelated to tooling scope |
| `QuestPDF` | 2025.7.1 | 2026.9.2 | Major; application dependency |
| `CommunityToolkit.WinUI.UI.Controls` | 7.1.2 | split packages | Deprecated and unlisted, **but exact-version restore works** (verified into an empty package folder). DataGrid has no 8.x replacement, so this is a markup migration, not a bump |
| Test packages (`xunit.runner.visualstudio` 3.1.5 to 4.0.2, etc.) | - | - | Test toolchain upgrade is its own change |
