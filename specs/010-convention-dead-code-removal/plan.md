# Implementation Plan: Convention Cleanup 3 — Dead Code Removal

## Summary

Delete eight verified-dead types (four of them view + view model pairs), ten orphan members, and
four stale title-table string keys. Keep `RemovePartFromShipmentCommandHandler` and record why.
Triage the 101-type "cycle" as a non-defect and record the decision.

Order matters in one place: the settings views must be removed **before** their string keys, or
the title table names a type that no longer exists — harmless but confusing in review.

## Project Structure

| Area | Files touched |
| --- | --- |
| `Module_Core/Converters/` | delete `Converter_EnumToVisibility.cs`, `Converter_LoadNumberToOneBased.cs` |
| `Module_Volvo/Interfaces/` | delete the whole folder — its only three files are all dead |
| `Module_Volvo/ViewModels/` | edit `ViewModel_Volvo_ShipmentEntry.cs` |
| `Module_Reporting/Views/` | delete `View_Reporting_PreviewDialog.xaml` + `.xaml.cs` |
| `Module_Settings.Core/Views/` | delete `View_Settings_Database.*`, `View_Settings_Logging.*`; edit `View_Settings_CoreWindow.xaml.cs` |
| `Module_Settings.Core/ViewModels/` | delete `ViewModel_Settings_Database.cs`, `ViewModel_Settings_Logging.cs` |
| `Module_Settings.Volvo/Views/` | edit `View_Settings_Volvo_WorkflowHub.xaml.cs` |
| `Module_Receiving/ViewModels/` | edit `ViewModel_Receiving_EditMode.cs` |
| `Module_Settings.Receiving/ViewModels/` | edit `ViewModel_Settings_Receiving_UserPreferences.cs` |
| `MTM_Receiving_Application.csproj` | remove any `<Page>` / `<ContentDialog>` entry for a deleted view |

## Call paths

The only path that changes is the settings title lookup, which loses two arms:

```csharp
// before — View_Settings_CoreWindow.xaml.cs
"View_Settings_Database" => ("Database Settings", "Configure database connections and options."),
"View_Settings_DatabaseConfig" => ("Database Config", "Choose the MySQL database …"),
"View_Settings_Logging" => ("Logging Settings", "Configure logging and diagnostic options."),

// after
"View_Settings_DatabaseConfig" => ("Database Config", "Choose the MySQL database …"),
```

`View_Settings_DatabaseConfig` stays — it is the live surface. The dead pair is
`View_Settings_Database` (the pre-refactor name) and its view model.

The Volvo hub keeps two handlers and loses six:

```csharp
// keep — wired in markup
private void OnStep0Clicked(object sender, RoutedEventArgs e) => NavigateToStepIndex(0);
private void OnStep1Clicked(object sender, RoutedEventArgs e) => NavigateToStepIndex(1);

// delete — no XAML wiring, no Tag path
// OnStep2Clicked … OnStep6Clicked, OnStepClicked
```

## States

| Surface | Before | After |
| --- | --- | --- |
| Converter count in `Module_Core/Converters` | 2 dead | 2 fewer, no key removed |
| `Module_Volvo/Interfaces/` folder | 3 dead interfaces | deleted |
| Settings title table | 2 dead arms | 0 dead arms |
| Settings navigation | unchanged | unchanged — both dead views were unreachable |
| Reporting preview | `PreviewPage` live, `PreviewDialog` dead | `PreviewPage` only |

## Screens

No visible change. Both removed settings views had no hub card and no navigation entry, and the
removed reporting dialog was replaced by `View_Reporting_PreviewPage` before this work. The only
screen that must be re-verified end to end is the Settings hub: open every card and confirm each
renders.

The Volvo settings workflow hub keeps its two working cards (`OnStep0Clicked`, `OnStep1Clicked`);
the four cards whose handlers were orphans were never in the markup, so nothing visible changes.

## Constitution Check

- **MVVM flow** — preserved. Deletions remove a view and its view model together, never one
  without the other.
- **No ViewModel → DAO calls** — no new call is introduced.
- **`x:Bind` only** — no binding is edited; only unreferenced files are deleted.
- **MySQL writes via stored procedures** — untouched.
- **DAO result pattern** — untouched.
- **Infor Visual read-only** — untouched.
- **Documentation duty** — FR-007 writes the dead-code rule into the architecture instruction
  file; the cycle decision goes into `Decisions.md`.

### Complexity Tracking

Nothing is added. This spec only removes.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A type is used only by a test, so deleting it breaks the test project | Search `MTM_Receiving_Application.Tests/` before every deletion — the scan excludes tests and says so |
| A converter is reached through a `ResourceDictionary` key, not a type reference | Search `*.xaml` for the type name; a dictionary entry names the type in the element |
| A handler is dispatched by MediatR and looks dead | Search for the **request** type; `RemovePartFromShipmentCommand` is constructed at `ViewModel_Volvo_ShipmentEntry.cs:664` |
| A `.csproj` `<Page>` entry survives the file deletion and breaks the build | `rg "<Name>" *.csproj` after each deletion |
