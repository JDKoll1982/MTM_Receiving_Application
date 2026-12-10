# Change Log

Last Updated: 2026-12-10

## 2026-12-10 - The print shortcut is named where the shortcuts are listed

- The Receiving keyboard shortcuts page gained a **Printing** card saying that `Ctrl+P` prints the receipt's
  labels from the finish page through the same action as the print button, and cannot be reassigned. It is
  named beside the reassignable shortcuts rather than offered as one of them (FR-060).
- Feature: `specs/020-unified-print-preview` (T126).

## 2026-12-07 - Master Label field

- The Receiving label paths page gains a `Master Label` field with `Browse...`, stored at user scope under `Receiving.UserLabels` / `MasterLabelPath`, with the system fallback `Receiving.Labels.MasterReceivingLabelPath`.
- An empty value saves; a non-empty value must be an existing `.lbl` file.
- Feature: `specs/019-master-label-print`.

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
