# Implementation Plan: Convention Cleanup 7 — A Text Size Ramp

## Summary

Create one resource dictionary (`Module_Core/Themes/TypeRamp.xaml`) holding one `x:Double` per
distinct text size in use, named by role; then replace 315 numeric `FontSize` attributes across 70
files with `{StaticResource …}`. Every rung's value equals the number it replaces, so the shipped
rendering is unchanged and the only thing that moves is where the number lives.

## Project Structure

| Area | Files | Role in this plan |
| --- | --- | --- |
| `Module_Core/Themes/TypeRamp.xaml` | new | the only file allowed to hold a numeric text size |
| `App.xaml` | 1 | merge the ramp next to `MaterialIcons.xaml` and `ModuleAccentBrushes.xaml` |
| `MTM_Database_Deployment/MainWindow.xaml` | 1 | 12 values, and check whether it needs its own merge |
| `MainWindow.xaml` | 1 | 16 values |
| `Module_ShipRec_Tools/Views/` | 11 files | 62 values |
| `Module_Dunnage/Views/` | 11 files | 61 values |
| `Module_Receiving/Views/` | 12 files | 46 values |
| `Module_Settings.Receiving/Views/` | 4 files | 30 values |
| `Module_Settings.Dunnage/Views/` | 3 files | 18 values |
| `Module_ShipRec_Tools/Dialogs/` | 4 files | 7 values |
| `Module_Settings.Core/Views/` | 4 files | 21 values |
| `Module_Settings.Volvo/Views/` | 1 file | 2 values |
| `Module_Settings.Reporting/Views/` | 1 file | 2 values |
| `Module_Shared/Views/` | 5 files | 10 values |
| `Module_Reconciliation/Views/` | 2 files | 12 values |
| `Module_Reporting/Views/` | 3 files | 7 values |
| `Module_Reprint/Views/` | 2 files | 12 values |
| `Module_Scanner/Views/` | 3 files | 13 values |
| `Module_Volvo/Views/` | 3 files | 3 values |

## States

| Surface | Before | After |
| --- | --- | --- |
| A page's text size | `FontSize="16"` | `FontSize="{StaticResource FontSizeEmphasis}"` |
| Where a size value lives | 70 files | `TypeRamp.xaml` |
| Rendered pixel size | 16 | 16 |
| Number of distinct rungs | 20 ad-hoc literals | 20 named rungs (see `research.md`) |
| Theme switch | unchanged | unchanged — the rung is theme-neutral |

## Screens

No visual change by design, which is the acceptance bar: the same page renders the same size. The
screens that need a deliberate before/after check are the ones with the most conversions, because
a single missed resource reference throws `XamlParseException` at load:

- `MainWindow` (the shell, 16 values) — it is the first page to load, so a bad reference fails
  immediately.
- `View_Dunnage_QuickAddTypeDialog`, `View_Settings_Receiving_UserPreferences`,
  `View_Tool_ReceivingAnalyticsApp`, `View_Tool_ReceivingAnalytics` — 15, 15, 15, 12 values each.
- `View_Receiving_Review` and `View_ReconciliationMain` — 11 each.
- `View_Reprint_Main` — 10 values, including the ones inside `Style` `Setter`s if present.
- `MTM_Database_Deployment/MainWindow.xaml` — 12 values, and a separate `Application` context, so
  a missing merge shows up here and nowhere else.

## Constitution Check

- **MVVM flow** — untouched; resources only.
- **`x:Bind` only** — untouched; `StaticResource` is a markup extension, not a binding mode.
- **`x:Bind` / `{Binding}` rule** — this spec introduces no `{Binding}`.
- **MySQL / Infor Visual / DAO** — untouched.
- **Documentation duty** — FR-007; the ramp table and its role names are documentation as much as
  code, so the module docs carry the table too.
- **Theme resource rule (`xaml.themeresource-colours`)** — a `StaticResource` to a theme-neutral
  `x:Double` is correct here; a `ThemeResource` is for a brush whose value changes with theme, and
  a text size does not. Do not "fix" this spec later by switching the rung to `ThemeResource`.

### Complexity Tracking

One new file and one new concept (a named rung). The alternative — 20 numeric literals scattered
across 70 files — is the status quo this spec removes, so complexity strictly falls.

## Sequencing

1. Build the ramp (`research.md` table) and merge it. Build with an empty consumer set to prove the
   dictionary parses and resolves.
2. Convert `MainWindow.xaml` — the shell proves the merge at app start.
3. Convert `MTM_Database_Deployment/MainWindow.xaml` — proves the second application context.
4. Convert the five highest-count module files.
5. Convert the remaining files, module by module, building after each module.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A rung is renamed and a page keeps the old name | Search `rg "FontSize[A-Z]" --glob "*.xaml"` for names not in `TypeRamp.xaml` before building |
| `StaticResource` throws at load, not at build | Launch the app after each module phase; the shell load covers the merge, the module launch covers the page |
| A conversion quietly changes a value | SC-004 scripted check: rung value must equal the replaced integer |
| A second `Application` (the deployment tool) cannot see the ramp | Merge the dictionary in that window's own resources; verify by launching it |
| The `Style` `Setter` case is missed because it is not an attribute on an element | `rg 'Property="FontSize"' --glob "*.xaml"` finds every setter |
| A `ThemeResource` refactor is attempted later "for consistency" | Recorded in the Constitution Check: a size is not a theme value, `StaticResource` is right |
