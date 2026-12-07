<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 13-19: ## 2026-12-04 - Date range flyout on the shared control
[DOC-META-END]
-->

# Change Log

## 2026-12-07 - Print Master Label

- New `Print Master Label` action on the completion label panel. It opens the shared master label dialog with the signed-in operator's current Receiving rows, after resolving the master label path (footer button, user key, system fallback).
- `ResetLabelDataAsync` now clears that operator's Receiving master labels after the label queue clear succeeds; its clear-everything form clears every operator's Receiving master rows. The existing Admin/Developer gate is unchanged.
- Feature: `specs/019-master-label-print`.

## 2026-12-04 - Date range flyout on the shared control

- The filter-date flyout in `View_Receiving_EditMode` now hosts `Control_Shared_DateRangeFlyout` instead of its own copy of the pickers.
- The five preset buttons moved into `PresetContent` and sit in an `Auto`/`*` grid, so the row spans the popup edge to edge while each button keeps its natural width.
- The start and end boxes now stretch to the popup width and line up with the preset row and the `Apply Date Range` button; `to` stays centred between them.
- Behaviour unchanged: the same commands, labels, active-button backgrounds, and placeholders are bound, and the flyout still closes when a range is applied.

## 2026-12-01 - Private field naming

- Renamed 25 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 41 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - Removed three dead members

- Deleted `ViewModel_Receiving_EditMode.CanReprintFromHistory` and `TryLoadFromDefaultLabelDataAsync`, neither of which had a caller.
- Deleted the `_currentLabelDataPath` field, which only the removed method read.
- Deleted `ViewModel_Settings_Receiving_UserPreferences.ReplaceVendorVariableMappings` and `DeserializeVendorVariableMappings`, plus `CreateDefaultVendorVariableMapping` which only the latter used.
- Source: `cleanup-findings.json` `unused-member` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Six async void conversions - Module_Receiving part

- Converted `ViewModel_Receiving_POEntry.InitializeAsync` from `async void` to `async Task`. Its one caller is the constructor, which now discards explicitly with `_ = InitializeAsync();`; the method keeps its own `catch`, so nothing escapes to the synchronization context.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.

## 2026-12-01 - Part-number rules moved out of view code

- Moved the canonical PO-number rule out of `View_Receiving_ManualEntry` into `Helper_ReceivingPoNumber.FormatCanonical`, with tests for the zero-padding, the `PO-`/`PO` prefix, the blanket `B` suffix, and the unrecognised shapes.
- Moved the part-padding settings load out of `View_Receiving_EditMode`, `View_Receiving_POEntry` and `View_Receiving_ManualEntry` into the view models, which now call the one shared parser.
- Replaced the duplicated "resolved value unless blank, else formatted, trimmed" rule in the edit-mode lookup handlers with `Model_SharedLookupValidationResult.CanonicalValue`.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.

## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 92 finding(s) resolved.
- `xaml.no-raw-fontsize`: 49 finding(s) resolved.
- `layout.file-scoped-namespace`: 41 finding(s) resolved.
- `naming.static-field-s`: 25 finding(s) resolved.
- `mvvm.thin-codebehind`: 14 finding(s) resolved.
- `async.no-async-void`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
