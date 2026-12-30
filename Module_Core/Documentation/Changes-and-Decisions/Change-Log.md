<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-29
  - Quick TOC:
  - Line 23-28: ## 2026-12-22 - Version mismatch becomes a title-bar status instead of a startup block
  - Line 24-38: ## 2026-12-14 - The main window title bar drags again
  - Line 40-54: ## 2026-12-12 - The fallback now recognises an unreachable host
  - Line 40-58: ## 2026-12-11 - The startup server probe is a real connection, not a bare socket
  - Line 60-74: ## 2026-12-11 - One help button, everywhere
  - Line 76-84: ## 2026-12-10 - The shell loses its Overlay chip, and the last HTML helper goes
  - Line 86-89: ## 2026-12-08 - Structured print job logging
  - Line 91-97: ## 2026-12-07 - Master label persistence and payload
  - Line 99-103: ## 2026-12-01 - Private field naming
  - Line 105-109: ## 2026-12-01 - File-scoped namespaces
  - Line 111-114: ## 2026-12-01 - Removed two unreferenced converters
  - Line 116-125: ## 2026-12-01 - Type ramp and spacing scale
  - Line 127-137: ## 2026-12-01 - Overlay family and chart palette
  - Line 139-153: ## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-29 - Master label lines and multi-value columns

- **Printed master-label lines.** Added `Model_MasterLabelLine` and `Helper_MasterLabelLines` (group rows into part / PO lines, build and parse `line_data`, join distinct values). `Model_MasterLabel` carries `LineData` and `Lines`; the DAO reads and writes `line_data` through the updated stored procedures.
- Files: `Models/Master/Model_MasterLabelLine.cs`, `Models/Master/Model_MasterLabel.cs`, `Helpers/Master/Helper_MasterLabelLines.cs`, `Data/Dao_MasterLabelData.cs`.
- Tests: `Helper_MasterLabelLinesTests`.

## 2026-12-23 - Rich tooltip styles and structured help metadata

- **`Tooltip.xaml` gains the rich tooltip card styles** for standard and Developer chrome: rounded
  container, accent rail, icon tile, header, body, divider, footer and Warning/Critical variants.
  Existing compact styles and keys are unchanged.
- **`Model_HelpContent` gains optional `TooltipFooter`, and the Receiving tooltip records now carry
  `Title`, `Icon` and `Severity` alongside their existing `Content`.** Legacy records still render
  in the compact layout.
- Files: `Module_Core/Themes/Tooltip.xaml`, `Module_Core/Themes/MaterialIcons.xaml`,
  `Module_Core/Models/Core/Model_HelpContent.cs`, `Module_Core/Services/Help/Service_Help.cs`.

## 2026-12-22 - Version mismatch becomes a title-bar status instead of a startup block

- **Startup no longer stops on a version mismatch.** `Service_SoftwareVersionMonitor` now publishes a `Model_AppVersion` comparison and a `StatusChanged` event instead of opening a shutdown dialog. `Service_OnStartup_AppLifecycle` refreshes the comparison and continues, and the five-minute monitor keeps the status current.
- **Model compares application and database versions.** `Model_AppVersion` trims trailing zero components and formats the display as `v{major.minor.patch}`; missing database versions count as a mismatch.
- Files: `Module_Core/Services/Versioning/Service_SoftwareVersionMonitor.cs`, `Module_Core/Contracts/Services/IService_SoftwareVersionMonitor.cs`, `Module_Core/Models/Systems/Model_AppVersion.cs`, `Module_Core/Services/Startup/Service_OnStartup_AppLifecycle.cs`.

## 2026-12-15 - Shared multi-term search token helper and user separator service

- `Helper_SearchTokens` splits find-anything search text on the user's chosen separator and requires
  every term to match. `Service_SearchTokenService` loads, caches and saves the separator from the
  user-scoped `Core.Search.TokenDelimiter` Core Settings entry and is initialized at app startup
  beside the theme manager.
- Search surfaces use the same helper and service, so one setting changes multi-term behavior
  across Receiving, Dunnage, Ship/Rec Tools, Reconciliation, Shared print rows and Settings grids.

## 2026-12-14 - Every branded module header uses a gradient banner

- **The reports header gradient is now the shell header pattern for every branded module.**
  `ModuleAccentBrushes.xaml` carries a three-stop translucent header gradient for Receiving,
  Reconciliation, Dunnage, Volvo, Reporting, Ship/Rec Tools, Reprint, Scanner and Settings.
  `MainWindow.ApplyHeaderAccent` paints the active module's gradient behind white title, step labels,
  back icon and user text, keeps the neutral card stroke and uses the module's existing accent fill,
  theme-aware border and action-chip highlight. Dashboard and Documentation keep the neutral card.
- Files: `Module_Core/Themes/ModuleAccentBrushes.xaml`, `MainWindow.xaml.cs`, `MainWindow.xaml`,
  `.github/instructions/architecture/winui3-header-workflow.instructions.md`.
- Build: solution build succeeded with 0 errors.

## 2026-12-14 - The main window title bar drags again

- **Clicking and dragging the title bar moved nothing.** The window extended content into the title bar
  and excluded the toggle button and search box with passthrough regions, but never told the window
  which element is the title bar, so the top strip was treated as ordinary client content. `MainWindow`
  now calls `SetTitleBar(AppTitleBar)` after enabling the extended title bar.
- Files: `MainWindow.xaml.cs`.

## 2026-12-12 - The fallback now recognises an unreachable host

- **The spare server was never chosen.** `CameFromAServer` treated driver error number 0 as the only
  "nothing answered" result. MySql.Data 9.7 reports an unreachable host as **1042**, with a socket
  timeout in the inner exception; measured against a closed port, a host with no listener, and an
  unroutable address, all three returned 1042. Because every dead primary looked as though it had
  answered, `Resolve` kept the shop server and never probed the spare, so a PC off the shop network
  waited on connect timeouts instead of falling back to 127.0.0.1.
- **1042 and 0 both mean "nothing answered"**; every other number still means a server answered and
  refused (1045 access denied, 1049 unknown database, 1040 too many connections, 1129 host blocked).
- **The stored-procedure coverage fixture shares the predicate** instead of repeating `Number != 0`, so
  the app and the fixture cannot disagree about which hosts are present.
- Files: `Module_Core/Helpers/Database/Helper_Database_ServerFallback.cs`,
  `MTM_Receiving_Application.Tests/Unit/Module_Core/Helpers/Database/Helper_Database_ServerFallbackTests.cs`,
  `MTM_Receiving_Application.Tests/Integration/Database/StoredProcedureCoverage/StoredProcedureRepository.cs`.

## 2026-12-11 - The startup server probe is a real connection, not a bare socket

- **A TCP connect to 3306 was costing the workstation its access.** MySQL counts a socket that is opened
  and closed before the handshake as a connection error toward `max_connect_errors` (100 on the shop
  server); once a host collects enough, the server refuses it outright until an administrator runs
  `FLUSH HOSTS`. Measured on the live server: three bare TCP probes moved this PC's
  `COUNT_HANDSHAKE_ERRORS` from 15 to 18, while a completed handshake leaves `SUM_CONNECT_ERRORS` at 0
  and the host validated. `Helper_Database_ServerFallback` therefore probes by opening a real connection
  on the credentials the connection string already carries, with a two-second budget and pooling off.
- **A server that answers and refuses still counts as answered.** An access denial, a blocked host or a
  full connection table is a server that is present; the startup check stays the thing that reports why,
  so the fallback decision is unchanged. Only "could not reach any host" (driver error number 0) sends
  the resolver on to the spare server.
- **The same rule now applies to the stored-procedure coverage fixture**, which used to probe the shop
  server with `TcpClient` on every test run and never made a successful connection to clear the count.
- Files: `Module_Core/Helpers/Database/Helper_Database_ServerFallback.cs`,
  `MTM_Receiving_Application.Tests/Integration/Database/StoredProcedureCoverage/StoredProcedureRepository.cs`.
- Remaining: `MTM_Database_Deployment`'s `Service_MySqlGateway.CanConnectAsync` still probes with a bare
  socket, but it connects for real immediately afterwards.

## 2026-12-11 - One help button, everywhere

- **The glyph and the box are shared now.** Every page's help button used to be its own markup: some were
  34 px, some carried padding, some drew the `?` glyph (E946) and the shell drew the circled one (E9CE).
  `Module_Core/Themes/HelpButton.xaml` now holds the one glyph (`HelpGlyph`) and the one style
  (`HelpButtonStyle`), which fixes the button at 32 x 32 — the height of a default WinUI button, so it
  matches the buttons beside it — with no padding and centred content, which makes it a perfect square.
- **Every help button was moved onto it**, and the local `HelpButtonStyle` copies in the Dunnage dialogs were
  deleted: the shell action bar, Receiving-less modules (Volvo, Scanner, Reprint, Reporting, ShipRec Tools,
  Settings, the shared print control and the icon selector). Two buttons that said the word "Help" now show
  the icon only, which is what makes the square read as an icon button.
- Files: `Module_Core/Themes/HelpButton.xaml` (new), `App.xaml` (merged), `MainWindow.xaml` and the
  twenty-one views listed in the module change logs.
- Tests: none needed — the style is markup; the XAML compiler proves the resource resolves, and every file
  still parses.

## 2026-12-10 - The shell loses its Overlay chip, and the last HTML helper goes

- The shell action bar no longer offers an `Overlay` mode: `Model_ShellActionBarState` lost its slot and
  `Model_ShellModeAction`'s remarks no longer name it, because every module that owned the chip has either
  removed its action or replaced it with the guided, manual and edit chips it really has.
- `Helper_PrintDocumentHtml` is deleted. It built an HTML page for a browser to print, which no surface does
  any more: the shared preview draws a `Model_PrintDocument` and the printer receives the same drawing. Its
  four tests went with it.
- Feature: the unified print refactor (T126).

## 2026-12-08 - Structured print job logging

- `IService_LoggingUtility` gained one overload, `LogInfo(string message, IReadOnlyDictionary<string, object?> properties, string? context = null)`, so a print job's identifier, print type, label key, template revision, printer, copies, page count, operator and outcome are written as named fields rather than formatted into a sentence. `Service_LoggingUtility` implements it with `ForContext`, and every existing member is unchanged, so no second logger was introduced.
- Feature: the unified print refactor (FR-073, T019).

## 2026-12-07 - Master label persistence and payload

- New `Model_MasterLabel` and `Model_MasterLabelSourceRow`, `IDao_MasterLabelData` and `IService_MasterLabelData`.
- New instance DAO `Dao_MasterLabelData` over `sp_MasterLabelData_Insert`, `sp_MasterLabelData_GetByOperator` and `sp_MasterLabelData_ClearByOperator`. `InsertManyAsync` writes every pending label in one connection and transaction and rolls back on the first failure.
- New `Service_MasterLabelData`. It never throws: a failure is logged and returned as a `Model_Dao_Result`.
- New `Helper_MasterLabelPayload`, the LabelView contract: lot numbers joined with a pipe, one record per row joined with a newline and no trailing newline, fields in `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation` order, quantity written with invariant culture and `0.##`, and a pipe, carriage return or line feed inside a value replaced with one space. Commas are left alone.
- Feature: `specs/019-master-label-print`.

## 2026-12-01 - Private field naming

- Renamed 41 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 52 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - Removed two unreferenced converters

- Deleted `Converter_EnumToVisibility` and `Converter_LoadNumberToOneBased`. Neither was named in any `*.cs`, `*.xaml`, or resource dictionary.
- Source: `cleanup-findings.json` `unused-type` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Type ramp and spacing scale

- Added `TypeRamp.xaml` (20 role-named text and glyph sizes) and `Spacing.xaml` (6 spacing doubles,
  3 thickness tokens). Both are merged in `App.xaml`.
- `MTM_Database_Deployment` has no reference to this project, so its csproj compiles both dictionaries
  from this folder under the logical paths `Themes\TypeRamp.xaml` and `Themes\Spacing.xaml`. There is
  one copy of each in the repository.
- New guide: `Documentation/How-To-Guides/Daily-Tasks.md` explains which dictionary to reach for and
  how to change a shared value safely.
- Source: `convention-violations.json` rules `xaml.no-raw-fontsize` and `xaml.spacing-scale`, applied
  by specs 014 and 015.
## 2026-12-01 - Overlay family and chart palette

- Added `OverlayScrims.xaml` (8 brushes, Light and Dark dictionaries) and `ChartPalette.xaml` (10
  theme-neutral series brushes). Both merged in `App.xaml`.
- All 20 live colour literals in the scan moved onto them, or onto existing WinUI theme resources:
  the critical red became `SystemFillColorCriticalBrush`, and the white card background became
  `TextOnAccentFillColorPrimaryBrush`.
- Chart series use `StaticResource`, not `ThemeResource`: a series that changes colour with the theme
  is unreadable across a screenshot. The palette is deliberately theme-neutral.
- Source: `convention-violations.json` rule `xaml.themeresource-colours`, applied by spec 016.
  Guidance in `.github/instructions/architecture/xaml-theme-resources.instructions.md`.

## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 015, 016)

- `layout.file-scoped-namespace`: 52 finding(s) resolved.
- `naming.static-field-s`: 41 finding(s) resolved.
- `xaml.spacing-scale`: 2 finding(s) resolved.
- `mvvm.thin-codebehind`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 1 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
