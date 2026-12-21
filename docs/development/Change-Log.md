<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes to the application shell: `App`, `MainWindow`, and their partial files, plus developer-toolchain changes.
- Last Updated: 2026-12-21
- Quick TOC:
  - Line 29-47: ## 2026-12-21 - Closing the window ends the process, and the title bar states the Infor Visual source
  - Line 49-84: ## 2026-12-19 - 3,012 compiler warnings cleared at the source
  - Line 86-94: ## 2026-12-18 - A finished SonarQube scan leaves no stale MSBuild targets warning
  - Line 96-106: ## 2026-12-13 - The Problems panel is part of the work
  - Line 108-121: ## 2026-12-13 - A practice database switches the integration suite on
  - Line 123-134: ## 2026-12-13 - Coverage counts the logic, not the screens
  - Line 136-148: ## 2026-12-13 - Module_Reconciliation coverage: settings, residual sentences, outcome text
  - Line 150-167: ## 2026-12-13 - Module_Reporting coverage: preview cards, settings, report commands
  - Line 169-198: ## 2026-12-12 - New-code coverage clears the gate, module by module
  - Line 200-213: ## 2026-12-12 - SonarQube is the only analyzer, and its scope is the application
  - Line 215-237: ## 2026-12-10 - CI, artifact hygiene, and analyzer signal
  - Line 239-256: ## 2026-12-10 - Developer toolchain audit
  - Line 258-266: ## 2026-12-10 - The shell hands every print to one preview
  - Line 268-280: ## 2026-12-01 - Private field naming
  - Line 282-286: ## 2026-12-01 - File-scoped namespaces
  - Line 288-292: ## 2026-12-01 - Test method names
  - Line 294-300: ## 2026-12-01 - Type ramp
  - Line 302-308: ## 2026-12-01 - Spacing scale
  - Line 310-316: ## 2026-12-01 - Theme resources for colours
[DOC-META-END]
-->

# Change Log — Application Shell

## 2026-12-21 - Closing the window ends the process, and the title bar states the Infor Visual source

- **Shutdown cannot leave the process behind.** Session-end database logging is bounded to 2 seconds
  inside the 8-second shutdown budget, so an unreachable MySQL server no longer consumes the whole
  window before pool clearing and host stop run. `Application.Exit()` is requested on the XAML UI
  dispatcher (a shutdown requested from a background caller is marshalled there), and a thread-pool
  grace timer terminates the process directly when `Exit()` returns without ending the message loop.
  A hard deadline is armed as soon as shutdown starts, so even a stuck UI thread cannot keep the
  process alive. File: `App.xaml.cs`.
- **The title bar states which Infor Visual source is answering.** A circular pill beside the search
  box shows `V` for the Infor Visual database, `C` for the cache, `?` until the first probe settles
  and `!` when the cache cannot be read; the shared custom tooltip carries the detail. Files:
  `MainWindow.xaml`, `MainWindow.xaml.cs`, `Module_Shared/ViewModels/ViewModel_Shared_InforVisualCacheNotice.cs`,
  `Module_Core/Themes/Tooltip.xaml`, `Module_Shared/Services/TooltipBehavior.cs`,
  `Module_Shared/Services/Service_SharedTooltip.cs`.
- **Saved-label group checkboxes toggle their card.** A part ID card checkbox is two-state and
  clicking it selects every row in that card or clears them all; no partial dash is shown. Files:
  `Module_Shared/Models/Printing/Model_PrintSavedLabelGroupViewModel.cs`,
  `Module_Shared/Views/View_Shared_PrintSavedLabelsPage.xaml`.
- **Every window keeps the shared taskbar icon.** The main window applies the shared icon before
  configuring its custom title bar, the window helper re-applies the icon after activation on a low
  priority dispatcher callback, and the startup lifecycle re-applies it after the splash window
  closes so the taskbar rebuilds the group icon instead of showing the generic default. Files:
  `MainWindow.xaml.cs`, `Module_Core/Helpers/UI/Helper_WindowExtensions.cs`,
  `Module_Core/Services/Startup/Service_OnStartup_AppLifecycle.cs`.

## 2026-12-19 - 3,012 compiler warnings cleared at the source

- **The whole repository moved to partial properties.** 1,366 `[ObservableProperty]` fields in 159
  files became `public partial T Name { get; set; }` with their initializers intact, which removes
  `MVVMTK0045` (2,732) and `MVVMTK0034` (44) everywhere rather than one file at a time. The rewrite ran
  as `tools/observable-property-migration`, a Roslyn tool that preserves attributes, initializers,
  trivia and renames the type's own references to the field.
- **Collection expressions reaching a read-only interface carry an array cast.** 264 in the app and 394
  in the tests now read `(string[])[...]` instead of a bare `[...]`, which removes `CsWinRT1032`
  (816 in the tests, 236 in the app). `tools/collection-expression-casts` derives every cast from the
  semantic model's `ConvertedType`, so the element type is the compiler's answer rather than a guess.
- **Two conversion artifacts were fixed.** `tools/observable-hook-signatures` realigned twelve
  `OnXChanged`/`OnXChanging` hooks whose `T?` parameter no longer matched their property (`CS8826`), and
  nine settings view models that re-declared `StatusMessage` or `Title` over `ViewModel_Shared_Base`
  lost the duplicate (`CS0108`) with the initial value moved into the constructor. The duplicate had
  been hiding the base property, so the inherited `ShowStatus(...)` could never reach the bound one.
- **Constructor assignments now run the hooks**, because a property setter calls them where a field
  assignment did not. Two view models (`ViewModel_SharedPrintColumnRow`, `ViewModel_Shared_PrintPreview`)
  reorder or guard their constructor assignments behind `_isInitialising`.
- Result: app and test builds report zero compiler and analyzer warnings. The 66 remaining build
  warnings are `PRI249` resource-qualifier notices from the WinAppSDK PRI task, unrelated to source
  code. Full suite: 2,898 passed, 0 failed, 12 skipped.
- `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` moved into the app project. `CsWinRT1030` — the sibling
  of `CsWinRT1032` — asks for exactly that whenever an array or generic collection crosses the WinRT
  ABI, and the Sonar scanner sets `RunAnalyzers=true`, so it surfaced only in the scan. The analysis
  went from 3,302 to 2,617 code smells on that one setting.
- The scan's own findings were then cleared: seven `S3604` redundant member initializers (the
  constructor already assigns them, and `_isInitialising` now starts as the first constructor
  statement rather than a field initializer) and one `S1192` `"Receiving"` literal in
  `ViewModel_Reporting_Main`. Quality gate: **OK** — new violations 0, new coverage 82.4%, new
  duplication 1.85%.
- Conventions recorded: `docs/development/Application-Conventions.md` gained the hook-signature and
  duplicate-member rules under rule 9, and a new **Compiler-enforced conventions** section for the
  collection-expression cast.
- `[ObservableProperty]` partial properties may keep their initializer only when no constructor also
  assigns the member; `S3604` flags the redundant pair, so the constructor assignment wins.

## 2026-12-18 - A finished SonarQube scan leaves no stale MSBuild targets warning

- `sonarscanner end` uninstalls `.sonarqube\bin\targets\SonarQube.Integration.targets` but leaves
  `.sonarqube\conf\SonarQubeAnalysisConfig.xml` behind. The global SonarQube MSBuild `ImportBefore`
  hook still reads that config on every plain build, so each project reports `Sonar: (...) The
  analysis targets file not found` — including excluded projects such as
  `MTM_Database_Deployment.csproj`.
- `Invoke-SonarScan.ps1` now removes the generated `.sonarqube` working directory after `end` and
  when a started scan stops early, so the next build starts clean.

## 2026-12-13 - The Problems panel is part of the work

- Two pre-existing warnings cleared in files opened for other reasons, which is the new standing rule:
  `MainWindow.Search.cs` typed its command-name collection expression `(string[])` so `CsWinRT1032`
  stops, and `Model_HelpContent` moved its nine `[ObservableProperty]` fields to partial properties
  with the defaults in the constructor, so `MVVMTK0045` stops.
- The rule is written down: `.github/copilot-instructions.md` gained a **Problems Panel** section and a
  workflow step, `AGENTS.md` repeats it as a non-negotiable, and the C# instructions now require
  partial properties and a concrete target type for collection expressions reaching WinRT code.
- The rule covers findings unrelated to the task at hand: opening a file is what surfaces them, so
  leaving them is a decision to keep them.

## 2026-12-13 - A practice database switches the integration suite on

- `tools/practice-database/Start-Practice-Database.ps1` starts MySQL 8.0 in a container on 127.0.0.1:3307
  and deploys `Database/Database_Deployment/Sql_Files` into `mtm_practice` in dependency order with foreign
  key checks off (four scripts reference a table that ships later). A real local server on 3306 is left
  alone, and the script is safe to re-run.
- With `MTM_TEST_MYSQL_CONNECTION_STRING` pointed at it the suite runs **2898 passed / 0 failed / 12
  skipped**, up from 2618 passed / 292 skipped. The 12 that stay skipped need Infor Visual or a printer.
- Coverage moved only 42.3% → 42.5%, and that is the useful finding: the 280 tests that switched on drive
  the stored procedures through SQL, not through the app's DAO classes, so they prove the database but
  barely execute C#. The harness is now the platform for DAO tests; the 8,270 uncovered `Data/` lines need
  new tests that call the DAOs.
- The stale "MySQL 5.7" claim in `AGENTS.md` is corrected: the server on this machine reports 26.10.0 and
  the practice container runs 8.0.

## 2026-12-13 - Coverage counts the logic, not the screens

- `SonarQube.Analysis.xml` now carries `sonar.coverage.exclusions` for `**/*.xaml.cs`. Those files stay
  analysed for issues but leave the coverage percentage: 153 files, 15,485 of their 15,529 lines never run
  in a test, because a screen only exists once the window is on screen. Counting them measured the UI
  toolkit rather than the application.
- Whole-project coverage moved **36.0% → 42.3%** (line 44.3%, branch 36.1%) with no code change. The
  denominator is now 86,842 lines, of which 48,355 are uncovered.
- What is left: the `Data/` DAOs (8,270 uncovered of 8,904) need the practice database before they can be
  measured, and the logic modules follow in size order — Dunnage 11.0k, Receiving 10.6k, Core 8.2k,
  Volvo 7.1k, Settings.Core 4.8k.
- Target agreed with the owner: 70% on this pool, biggest gaps first, one module per pass.

## 2026-12-13 - Module_Reconciliation coverage: settings, residual sentences, outcome text

- The module stood at 70.0% and is now 72.8%. The services were already covered; what was missing sat in
  the settings wrapper, the residual model and the converters.
- `Service_ReconciliationSettings` 0% → 100%: both windows read back, the fallbacks when the read fails or the
  stored value is not a day count, and a negative write clamped to zero.
- `Model_ReconciliationSourceResidual` 18.2% → 100%: the difference and agreement rules, plus both
  disagreement sentences, including the check that the figures stay invariant under a comma-decimal culture.
- `Converter_ReconciliationOutcomeText` 78.6% → 92%: every pinned string, the empty result for a value that
  is not an outcome, and the refused conversion back. The one line left is the default arm, which no defined
  enum value can reach.
- The outcome **brush** converter stays out of unit tests: constructing a `SolidColorBrush` off the UI thread
  throws `0x8001010E` (marshalled for a different thread), so only its refused conversion back is asserted.

## 2026-12-13 - Module_Reporting coverage: preview cards, settings, report commands

- The module stood at 47.7% and is now 60.1%. What is left is a DAO that needs a database, the WinUI views,
  and the part of the report builder that creates brushes on the UI thread.
- `Model_ReportingPreviewModuleCard` 57.3% → 75.4%: every numeric and every date sort key now has a
  data-driven ascending/descending test, and the display state (`ShowsSummaryTable`, the two visibility
  properties, `RecordCount`, `HasDetailSectionNote`), `SetAllColumnsIncluded`, `ResetOptionsToDefaults` and
  the sort-direction radio properties are asserted.
- `Service_ReportingSettings` 0% → 98.1%: what it reads back, the fallbacks for a stored value that cannot be
  parsed, the short-circuit when the first write fails, the serialised module preferences, and the PDF folder
  being trimmed or rejected.
- `Service_Reporting.NormalizePONumber` gained a theory over every stored PO shape: bare digits, padded
  digits, an existing `PO-` prefix, a lettered part number, and "Customer Supplied".
- `ViewModel_Reporting_Main` 52.2% → 60.6%: the availability command's success, nothing-recorded and
  unreachable paths; the report command's load-failure, totals-failure and nothing-ticked paths; and the
  row-display-mode flags.
- The report command's happy path stays out of unit tests on purpose: building a preview card creates a
  `SolidColorBrush`, which needs the UI thread, so that path belongs to the WinUI surface.

## 2026-12-12 - New-code coverage clears the gate, module by module

- The failing condition was `new_coverage` at 69.9%: 92 of the 303 lines in the new-code period were
  uncovered, and almost all of them were the previous refactor's churn rather than new behaviour.
- **Module_Settings**: the five hubs' footer actions (`Save`, `Reset`, `Cancel`, `Back`, `Next`) are now
  exercised. They are the targets of the view code-behind handlers and no test had ever called them.
  Added test files for the Dunnage navigation hub and the Reporting navigation hub; the Receiving,
  Dunnage and Volvo hub tests gained the same footer test.
- **Module_Receiving**: the batch window's settings-backed labels and the three source-mode texts are
  asserted against `ReceivingSettingsDefaults`. Validation gained the number-field-holds-text block,
  the unreachable-location lookup and the location-without-exact-match block. The batch report asserts
  its five labels, its build-failure text and the PDF and print failure statuses. The report builder
  gained the Over balance case (Short was already covered). The label-data stub and the package-type
  step now have contract tests.
- **Module_Core**: the workstation computer-name fallback and the startup lifecycle's label-data guard.
- **Module_ShipRec_Tools**: the material-availability field settings fall back to the catalog defaults
  when nothing is stored.
- The suite went from 2516 to **2546 passed**, with the same 292 database-dependent skips.
- Test project: `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` stops `CsWinRT1030` warning on every
  generic collection that reaches generated marshalling code, and two collection expressions are typed
  `List<T>` instead of the interface to clear `CsWinRT1032`.
- Removed two duplicated null guards in the `View_Receiving_Workflow` constructor; they repeated checks
  made nine lines above them.
- SonarQube: the seven `S2325` findings on the batch window's labels are false positives (`{x:Bind}`
  and the dialog code-behind both need an instance property), so they are marked as such, with the
  reason recorded in [Application-Conventions.md](./Application-Conventions.md).
- Result: `new_coverage` 97.8% with no new violations, so the gate is OK. Six uncovered lines remain and
  are not reachable from a unit test: two window-construction paths, the hotkey registration that needs
  a live HWND, the edit-mode "no skids" branch that the command's `CanExecute` already prevents, and
  the Dunnage change-type dialog's constructor guard.

## 2026-12-12 - SonarQube is the only analyzer, and its scope is the application

- Removed `Roslynator.Analyzers` from the application project and `Directory.Build.props` now sets
  `EnableNETAnalyzers=false`, so no analyzer competes with SonarQube for C# findings. Compiler warnings
  and errors are unchanged.
- `.editorconfig` is formatting and naming only: every `dotnet_diagnostic.*` severity key and the whole
  Roslynator section are gone. `.markdownlint.json` was deleted, so markdownlint no longer applies.
- Added `SonarQube.Analysis.xml` as the analysis scope and wired it into `Invoke-SonarScan.ps1` with
  `/s:`. Only the application project is analysed; the docs site, spec-kit scaffolding, `Database/`
  tooling, `tools/` and `MTM_Database_Deployment` are excluded.
- `.sonarqube/` is gitignored and its previously committed scanner output was untracked. A scan no
  longer dirties the working tree.
- The scan script now builds the test project before `dotnet test --no-build`; pinning the application
  assembly to a stale copy made the coverage import fail once source lines moved.

## 2026-12-10 - CI, artifact hygiene, and analyzer signal

- Added `.github/workflows/ci.yml`: build the solution, build and run the test project, run the
  convention guards, audit vulnerable packages, and publish a Trivy sweep.
- Made the printable-area rules one pure helper (`Helper_PrinterGeometry`) shared by the print path and
  the preview path, which had duplicated them. The three media the app prints on — 8.5 x 11, 6 x 4
  thermal labels and 8.5 x 11 thick label stock — are now exercised with fake driver numbers in 11
  unit tests, both driver units included.
- The two label-geometry probes now skip, naming the observed area, when the installed driver reports
  geometry for media the app never prints on. The suite went from 2415 passed / 2 failed / 290 skipped
  to **2426 passed / 0 failed / 292 skipped**.
- Removed `msbuild.binlog` from the index; `*.binlog` is ignored, so logs belong under `artifacts/`.
- `.gitignore` now keeps `.vscode/` ignored but shares `.vscode/extensions.json`, so the recommended
  extensions travel with the repository.
- `CA1062` is suppressed with its measurement recorded beside it: enabling it raised 352 warnings.
  The build now reports 36 warnings (20 `RCS1077`, 12 `RCS1146`, 4 `RCS1213`).
- Regenerated the agent toolkit book through its own scripts (`build-facts.py`, `build-pages.py`):
  `dotnet` plugin documented at 0.2.6, `dotnet-breaking-changes` skill added, entry counts and nav
  updated. `check-drift.py` now reports no missing, versioned or count drift; 107 entries remain listed
  as stale only because twelve plugins the book documents are not installed on this machine.
- Added [package-upgrade-plan.md](./package-upgrade-plan.md) covering Roslynator 5.0.1, MediatR 15,
  MySql.Data 26.10, Microsoft.Data.SqlClient 8 and the CommunityToolkit split, with a restore probe
  showing the unlisted toolkit package still resolves by exact version.

## 2026-12-10 - Developer toolchain audit

- Corrected ten `dotnet_diagnostic. <ID>.severity` keys in `.editorconfig` that had a space after the
  dot and were therefore ignored by the SDK. Four rules became active: `RCS1075` produced four build
  errors, `CA1062` now produces 352 warnings, and `RCS1146`/`RCS1213` each add a few warnings.
- Repaired the four `RCS1075` sites by writing the exception to `System.Diagnostics.Debug` in
  `ViewModel_Reprint_Volvo`, `ViewModel_Reprint_Dunnage`, and `ViewModel_Shared_PrintSavedLabels`
  (two sites). Behaviour is unchanged; the exception is no longer discarded silently.
- Untracked five generated `SProd Offic*.jpg` files from the repository root, which broke the build
  with `MSB3030` once they were deleted (`ea297f96`).
- Added C# Dev Kit 11.15.36 and the MySQL client extension; installed Trivy 0.77.0.
- Added [developer-toolchain-inventory.md](./developer-toolchain-inventory.md),
  [developer-toolchain-compatibility.md](./developer-toolchain-compatibility.md),
  [developer-toolchain-setup.md](./developer-toolchain-setup.md), and
  `tools/development/Test-DeveloperToolchain.ps1`.
- Corrected stale framework facts in `.serena/project.yml` and the `tech_stack`/`suggested_commands`
  memories (`.NET 8`/`C# 12`/WASDK 1.6/MySqlConnector, and a `dotnet test *.slnx` command that cannot
  run the tests).

## 2026-12-10 - The shell hands every print to one preview

- `MainWindow` lost its Overlay button and the shell action bar lost the slot behind it; the shell now
  carries only the modes a page really owns. The window's own handle stays the parent every print preview
  opens against.
- Eighteen surfaces now print through one control and one preview window. Before this change the shell's
  footer buttons, the finish page, the reprint pages and four tools each opened a browser, an HTML page or a
  LABELVIEW file; none of them do now.
- Feature: the unified print refactor (T126).

## 2026-12-01 - Private field naming

- Renamed 8 private static fields to `s_camelCase` in `App.xaml.cs` (`ShutdownTimeout`),
  `MainWindow.Search.cs` (`_navRoutes`, `_searchDestinations`, `_searchCommandDestinations`,
  `_searchDestinationsByKey`, `_searchCommandNames`), and `MainWindow.xaml.cs` (`_settingsRoutes`,
  `ModuleAccentMap`).
- Cross-file references inside the `MainWindow` partial class were renamed in every file of the
  class, and the two reflection field names in
  `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/Services/SearchDestinationCatalogTests.cs`
  were updated in the same change.
- Source: `convention-violations.json` rule `naming.static-field-s`, applied by spec
  `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 2 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - Test method names

- Renamed all 455 test methods reported by `naming.test-method` to the three-part form. 422 were renamed to `Method_ShouldResult_WhenCondition` with the condition read out of the arrange block; the rest use the scope form (`_ForEachTwoSegmentLocation`, `_ForEachExpression`, `_ForEachStoredValue`) because the test is parameterless or data-driven and has no condition to state.
- Renames touched test declarations only, plus one `nameof(...)` reference inside `Service_ErrorHandlerTests`. No production file changed. Test count is unchanged at 1639 passed / 274 skipped.
- `MTM_Receiving_Application.Tests/README.md` previously documented the wrong order (`MethodName_Scenario_ExpectedBehavior`), which is how two-part and result-last names kept being written. That section now documents the enforced shape and the two accepted third-part forms.
- Source: `convention-violations.json` rule `naming.test-method`, applied by spec `013-convention-test-method-names`. Rule added to `.github/instructions/testing/testing-strategy.instructions.md`.
## 2026-12-01 - Type ramp

- Added `Module_Core/Themes/TypeRamp.xaml`: 20 `x:Double` rungs named for role, one per distinct size in use, merged in `App.xaml` after `ModuleAccentBrushes.xaml`.
- Converted **320** numeric sizes to rung references — the 313 rows the scan reported plus 7 inside `Style` `Setter` elements, which the rule never counted because it reads attributes only. Two of the 313 belonged to `View_Reporting_PreviewDialog.xaml`, deleted in spec 010, so 313 live sites remained.
- Every rung holds exactly the number it replaced, proven site by site: 313 of 313 equal, 0 mismatches. No element renders at a different size, which is why no screenshot comparison was needed to be safe.
- `MTM_Database_Deployment` is a standalone `WinExe` with no reference to the main application. Its csproj now compiles the same `TypeRamp.xaml` source under the logical path `Themes\TypeRamp.xaml` and its `App.xaml` merges `ms-appx:///Themes/TypeRamp.xaml`, so there is one ramp rather than a copy that drifts.
- New guard: `.github/instructions/architecture/xaml-typography.instructions.md` (`applyTo: '**/*.xaml'`). The rule was previously unstated in any instruction file, which is how twenty ad-hoc sizes accumulated.
- Source: `convention-violations.json` rule `xaml.no-raw-fontsize`, applied by spec `014-convention-type-ramp`. Build 0 errors / 0 warnings; suite unchanged at 1639 passed.
## 2026-12-01 - Spacing scale

- Normalized **584** off-scale spacing components across 109 XAML files onto the ladder `0, 4, 8, 12, 16, 24, 32, 40, 48`. 547 of the 572 reported rows are resolved; 19 belonged to files deleted in spec 010; 6 are pane-gutter geometry left as accepted deviations by the repository owner's decision.
- Added `Module_Core/Themes/Spacing.xaml` with six spacing doubles and three thickness tokens, merged in `App.xaml`; the 20 densest files now name a token instead of a bare number (448 token references).
- This is the first spec in the series that changes rendering. `Spacing="6"` became `8`, `Padding="12,10"` became `12,12`, and `Margin="0,0,0,6"` became `0,0,0,8`. Screenshot comparison per module is outstanding — see the concerns recorded on the spec.
- One test was coupled to the vertical component of the divider margin (`Margin="8,6,8,0"`). It now asserts the horizontal rhythm by pattern, so a future spacing change cannot break it for the wrong reason.
- Two defects were found in this spec's own research table and corrected: the scan does **not** allow 80, and 224/256 are not on the ladder. The allowed set was then re-derived empirically.
- Source: `convention-violations.json` rule `xaml.spacing-scale`, applied by spec `015-convention-spacing-scale`. Build 0 errors / 0 warnings; suite unchanged at 1639 passed.
## 2026-12-01 - Theme resources for colours

- Moved all **20** live colour literals out of pages, dialogs, and windows. Eight became the overlay family in `Module_Core/Themes/OverlayScrims.xaml` (scrims, hover, pressed, stroke, and the shell header chrome), ten became the theme-neutral `Module_Core/Themes/ChartPalette.xaml`, one became `{ThemeResource SystemFillColorCriticalBrush}`, and one became `{ThemeResource TextOnAccentFillColorPrimaryBrush}`.
- A chart series reads its colour with `StaticResource`, not `ThemeResource`. A series that changes colour when the user switches theme cannot be compared across screenshots, so the palette is intentionally theme-neutral while everything else is theme-aware.
- The two `PaneDisplayMode="Left"` sites are recorded as accepted deviations rather than converted: the shell pane and the settings window pin the pane so the navigation does not change shape at the same window width. Each site now carries an inline rationale, and the decision is in `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`.
- The ninth reported row belonged to `View_Reporting_PreviewDialog.xaml`, deleted by spec 010.
- Source: `convention-violations.json` rules `xaml.themeresource-colours` and `xaml.pane-display-auto`, applied by spec `016-convention-theme-resources`. Build 0 errors / 0 warnings.
