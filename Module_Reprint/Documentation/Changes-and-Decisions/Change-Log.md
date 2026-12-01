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

- Renamed 1 private field to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Convention remediation (specs 008, 011, 012, 014, 015, 016)

- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `xaml.spacing-scale`: 11 finding(s) resolved.
- `mvvm.thin-codebehind`: 3 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.
- `naming.static-field-s`: 1 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
