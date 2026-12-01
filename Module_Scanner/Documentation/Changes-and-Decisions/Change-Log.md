<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 7-9: ## 2026-12-01 - Private field naming
[DOC-META-END]
-->

# Change Log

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
