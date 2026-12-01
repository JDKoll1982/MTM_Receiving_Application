<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-10: ## 2026-12-01 - Removed four orphaned step handlers
[DOC-META-END]
-->

# Change Log

## 2026-12-01 - Removed four orphaned step handlers

- Deleted `OnStep2Clicked`, `OnStep3Clicked`, `OnStep4Clicked` and `OnStepClicked` from `View_Settings_Reporting_WorkflowHub`. The markup wires only `OnStep0Clicked` and `OnStep1Clicked`.
- Source: under-reported sibling of a `cleanup-findings.json` `unused-member` row, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Convention remediation (specs 012, 014, 015)

- `xaml.spacing-scale`: 4 finding(s) resolved.
- `xaml.no-raw-fontsize`: 2 finding(s) resolved.
- `mvvm.thin-codebehind`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
