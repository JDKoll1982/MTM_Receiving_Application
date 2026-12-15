<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-15
- Quick TOC:
  - Line 14-17: ## 2026-12-07 - Mini non-inventoried label path field
  - Line 18-23: ## 2026-12-01 - Removed one orphaned step handler
[DOC-META-END]
-->

# Change Log

## 2026-12-15 - Waitlist Names row actions and quick filters

- Right-click a Waitlist Names row to check or uncheck every part in its category, show only that category, hide that category, show all categories, or check/uncheck all visible rows. The same menu is available from the waitlist name text box.
- Added a **Waitlist items only** toggle, an active-filter summary with a **Clear filters** button, and a count that shows how many of the total parts are visible. Hidden categories stay recoverable from the toolbar even when no rows remain visible.
- Files: `Views/View_Settings_Dunnage_WaitlistNames.xaml` and code-behind,
  `ViewModels/ViewModel_Settings_Dunnage_WaitlistNames.cs`.
- Tests: `ViewModel_Settings_Dunnage_WaitlistNamesTests` covers category check, hide/show/clear, waitlist-only filtering, and checking only visible rows.

## 2026-12-15 - Waitlist Names settings page

- Added a **Waitlist Names** card to the Non-Inventoried Labels Settings hub and a new page that lists every dunnage part in a searchable, editable table: Category, Part ID, Waitlist Name and a Waitlist Item checkbox.
- Search matches category, part ID and waitlist name. Edits are saved in one operation with a Save Changes button; only changed rows are written.
- A checked row requires a unique waitlist name (up to 100 characters) shared across waitlist items.
- Files: `Views/View_Settings_Dunnage_WaitlistNames.xaml`, `ViewModels/ViewModel_Settings_Dunnage_WaitlistNames.cs`, `Models/Model_Settings_Dunnage_WaitlistNameRow.cs`, `Views/View_Settings_Dunnage_CategoryHub.xaml`, `ViewModels/ViewModel_Settings_Dunnage_CategoryHub.cs`.

## 2026-12-07 - Master Label field

- The Dunnage label paths page gains a `Master Label` field with `Browse...`, stored at user scope under `Dunnage.UserLabels` / `MasterLabelPath`, with the system fallback `Dunnage.Labels.MasterDunnageLabelPath`.
- An empty value saves; a non-empty value must be an existing `.lbl` file.
- Feature: `specs/019-master-label-print`.
## 2026-12-07 - Mini non-inventoried label path field

- The label path page gained a `Mini Non-Inventoried Label` field with its own Browse button, loaded and saved with the main path. It writes `Dunnage.UserLabels/MiniDunnageLabelPath`, which the Dunnage `Print Mini Label` action reads.

## 2026-12-01 - Removed one orphaned step handler

- Deleted `OnStepClicked` from `View_Settings_Dunnage_WorkflowHub`. The markup wires `OnStep0Clicked` through `OnStep5Clicked`, so only the generic fallback was orphaned.
- Source: under-reported sibling of a `cleanup-findings.json` `unused-member` row, applied by spec `010-convention-dead-code-removal`.


## 2026-12-01 - Convention remediation (specs 012, 014, 015)

- `xaml.spacing-scale`: 35 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `mvvm.thin-codebehind`: 6 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
