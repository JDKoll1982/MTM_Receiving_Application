<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-11
- Quick TOC:
  - Line 17-19: ## 2026-12-11 - Scanner history filters by the shared date flyout
  - Line 21-29: ## 2026-12-11 - Select All / Select None ticks the boxes in the location-range picker
  - Line 31-35: ## 2026-12-01 - Private field naming
  - Line 37-41: ## 2026-12-01 - Part-number padding read through one shared parser
  - Line 43-55: ## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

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
