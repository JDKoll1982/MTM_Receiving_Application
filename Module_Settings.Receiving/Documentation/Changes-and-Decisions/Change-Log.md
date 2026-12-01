# Change Log

Last Updated: 2026-12-01

## 2026-12-01 - Convention remediation (specs 012, 014, 015)

- `xaml.spacing-scale`: 43 finding(s) resolved.
- `xaml.no-raw-fontsize`: 30 finding(s) resolved.
- `mvvm.thin-codebehind`: 7 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
