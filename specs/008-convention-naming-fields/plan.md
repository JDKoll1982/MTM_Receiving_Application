# Implementation Plan: Convention Cleanup 1 — Private Field Names

## Summary

Two mechanical renames, no behaviour change. 149 private static fields across 93 files take the
`s_` prefix; 34 `[ObservableProperty]` backing fields in one file take the `_` prefix. Every
rename is confined to the declaring file, because C# forbids referencing a private field from
another type — so a file is the natural unit of work and files are independent of each other.

## Project Structure

- **Production C#** — `Module_Core/` (41 statics), `Module_Receiving/` (25), `Module_Dunnage/`
  (12), `Module_Settings.Core/` (8), `Module_Scanner/` (6), `Module_ShipRec_Tools/` (6),
  `Module_Shared/` (4), `MTM_Database_Deployment/` (2), `MainWindow.Search.cs` (5),
  `MainWindow.xaml.cs` (2), `App.xaml.cs` (1), `Module_Reconciliation/`, `Module_Reprint/`,
  `Module_Settings.*`, `Module_Volvo/`, `Module_Reporting/`, `Infrastructure/`.
- **Test C#** — `MTM_Receiving_Application.Tests/` (35 statics across 25 files).
- **Documentation** — `.github/instructions/languages/csharp.instructions.md` gains the field
  naming rule; the module change logs record it.

## Call paths

No call path changes. Each rename is internal to one type:

| Unit | Field | Generated or observed surface |
| --- | --- | --- |
| `App` | `ShutdownTimeout` → `s_shutdownTimeout` | private only |
| `MainWindow` (partial `MainWindow.Search.cs`, `MainWindow.xaml.cs`) | `_navRoutes`, `_searchDestinations`, `_searchCommandDestinations`, `_searchDestinationsByKey`, `_searchCommandNames`, `_settingsRoutes`, `ModuleAccentMap` → `s_*` | private only; read by the destination catalog and header accent map |
| `ViewModel_DatabaseDeployment` | 34 observable fields → `_*` | **public properties unchanged** — generator strips the underscore |

## States

| Surface | Before | After |
| --- | --- | --- |
| Private static field name | mixed `_name`, `Name` | `s_name` |
| Observable backing field | `name` | `_name` |
| Generated property | `Name` | `Name` (unchanged) |
| Runtime behaviour | — | identical |

## Screens

No screen changes. `MainWindow` header accents and the search destination list read the same
values through renamed private fields, so the rendered result is byte-identical.

## Constitution Check

- **MVVM flow** — untouched. No view model gains or loses a service, DAO, or mediator call.
- **`x:Bind` only** — untouched; no XAML file changes.
- **Stored procedures only for MySQL writes** — untouched; no data access is edited.
- **DAO result pattern** — untouched.
- **`Async` suffix** — untouched; this spec renames fields only.
- **ObservableCollection rebuild rule** — untouched.
- **Documentation duty** — satisfied by FR-006; the instruction file and module change log are
  part of the task list, not an afterthought.

### Complexity Tracking

No complexity added. The only risk is a mechanical rename landing on a name that is already
taken in the same file, which the compiler catches.
