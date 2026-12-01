# Research: Dead Code Triage

**Date**: 2026-12-01
**Input**: `cleanup-findings.json` — 9 `unused-type`, 6 `unused-member`, 1 `cycle`
**Method**: for every finding, a direct `rg` over `*.cs` and `*.xaml` for the type or member name,
then a read of the declaring file and its would-be consumers. The scan is the work list; the
search is the verdict.

## Verified dead — delete

| Type | File | Evidence |
| --- | --- | --- |
| `Converter_EnumToVisibility` | `Module_Core/Converters/Converter_EnumToVisibility.cs:10` | `rg` over `*.cs` + `*.xaml` returns only the declaration. Not in any `ResourceDictionary`. |
| `Converter_LoadNumberToOneBased` | `Module_Core/Converters/Converter_LoadNumberToOneBased.cs:9` | Same — declaration only. |
| `IDao_VolvoPart` | `Module_Volvo/Interfaces/IDao_VolvoPart.cs:12` | Declaration only. `Dao_VolvoPart` is `public class Dao_VolvoPart` with **no** interface clause. |
| `IDao_VolvoShipment` | `Module_Volvo/Interfaces/IDao_VolvoShipment.cs:12` | Declaration only. `Dao_VolvoShipment` implements nothing. Not registered in DI. |
| `IDao_VolvoShipmentLine` | `Module_Volvo/Interfaces/IDao_VolvoShipmentLine.cs:12` | Declaration only. `Dao_VolvoShipmentLine` implements nothing. |
| `View_Reporting_PreviewDialog` | `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml(.cs):8` | No `new View_Reporting_PreviewDialog` anywhere; not in DI. The live preview surface is `View_Reporting_PreviewPage`, registered at `ModuleServicesExtensions.cs:467` and created at `View_Reporting_Main.xaml.cs:31`. |
| `View_Settings_Database` + `ViewModel_Settings_Database` | `Module_Settings.Core/Views/View_Settings_Database.xaml(.cs):7`, `ViewModels/ViewModel_Settings_Database.cs` | The view is referenced only by the VM and the VM only by the view. No DI registration. The only external mention is a **string** key in the title table at `View_Settings_CoreWindow.xaml.cs:398`. Live sibling: `View_Settings_DatabaseConfig`, registered at `ModuleServicesExtensions.cs:621` and navigated from `View_Settings_CoreNavigationHub.xaml.cs:230`. |
| `View_Settings_Logging` + `ViewModel_Settings_Logging` | `Module_Settings.Core/Views/View_Settings_Logging.xaml(.cs):7`, `ViewModels/ViewModel_Settings_Logging.cs` | Same shape. Only external mention is the string key at `View_Settings_CoreWindow.xaml.cs:406`. |

The two settings views are 514 and 552 bytes of `.xaml.cs` and 749 / 784 bytes of view model —
stubs with no hub card. `rg "Logging Settings|Database Settings"` finds only the title-table rows.

## Verified dead members — delete

| Member | Location | Evidence |
| --- | --- | --- |
| `View_Settings_Volvo_WorkflowHub.OnStep6Clicked` | `Module_Settings.Volvo/Views/View_Settings_Volvo_WorkflowHub.xaml.cs:152` | `rg -o "OnStep[0-9]*Clicked"` on the `.xaml` returns exactly two hits — `OnStep0Clicked:27` and `OnStep1Clicked:57`. |
| `ViewModel_Receiving_EditMode.CanReprintFromHistory` | `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs:2351` | One hit — the declaration. No `[RelayCommand(CanExecute = nameof(CanReprintFromHistory))]`. |
| `ViewModel_Receiving_EditMode.TryLoadFromDefaultLabelDataAsync` | same file `:1936` | One hit — the declaration. 41-line body, never awaited. |
| `ViewModel_Settings_Receiving_UserPreferences.ReplaceVendorVariableMappings` | `.../ViewModel_Settings_Receiving_UserPreferences.cs:358` | One hit — the declaration. |
| `ViewModel_Settings_Receiving_UserPreferences.DeserializeVendorVariableMappings` | same file `:465` | One hit — the declaration. |
| `ViewModel_Volvo_ShipmentEntry.FormatRecipientsFromJson` | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:1992` | One hit — the declaration. |

## The scan under-reports the Volvo hub handlers

The file declares `OnStep0Clicked` … `OnStep6Clicked` plus a generic `OnStepClicked`. Only
`OnStep0Clicked` and `OnStep1Clicked` are wired in the XAML; there is no `Tag=` attribute in the
`.xaml`, so the generic handler also has no wiring path from markup.

So `OnStep2Clicked`, `OnStep3Clicked`, `OnStep4Clicked`, `OnStep5Clicked`, `OnStep6Clicked`, and
`OnStepClicked` are orphaned — six handlers, of which the scan reported one. This spec removes all
six and keeps the two the markup names.

## False finding — keep

| Finding | Why it is false |
| --- | --- |
| `unused-type`: `RemovePartFromShipmentCommandHandler` (`Module_Volvo/Handlers/Commands/RemovePartFromShipmentCommandHandler.cs:13`) | The handler is dispatched through MediatR. `ViewModel_Volvo_ShipmentEntry.cs:651` documents "Removes part from shipment using RemovePartFromShipmentCommand (CQRS)" and `:664` constructs `new RemovePartFromShipmentCommand`. The handler type name never appears at a call site because the container resolves `IRequestHandler<RemovePartFromShipmentCommand, …>` by interface. Deleting it would break part removal at runtime and pass the build. |

## Cycle triage — report, do not fix

The single `cycle` finding spans 101 types: `App ↔ MainWindow ↔ Dialog_FuzzySearchPicker ↔
Helper_UI_ContentDialogTheme …`, severity **low**. The finding's own detail states the edges are
`low-confidence references — static access, typeof, or an attribute`, that "nothing here blocks
construction", and that it is "a tangle of shared constants and helpers rather than a dependency
loop to break".

Triage conclusion: **not a defect**. A C# assembly has no module boundary to enforce, the types
all live in one project, and every edge named is either a static member read or a `typeof`. There
is no constructor cycle, so the container cannot deadlock and the compiler cannot complain.
Breaking it would mean introducing seams between an app host, its shell window, and a shared
helper library — pure churn for a metric.

Record the conclusion in `Module_Core/Documentation/Changes-and-Decisions/Decisions.md` so the
next scan run does not re-open it.

## Deletion checklist per removed view

1. Delete `<Name>.xaml`.
2. Delete `<Name>.xaml.cs`.
3. Delete the view model if the view was its only consumer (both settings cases).
4. Remove any `.csproj` `<Page>` / `<ContentDialog>` item that named the file — confirm with
   `rg "<Name>" *.csproj`.
5. Remove any DI registration and any `Type`-switch arm that named the type.
6. Remove any stale string key from a title or description table.
7. Build, then start the app and open the hub that used to offer the surface.

## Cycle triage outcome

**Decision (2026-12-01)**: keep the cycle. Every edge is a static member read, a `typeof`
argument, or an attribute argument in a single assembly, so nothing blocks construction and there
is no defect to fix. Recorded in `Module_Core/Documentation/Changes-and-Decisions/Decisions.md`.
The reversal condition is the types moving into separate assemblies.
