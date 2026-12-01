# Module_Settings.Core — Decisions

Last Updated: 2026-12-01

## 2026-12-01 — The settings window pins its navigation pane

**Decision:** `View_Settings_CoreWindow.xaml` keeps `PaneDisplayMode="Left"`. The convention rule
`xaml.pane-display-auto` reports this as a violation; it is recorded here as an accepted deviation.

**Why:** this window mirrors the shell's navigation pane so that moving between the shell and the
settings drill-down does not shift the navigation position. With `Auto`, the settings window would
collapse its pane to a top strip on a narrow window while the shell behind it stayed open, so the
same navigation would appear in two different shapes at the same window width.

The shell's own `NavView` in `MainWindow.xaml` makes the same choice for the same reason and carries
the same comment.

**Consequence:** the rule will keep reporting these two sites. That is intended — the scan reports a
candidate, and an accepted deviation is recorded rather than the code being bent to satisfy it. Any
*third* `PaneDisplayMode` violation should be treated as a real finding until it has its own entry
here.
