# S3776 work list and background

Last Updated: 2026-12-12

## How the rule counts

SonarQube's cognitive complexity, not cyclomatic complexity: it scores how hard a method is for a person
to follow, so nesting costs more than branching.

- One point for each branching construct that breaks linear flow: `if`, `else if`, `else`, the ternary
  operator, `switch`, `for`, `foreach`, `while`, `do`, `catch`, `goto`, and each sequence of binary
  logical operators (`&&`, `||`, `??`).
- One extra point for every level of nesting the construct sits inside.
- Recursion adds a point.
- Nothing for `finally`, unlabelled `break`/`continue`, method calls, or the statements themselves.

Two consequences that decide where to cut:

1. A nested `if` inside a `foreach` inside an `if` costs more than three sibling `if`s.
2. Extracting a nested block into a private method resets its nesting to zero. That is why pulling a
   block out beats flattening guards.

Authoritative description: <https://www.sonarsource.com/docs/CognitiveComplexity.pdf>.

## Rule configuration in this repository

- Quality profile: `Sonar way comprehensive`, threshold 15 (the rule's default).
- Severity: CRITICAL. It is the single largest CRITICAL rule left in the project.
- The rule is server-side only. There is no build-time analyzer to catch a regression, so the IDE
  underline and the upload are the only signals.

## Refresh before each batch

```powershell
sonar api get "/api/issues/search?componentKeys=MTM_Receiving_Application&resolved=false&rules=csharpsquid:S3776&ps=500"
```

Each issue carries a message of the form
`Refactor this method to reduce its Cognitive Complexity from 82 to the 15 allowed.` Split on spaces,
take token 4 as the current value, and sort ascending to work from the cheapest methods upward.

To read just the count, request one page and take `total`:

```powershell
$r = sonar api get "/api/issues/search?componentKeys=MTM_Receiving_Application&resolved=false&rules=csharpsquid:S3776&ps=1" | ConvertFrom-Json
$r.total
```

`sonar list issues -p MTM_Receiving_Application` has no rule filter, so `sonar api` with the `rules=`
parameter is the way to isolate this rule. Its `--severities CRITICAL` filter mixes in every other
critical rule.

## Inventory from the 2026-12-12 analysis

85 open issues. Line numbers are those SonarQube reported at that analysis and are stale after the first
edit in a file; use them to find the method, then trust the code.

| Cognitive complexity | File | Line |
| --- | --- | --- |
| 16 | `MainWindow.Search.cs` | 154 |
| 16 | `Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs` | 336 |
| 16 | `Module_Dunnage/Helpers/Helper_Dunnage_PartIdSuggestion.cs` | 10 |
| 16 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_TypeSelectionViewModel.cs` | 764 |
| 16 | `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` | 509 |
| 16 | `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` | 1644 |
| 16 | `Module_Receiving/Views/View_Receiving_ManualEntry.xaml.cs` | 236 |
| 16 | `Module_Receiving/Views/View_Receiving_ManualEntry.xaml.cs` | 351 |
| 16 | `Module_Scanner/Services/Service_ScannerWorkflow.cs` | 106 |
| 16 | `Module_Scanner/Services/Service_ScannerWorkflow.cs` | 241 |
| 16 | `Module_Settings.Core/Services/SetSettingCommandHandler.cs` | 53 |
| 16 | `Module_Shared/Views/View_Shared_NewUserSetupDialog.xaml.cs` | 185 |
| 16 | `Module_ShipRec_Tools/Helpers/Helper_Tool_DunnageBookPrintDocument.cs` | 38 |
| 16 | `Module_ShipRec_Tools/Services/Service_Tool_LotMarking.cs` | 911 |
| 16 | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs` | 870 |
| 17 | `MainWindow.xaml.cs` | 102 |
| 17 | `Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs` | 225 |
| 17 | `Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs` | 591 |
| 17 | `Module_Dunnage/Data/Dao_DunnageLabelData.cs` | 633 |
| 17 | `Module_Dunnage/Services/Service_DunnageWorkflow.cs` | 162 |
| 17 | `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` | 875 |
| 17 | `Module_Reporting/Models/Model_ReportingPreviewModuleCard.cs` | 511 |
| 17 | `Module_Scanner/Models/Model_ScannerBatchItem.cs` | 116 |
| 17 | `Module_Scanner/ViewModels/ViewModel_Scanner_Workbench.cs` | 1064 |
| 17 | `Module_Volvo/ViewModels/ViewModel_Volvo_History.cs` | 306 |
| 17 | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs` | 306 |
| 17 | `Module_Volvo/Views/VolvoShipmentEditDialog.xaml.cs` | 413 |
| 18 | `Module_Core/Services/Service_Focus.cs` | 47 |
| 18 | `Module_Dunnage/Data/Dao_DunnageLabelData.cs` | 99 |
| 18 | `Module_Receiving/Data/Dao_ReceivingLoad.cs` | 309 |
| 18 | `Module_Shared/Services/Service_SharedPrintPdf.cs` | 40 |
| 18 | `Module_ShipRec_Tools/Services/Service_Tool_LotMarking.cs` | 524 |
| 18 | `Module_Volvo/Handlers/Commands/ClearLabelDataCommandHandler.cs` | 43 |
| 19 | `Module_ShipRec_Tools/Services/Service_Tool_POLineSpecSearch.cs` | 265 |
| 20 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_QuickAddTypeDialog.cs` | 338 |
| 20 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_TypeSelectionViewModel.cs` | 457 |
| 20 | `Module_Receiving/Data/Dao_ReceivingLoad.cs` | 185 |
| 20 | `Module_Receiving/Services/Service_ReceivingWorkflow.cs` | 503 |
| 20 | `Module_Scanner/ViewModels/ViewModel_Scanner_Workbench.cs` | 699 |
| 20 | `Module_Settings.Core/Services/Service_SettingsRowSnapshot.cs` | 53 |
| 20 | `Module_Settings.Core/ViewModels/ViewModel_Settings_Users.cs` | 319 |
| 21 | `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs` | 260 |
| 21 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_TypeSelectionViewModel.cs` | 352 |
| 21 | `Module_Reporting/Services/Service_ReportingPdf.cs` | 165 |
| 21 | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_OutsideServiceHistory.cs` | 555 |
| 21 | `Module_Volvo/Services/Service_Volvo.cs` | 453 |
| 22 | `Module_Receiving/Data/Dao_ReceivingLabelData.cs` | 334 |
| 22 | `Module_Receiving/ViewModels/ViewModel_Receiving_PackageType.cs` | 234 |
| 22 | `Module_Reporting/Services/Service_ReportingPdf.cs` | 264 |
| 22 | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs` | 384 |
| 22 | `Module_Volvo/Handlers/Commands/UpdateShipmentCommandHandler.cs` | 45 |
| 23 | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalytics.cs` | 575 |
| 24 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_DetailsEntryViewModel.cs` | 240 |
| 24 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_PartSelectionViewModel.cs` | 1837 |
| 24 | `Module_Settings.Core/Services/GetSettingQueryHandler.cs` | 58 |
| 24 | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_OutsideServiceHistory.cs` | 146 |
| 25 | `Module_Receiving/Data/Dao_ReceivingLabelData.cs` | 443 |
| 25 | `Module_Receiving/Data/Dao_ReceivingLoad.cs` | 62 |
| 25 | `Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoard.cs` | 265 |
| 25 | `Module_Volvo/Services/Service_Volvo.cs` | 57 |
| 26 | `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs` | 457 |
| 27 | `Module_ShipRec_Tools/Services/Service_Tool_LotMarking.cs` | 1050 |
| 28 | `Module_Dunnage/Services/Service_DunnageImageStorage.cs` | 66 |
| 28 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_PartSelectionViewModel.cs` | 856 |
| 28 | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalyticsApp.cs` | 981 |
| 30 | `Module_Dunnage/Services/Service_MySQL_Dunnage.cs` | 796 |
| 31 | `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs` | 2059 |
| 31 | `Module_Volvo/Handlers/Commands/SavePendingShipmentCommandHandler.cs` | 38 |
| 32 | `Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityPartDossier.cs` | 85 |
| 32 | `Module_Volvo/Helpers/Helper_VolvoShipmentCalculations.cs` | 45 |
| 35 | `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` | 699 |
| 36 | `Module_Reporting/Services/Service_Reporting.cs` | 201 |
| 37 | `Module_Shared/Services/Service_SharedPrinterCapabilities.cs` | 191 |
| 38 | `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs` | 1459 |
| 38 | `Module_Dunnage/ViewModels/ViewModel_Dunnage_PartSelectionViewModel.cs` | 1004 |
| 40 | `Module_Reporting/Services/Service_ReportingPdf.cs` | 416 |
| 41 | `Module_Reporting/Services/Service_ReportingPdf.cs` | 319 |
| 42 | `Module_Receiving/Data/Dao_ReceivingLabelData.cs` | 71 |
| 43 | `Module_Core/Services/Startup/Service_OnStartup_AppLifecycle.cs` | 88 |
| 46 | `Module_Shared/Helpers/Helper_SharedPrintTablePageRenderer.cs` | 52 |
| 46 | `Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoard.cs` | 434 |
| 49 | `Module_Volvo/Handlers/Commands/CompleteShipmentCommandHandler.cs` | 42 |
| 60 | `Module_Receiving/ViewModels/ViewModel_Receiving_ManualEntry.cs` | 246 |
| 62 | `Module_Receiving/Services/Service_ReceivingWorkflow.cs` | 253 |
| 82 | `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs` | 933 |
