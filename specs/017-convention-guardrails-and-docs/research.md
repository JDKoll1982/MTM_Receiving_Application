# Research: False Findings Ledger

**Date**: 2026-12-01
**Input**: `convention-violations.json` (1,940 rows) and `cleanup-findings.json` (16 rows)
**Method**: for every rule with a low true-positive rate, search the codebase for the construct the
rule claims is absent or wrong, then record what the code actually says. Per the validate skill,
the reason the scanner produced the row is **not** investigated.

## Summary

| Bucket | Rows |
| --- | --- |
| Violations fixed by specs 008–016 | 1,749 |
| False findings, reported not changed | 189 |
| Accepted deviations, documented | 2 |
| **Total convention rows** | **1,940** |
| Dependency findings fixed (spec 010) | 14 |
| Dependency findings reported false (spec 010) | 1 |
| Dependency cycle, triaged not fixed (spec 010) | 1 |

The 189 false rows are `naming.async-suffix` 67, `naming.acronym-casing` 18,
`naming.banned-abbreviation` 3, `data.no-credentials` 90, `di.centralised-registration` 1, and the 10
genuine event handlers inside `async.no-async-void` (whose other 6 rows spec 011 fixes). The 1,749
"fixed" includes the 3 rows carried by `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml`,
whose fix is that spec 010 deletes the file. The final scan re-run in T027 reconciles the exact
number.

## `naming.async-suffix` — 67 false

### 32 are MediatR handler overrides

`IRequestHandler<TRequest, TResponse>` declares `Handle`. The name is fixed by the interface; no
implementation can rename it, and no analyser may require it.

```
Module_Core/Behaviors/AuditBehavior.cs:26
Module_Core/Behaviors/LoggingBehavior.cs:26
Module_Core/Behaviors/ValidationBehavior.cs:27
Module_Settings.Core/Services/GetSettingQueryHandler.cs:58
Module_Settings.Core/Services/ResetSettingCommandHandler.cs:46
Module_Settings.Core/Services/SetSettingCommandHandler.cs:50
Module_Volvo/Handlers/Commands/*.cs — 20 files
Module_Volvo/Handlers/Queries/*.cs — 6 files
```

All 32 are `public async Task<TResponse> Handle(...)` implemented against the MediatR interface. The
`Async` suffix rule targets a method a caller names; `Handle` is never named by a caller.

### 35 are test methods or test helpers

xUnit test methods return `Task` by design and are named for the scenario, not for an `Async`
suffix. The rows:

```
MTM_Receiving_Application.Tests/Integration/Database/StoredProcedureCoverage/*Tests.cs — 32 rows
MTM_Receiving_Application.Tests/Integration/InforVisual/*Tests.cs — 2 rows
Unit/Module_Reconciliation/Services/Service_ReconciliationQuantityProofTests.cs:123 `Verify`
Unit/Module_Reconciliation/ViewModels/ViewModel_ReconciliationMainReviewTests.cs:235 `Loaded`
```

The last two are private helpers inside a test class, not production API.

## `naming.acronym-casing` — 18 false

### 14 are `MySQL`

`MySQL` is a product name, not an acronym to be re-cased. The repo spells it that way across
`IService_MySQL_*`, `Service_MySQL_*`, `Dao_MySQL_*`, and the database itself is
`mtm_receiving_application`. Re-casing it to `Mysql` would contradict the product and the schema.

```
Module_Dunnage/Contracts/IService_MySQL_Dunnage.cs:14
Module_Dunnage/Services/Service_MySQL_Dunnage.cs:18
Module_Receiving/Contracts/IService_MySQL_PackagePreferences.cs:10
Module_Receiving/Contracts/IService_MySQL_QualityHold.cs:13
Module_Receiving/Contracts/IService_MySQL_Receiving.cs:13
Module_Receiving/Contracts/IService_MySQL_ReceivingLine.cs:7
Module_Receiving/Contracts/IService_MySQL_ReceivingVendorVariable.cs:12
Module_Receiving/Services/Service_MySQL_PackagePreferences.cs:12
Module_Receiving/Services/Service_MySQL_QualityHold.cs:16
Module_Receiving/Services/Service_MySQL_Receiving.cs:19
Module_Receiving/Services/Service_MySQL_ReceivingLine.cs:12
Module_Receiving/Services/Service_MySQL_ReceivingVendorVariable.cs:17
MTM_Receiving_Application.Tests/Unit/Module_Dunnage/Services/Service_MySQL_DunnageTests.cs:12
MTM_Receiving_Application.Tests/Unit/Module_Receiving/Services/Service_MySQL_ReceivingAccessTests.cs:8
```

### 4 are Win32 interop struct names

```
Module_Scanner/Services/Service_ScannerInputEngine.cs:262 INPUT
Module_Scanner/Services/Service_ScannerInputEngine.cs:282 KEYBDINPUT
Module_Scanner/Services/Service_ScannerInputEngine.cs:292 MOUSEINPUT
Module_Scanner/Services/Service_ScannerInputEngine.cs:303 HARDWAREINPUT
```

These mirror `winuser.h`. Renaming them to `Input`, `KeyboardInput`, and so on would break the
correspondence to the documented C structure — the only value the name has.

## `naming.banned-abbreviation` — 3 false

```
Module_Core/Contracts/Services/IService_AuthCredentialProtection.cs:7
Module_Core/Services/Authentication/Service_AuthCredentialProtection.cs:12
MTM_Receiving_Application.Tests/Module_Core/Services/Authentication/Service_AuthCredentialProtectionTests.cs:7
```

`Auth` is a widely known abbreviation. The rule's own statement allows those, and the code sits in a
folder already named `Authentication`, so the full word is one level up.

## `async.no-async-void` — 10 false

Ten of this rule's 16 rows are genuine event handlers, which is the one legitimate `async void`. Each
carries a registration line:

| Handler | Location | Registration |
| --- | --- | --- |
| `NavView_SelectionChanged` | `MainWindow.Search.cs:155` | `SelectionChanged="NavView_SelectionChanged"` · `MainWindow.xaml:211` |
| `TitleBarSearchBox_QuerySubmitted` | `MainWindow.Search.cs:976` | `TitleBarSearchBox_QuerySubmitted` · `MainWindow.xaml:195` |
| `OnMonitoringTimerTick` | `Module_Core/Services/Versioning/Service_SoftwareVersionMonitor.cs:92` | `_monitoringTimer.Tick -= OnMonitoringTimerTick;` at `:87` |
| `OnPrimaryButtonClick` | `Module_Dunnage/Views/View_Dunnage_ChangeTypeDialog.xaml.cs:296` | named in the paired `.xaml` |
| `OnConfirmClick` | `Module_Dunnage/Views/View_Dunnage_Dialog_NonPOEntry.xaml.cs:113` | named in the paired `.xaml` |
| `OnConfirmClick` | `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:107` | named in the paired `.xaml` |
| `OnPrimaryButtonClick` | `Module_Shared/Views/View_Shared_SharedTerminalLoginDialog.xaml.cs:44` | `PrimaryButtonClick += OnPrimaryButtonClick;` at `:33` |
| `OnDialogOpened` | `Module_Volvo/Views/View_Volvo_EmailPreviewDialog.xaml.cs:47` | `Opened += OnDialogOpened;` at `:25` |
| `OnDialogOpened` | `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs:35` | `Opened += OnDialogOpened;` at `:31` |
| `OnReprintCompleted` | `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs:53` | `ViewModel.ReprintCompleted += OnReprintCompleted;` at `:32` |

The other 6 rows are true defects and spec 011 converts them to `Task`.

## `data.no-credentials` — 90 false

### 89 are test fixtures

Every one is in `MTM_Receiving_Application.Tests/` and builds a fake connection string for a unit
test — for example `Unit/Module_Core/Data/Dao_InforVisualReceiverTests.cs:15,25`,
`Integration/Module_Scanner/WorkbenchInputLockoutTests.cs:27`,
`Unit/Module_Core/Helpers/Database/Helper_Database_ServerFallbackTests.cs:183`. A test that verifies
connection-string assembly must build one; none carries a real credential.

### 1 is an interpolated string with no literal credential

`Module_Core/Models/InforVisual/Model_InforVisualConnection.cs:22`:

```csharp
public string GetConnectionString()
{
    return $"Server={Server};Database={Database};User Id={UserId};Password={Password};TrustServerCertificate=True;ApplicationIntent=ReadOnly;";
}
```

Every component is a property. `UserId` and `Password` default to `string.Empty` and are populated
by the credential validator from configuration, not from source. The literal contains no secret — it
contains the *names* of the parameters. This is the correct shape for the factory it is.

## `di.centralised-registration` — 1 false

```
MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/Services/SearchDestinationCatalogTests.cs:250
```

A test that constructs the object graph it needs with its own `ServiceCollection` is exercising the
composition, not composing the application. The rule targets the host's registration surface.

## `unused-type` — 1 false (reported from `cleanup-findings.json`)

`RemovePartFromShipmentCommandHandler` at
`Module_Volvo/Handlers/Commands/RemovePartFromShipmentCommandHandler.cs:13` is dispatched by
MediatR:

```
Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:651  /// Removes part from shipment using RemovePartFromShipmentCommand (CQRS)
Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:664  var removeCommand = new RemovePartFromShipmentCommand
```

The handler type name never appears at a call site because the container resolves
`IRequestHandler<RemovePartFromShipmentCommand, …>` by interface. Deleting it would break Volvo part
removal at runtime while passing the build.

## Accepted deviations — 2

`xaml.pane-display-auto`:

```
MainWindow.xaml:210                       PaneDisplayMode="Left"
Module_Settings.Core/Views/View_Settings_CoreWindow.xaml:37  PaneDisplayMode="Left"
```

`Auto` collapses the pane to icons at compact widths. This application runs on fixed manufacturing
workstations where the navigation pane is always visible; a collapsing pane would hide primary
navigation. The decision and its reversal condition are recorded in
`Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`.

## `cycle` — 1 triaged, not fixed

The 101-type low-confidence cycle (`App ↔ MainWindow ↔ Dialog_FuzzySearchPicker ↔
Helper_UI_ContentDialogTheme …`) is made of static-access, `typeof`, and attribute edges. Nothing
blocks construction, so there is no defect to fix; the triage conclusion lives in spec 010's
`research.md` and in `Module_Core/Documentation/Changes-and-Decisions/Decisions.md`.

## Guard-test calibration

Before writing a guard, each rule was checked against the codebase to see whether a naive
implementation would produce noise:

| Rule | Naive-rule false positives found | Guard refinement |
| --- | --- | --- |
| raw `FontSize` | every value in `TypeRamp.xaml` | exempt `Module_Core/Themes/**` |
| spacing scale | every value in `Spacing.xaml` | exempt `Module_Core/Themes/**` |
| colour literal | the brush definitions in `OverlayBrushes.xaml`, `ChartPalette.xaml`, `ModuleAccentBrushes.xaml`, `App.xaml` | exempt `Module_Core/Themes/**` and `App.xaml` |
| file-scoped namespace | none | no exemption needed |
| `s_` private static | none — but `const` must be excluded | skip `const` and non-private members |
| `_` private instance | `[ObservableProperty]` backing fields are compliant already | skip nothing; the rule is exact |
| test name | `[Fact]` methods on a static class, which have no subject | require the rule only on a method carrying `[Fact]`/`[Theory]` |
| `Async` suffix | the 32 MediatR `Handle` rows and every test method | restrict to `Module_*/Services`, `Module_*/Data`, `Module_*/Helpers`, `Module_*/ViewModels`, and skip interface implementations |
| `async void` | the 10 event handlers | restrict to `Module_*/ViewModels/**/*.cs` and require an exemption list |

The `async void` refinement is the important one: confined to view models, the rule has zero false
positives because a view model has no event to handle.
