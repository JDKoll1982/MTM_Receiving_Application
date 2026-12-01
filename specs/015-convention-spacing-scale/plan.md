# Implementation Plan: Convention Cleanup 8 — Spacing Is On The Scale

## Summary

Normalize 572 spacing values across 113 files to the 4-epx scale, using the nearest-allowed mapping
in `research.md`, and add a token dictionary so new layouts snap instead of inventing. Unlike the
type-ramp spec, this one **does** change rendering — by one or two epx per site — so every module
gets a before/after visual pass and any deliberate departure from the mapping is recorded.

## Project Structure

| Area | Violations | Notes |
| --- | --- | --- |
| `Module_ShipRec_Tools/**/*.xaml` | 114 | largest area; four analytics views carry most of it |
| `Module_Receiving/**/*.xaml` | 92 | dense data grids |
| `Module_Dunnage/**/*.xaml` | 64 | dialogs and views |
| `Module_Settings.Receiving`, `Module_Settings.Core`, `Module_Settings.Dunnage`, `Module_Settings.Volvo`, `Module_Settings.Reporting`, `Module_Settings.Reconciliation` | 129 | consistency here is what makes the settings family look like one app |
| `Module_Reporting` | 40 | |
| `Module_Shared` | 30 | |
| `Module_Reconciliation` | 24 | |
| `MTM_Database_Deployment` | 19 | second project, second window |
| `MainWindow.xaml` | 17 | the shell |
| `Module_Volvo` | 16 | |
| `Module_Scanner` | 14 | |
| `Module_Reprint` | 11 | |
| `Module_Core` | 2 | `Dialog_FuzzySearchPicker` |

## States

| Surface | Before | After |
| --- | --- | --- |
| `Spacing` doubles | 7 ad-hoc values | 6 tokens on the scale |
| Distinct `Thickness` values | 70 | ≤ 25 |
| A header row gap | `Margin="8,6,8,0"` | `Margin="8,8,8,0"` |
| A card padding | `Padding="20"` (84 uses) | `Padding="24"` |
| Pane gutter | `Margin="0,0,260,0"` | `Margin="0,0,256,0"` |
| Visual rhythm | accidental | every gap a scale step |

## Screens

This spec changes pixels, so a visual pass per module is mandatory and is the main risk control.

| Module | Landing page | Two densest pages |
| --- | --- | --- |
| Shell | `MainWindow` | header, nav pane |
| Receiving | `View_Receiving_Workflow` | `View_Receiving_Review`, `View_Receiving_POEntry` |
| Dunnage | `View_Dunnage_WorkflowView` | `View_Dunnage_QuickAddTypeDialog`, `View_Dunnage_PartSelectionView` |
| ShipRec Tools | `View_ShipRecTools_ToolSelection` | `View_Tool_ReceivingAnalyticsApp`, `View_Tool_ReceivingAnalytics` |
| Reconciliation | `View_ReconciliationMain` | its detail panes |
| Reporting | `View_Reporting_Main` | `View_Reporting_PreviewPage` |
| Reprint | `View_Reprint_Main` | the column chooser dialog |
| Scanner | `View_Scanner_Workbench` | `View_Scanner_History` |
| Volvo | `View_Volvo_ShipmentEntry` | history and detail dialogs |
| Settings family (6 modules) | each hub | each category hub |
| Deployment tool | `MTM_Database_Deployment/MainWindow` | the three wizard steps |

## Constitution Check

- **MVVM flow** — untouched; markup only.
- **`x:Bind` only** — untouched.
- **MySQL / Infor Visual / DAO** — untouched.
- **Theme resource rule** — a spacing token is a `StaticResource`; a size does not vary with theme.
  Do not convert these to `ThemeResource`.
- **`ObservableCollection` rebuild rule** — untouched.
- **Documentation duty** — FR-007; the scale table and tokens are documented so the next layout
  snaps.

### Complexity Tracking

One new dictionary and one new vocabulary. The status quo is 70 distinct ad-hoc thicknesses, so
complexity falls sharply even after adding the tokens.

## Sequencing

1. Build `Spacing.xaml`, merge it, build with zero consumers.
2. `MainWindow.xaml` — the shell sets the rhythm every page reads against.
3. Settings family (129 violations, lowest risk, highest visual consistency payoff).
4. `Module_Core` (2), `Module_Reprint` (11), `Module_Scanner` (14), `Module_Volvo` (16).
5. `MTM_Database_Deployment` (19) — the second application.
6. `Module_Reconciliation` (24), `Module_Shared` (30).
7. `Module_Reporting` (40).
8. `Module_Dunnage` (64).
9. `Module_Receiving` (92).
10. `Module_ShipRec_Tools` (114) — last, largest, and its four analytics views are the densest
    markup in the solution.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A one-epx change breaks a fixed-width row and clips a label | Screenshot per module; the densest pages are checked first |
| A pane gutter of 260 becomes 256 and a scrollbar appears | FR-005; record offsets in `research.md` and check the pane at its narrowest window width |
| Rounding 20 → 24 makes a card feel loose | The per-module pass may choose 16 for a specific site; record the site and the reason |
| A `Style` `Setter` is missed | `rg 'Property="(Margin|Padding)"' --glob "*.xaml"` finds every setter |
| Distinct thicknesses stay high because each file invents a compound | FR-004 plus the token list; after normalization, count distinct values — SC-004 catches a miss |
| A developer later types `Padding="18"` again | FR-007 documents the tokens; spec 017 adds the guard test |
