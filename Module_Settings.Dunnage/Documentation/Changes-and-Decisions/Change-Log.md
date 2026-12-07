<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-07
- Quick TOC:
  - Line 14-17: ## 2026-12-07 - Mini non-inventoried label path field
  - Line 18-23: ## 2026-12-01 - Removed one orphaned step handler
[DOC-META-END]
-->

# Change Log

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
