<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-10: ## 2026-12-01 - Removed the superseded preview dialog
[DOC-META-END]
-->

# Change Log

## 2026-12-01 - Removed the superseded preview dialog

- Deleted `View_Reporting_PreviewDialog.xaml` and its code-behind. The live preview surface is `View_Reporting_PreviewPage`, registered in the DI file and created by `View_Reporting_Main`.
- Historical `docs/FeatureUpdates` records still name the old file and are left as written, because they record what happened at the time.
- Source: `cleanup-findings.json` `unused-type` row, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Convention remediation (specs 012, 014, 015, 016)

- `xaml.spacing-scale`: 40 finding(s) resolved.
- `xaml.no-raw-fontsize`: 7 finding(s) resolved.
- `mvvm.thin-codebehind`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
