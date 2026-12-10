<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes to the application shell: `App`, `MainWindow`, and their partial files.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 18-30: ## 2026-12-10 - The shell hands every print to one preview
  - Line 32-36: ## 2026-12-01 - File-scoped namespaces
  - Line 38-42: ## 2026-12-01 - Test method names
  - Line 44-50: ## 2026-12-01 - Type ramp
  - Line 52-58: ## 2026-12-01 - Spacing scale
  - Line 60-67: ## 2026-12-01 - Theme resources for colours
[DOC-META-END]
-->

# Change Log — Application Shell

## 2026-12-10 - The shell hands every print to one preview

- `MainWindow` lost its Overlay button and the shell action bar lost the slot behind it; the shell now
  carries only the modes a page really owns. The window's own handle stays the parent every print preview
  opens against.
- Eighteen surfaces now print through one control and one preview window. Before this change the shell's
  footer buttons, the finish page, the reprint pages and four tools each opened a browser, an HTML page or a
  LABELVIEW file; none of them do now.
- Feature: `specs/020-unified-print-preview` (T126).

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
