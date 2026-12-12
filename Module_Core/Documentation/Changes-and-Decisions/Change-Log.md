<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-11
  - Quick TOC:
  - Line 23-41: ## 2026-12-11 - The startup server probe is a real connection, not a bare socket
  - Line 43-57: ## 2026-12-11 - One help button, everywhere
  - Line 59-67: ## 2026-12-10 - The shell loses its Overlay chip, and the last HTML helper goes
  - Line 69-72: ## 2026-12-08 - Structured print job logging
  - Line 74-80: ## 2026-12-07 - Master label persistence and payload
  - Line 82-86: ## 2026-12-01 - Private field naming
  - Line 88-92: ## 2026-12-01 - File-scoped namespaces
  - Line 94-97: ## 2026-12-01 - Removed two unreferenced converters
  - Line 99-108: ## 2026-12-01 - Type ramp and spacing scale
  - Line 110-120: ## 2026-12-01 - Overlay family and chart palette
  - Line 122-136: ## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 015, 016)
[DOC-META-END]
-->

# Change Log
  - Line 66-69: ## 2026-12-01 - Removed two unreferenced converters
  - Line 71-80: ## 2026-12-01 - Type ramp and spacing scale
  - Line 82-92: ## 2026-12-01 - Overlay family and chart palette
  - Line 94-108: ## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 015, 016)
[DOC-META-END]
-->

# Change Log
# Change Log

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
