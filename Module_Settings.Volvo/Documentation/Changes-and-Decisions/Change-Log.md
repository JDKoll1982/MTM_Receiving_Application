<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-07
- Quick TOC:
  - Line 14-17: ## 2026-12-07 - Mini Volvo label path field
  - Line 18-23: ## 2026-12-01 - Removed six orphaned step handlers
[DOC-META-END]
-->

# Change Log

## 2026-12-07 - Master Label field

- The Volvo label paths page gains a `Master Label` field with `Browse...`, stored at user scope under `Volvo.UserLabels` / `MasterLabelPath`, with the system fallback `Volvo.Labels.MasterVolvoLabelPath`.
- An empty value saves; a non-empty value must be an existing `.lbl` file.
- Feature: `specs/019-master-label-print`.
## 2026-12-07 - Mini Volvo label path field

- The label path page gained a `Mini Volvo Label` field with its own Browse button, loaded and saved with the main path. It writes `Volvo.UserLabels/MiniVolvoLabelPath`, which the Volvo `Print Mini Label` action reads.

## 2026-12-01 - Removed six orphaned step handlers

- Deleted `OnStep2Clicked` through `OnStep6Clicked` and `OnStepClicked` from `View_Settings_Volvo_WorkflowHub`. The markup wires only `OnStep0Clicked` and `OnStep1Clicked`.
- Source: `cleanup-findings.json` `unused-member` row plus four siblings the scan under-reported, applied by spec `010-convention-dead-code-removal`.


## 2026-12-01 - Convention remediation (specs 012, 014, 015)

- `xaml.spacing-scale`: 9 finding(s) resolved.
- `mvvm.thin-codebehind`: 4 finding(s) resolved.
- `xaml.no-raw-fontsize`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
