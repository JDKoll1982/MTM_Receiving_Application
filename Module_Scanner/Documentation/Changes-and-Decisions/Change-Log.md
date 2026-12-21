<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-21
- Quick TOC:
  - Line 22-34: ## 2026-12-21 - Scanner workbench and settings use layered cards and grouped controls
  - Line 35-47: ## 2026-12-21 - The History page and its tab are removed
  - Line 48-55: ## 2026-12-14 - The stock-location picker accepts math quantities
  - Line 56-64: ## 2026-12-14 - The focused editor row is highlighted
  - Line 65-74: ## 2026-12-14 - Scanner service listeners detach when the page unloads
  - Line 75-78: ## 2026-12-11 - Scanner history filters by the shared date flyout
  - Line 79-88: ## 2026-12-11 - Select All / Select None ticks the boxes in the location-range picker
  - Line 89-94: ## 2026-12-01 - Private field naming
  - Line 95-100: ## 2026-12-01 - Part-number padding read through one shared parser
  - Line 101-114: ## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-21 - Scanner workbench and settings use layered cards and grouped controls

- **The scanner pages follow the Fluent surface hierarchy.** The module host sets a base surface
  behind a compact segmented toolbar; the workbench entry row, table card with its own header strip
  and empty state, footer action card, Settings master/detail cards, default-profile indicator,
  grouped profile fields and primary Save action all use theme-aware card resources.
- **The shared lookup control has a trailing glyph slot and tighter label spacing.** Location mode
  shows the pin glyph; the scanner view binds the glyph to the lookup mode. Files:
  `Views/View_Scanner_Main.xaml`, `Views/View_Scanner_Workbench.xaml`,
  `Views/View_Scanner_Settings.xaml`, `ViewModels/ViewModel_Scanner_Workbench.cs`,
  `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml`,
  `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml.cs`.

## 2026-12-21 - The History page and its tab are removed

- **Scanner now shows only Workbench and Settings.** The History tab, its host, page, view model,
  navigation entry and DI registrations were removed. The History workflow service methods and
  query models remain for callers that still query completed sessions.
- Files: `Views/View_Scanner_Main.xaml`, `Views/View_Scanner_Main.xaml.cs`,
  `ViewModels/ViewModel_Scanner_Main.cs`, `Contracts/IService_ScannerNavigation.cs`,
  `Services/Service_ScannerNavigation.cs`, `Models/Enum_ScannerPage.cs`,
  `ViewModels/ViewModel_Scanner_Workbench.cs`, `ViewModels/ViewModel_Scanner_Settings.cs`,
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Removed files: `Views/View_Scanner_History.xaml`, `Views/View_Scanner_History.xaml.cs`,
  `ViewModels/ViewModel_Scanner_History.cs`.

## 2026-12-14 - The stock-location picker accepts math quantities

- **The modal Qty box is the shared math quantity box.** The stock-locations and parts-at-location
  picker rows now use `Control_Shared_MathQuantityTextBox`, so entries such as `4590+3930` reduce
  to a whole number and the modal validates the evaluated quantity against on-hand stock.
- Files: `Views/View_Scanner_Workbench.xaml.cs`.
- Tests: existing scanner and convention suites pass.

## 2026-12-14 - The focused editor row is highlighted

- **A row shows which line is being edited.** When focus enters the row's To or Qty textbox, the
  whole row gets a translucent accent-tinted background and accent border at 30% opacity; leaving
  both clears it and moving between rows moves the highlight. The overlay ignores pointer input so
  editing is unchanged.
- Files: `Models/Model_ScannerBatchItem.cs`, `Views/View_Scanner_Workbench.xaml`,
  `Views/View_Scanner_Workbench.xaml.cs`.

## 2026-12-14 - Scanner service listeners detach when the page unloads

- **A superseded scanner page no longer keeps receiving service events.** The host view model now
  detaches its navigation-service listener on page unload, and the workbench detaches the automation
  execution listener as well as the hotkey while deactivated. Navigating away and back cannot leave
  two copies reacting to the same service change.
- Files: `ViewModels/ViewModel_Scanner_Main.cs`, `Views/View_Scanner_Main.xaml.cs`,
  `ViewModels/ViewModel_Scanner_Workbench.cs`.
- Tests: `ViewModel_Scanner_WorkbenchTests.Deactivate_ShouldIgnoreAutomationChanges_WhenDeactivated`.

## 2026-12-11 - Scanner history filters by the shared date flyout

- The From and To boxes on the history ribbon are one Date Range button opening the shared flyout, applied
  through `RefreshHistoryCommand`. The ribbon keeps its Status choice, refresh, clear and help.
## 2026-12-11 - Select All / Select None ticks the boxes in the location-range picker

- The parts-by-location picker builds its rows control by control, so its check boxes had no link back from the
  row: `Select All` set `StockPickRow.IsChecked`, the boxes stayed where they were, and the second click (labelled
  `Select None`) appeared to do nothing. Each box is now kept beside its row and set with it.
- Both picker toggles also read their direction from the rows at the moment of the click, so a row ticked by hand
  cannot leave the button offering the wrong action.
- Files: `Views/View_Scanner_Workbench.xaml.cs`.
- No test: the defect is in hand-built UI plumbing, which the suite has no harness for.

## 2026-12-01 - Private field naming

- Renamed 6 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Part-number padding read through one shared parser

- `View_Scanner_Workbench` now hands the stored padding JSON to `Model_SharedLookupPrefixPaddingRule.ParseMany` instead of deserialising and re-projecting it locally.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.


## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015, 016)

- `xaml.spacing-scale`: 14 finding(s) resolved.
- `xaml.no-raw-fontsize`: 13 finding(s) resolved.
- `naming.static-field-s`: 6 finding(s) resolved.
- `mvvm.thin-codebehind`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
