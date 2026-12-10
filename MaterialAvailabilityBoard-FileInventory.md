<!-- 
[DOC-META-START]
- File Name: MaterialAvailabilityBoard-FileInventory.md
- Description: Every file that builds the ShipRec Tools Stock & Supply (Material Availability) board and the inventory report it prints.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 26-32: ## What this inventory covers
  - Line 34-38: ## Core tool
  - Line 40-48: ## Print path
  - Line 50-57: ## Drill-down dialogs
  - Line 59-69: ## Service and data
  - Line 71-83: ## Models
  - Line 85-98: ## Settings and field selection
  - Line 100-106: ## Entry, DI and help
  - Line 108-115: ## Tests
  - Line 117-127: ## Documentation
  - Line 129-135: ## Not part of this tool
- Critical Notes: The board prints two documents - Helper_Tool_MaterialAvailabilityPartDossier (the report) and Helper_Tool_MaterialAvailabilityTransactionSheet (the write-in form), both reached through Helper_Tool_MaterialAvailabilityPrintDocument; the Coil Inventory Summary Report docs are planning only.
[DOC-META-END]
-->

# Material Availability Board - File Inventory

**Last Updated:** 2026-12-10

## What this inventory covers

The only ShipRec Tools surface that prints an inventory report is the **Stock & Supply (Material Availability)
Board**. Its printed document is the report of the search it was run for: one section per part with the
summary, the locations on hand, the inbound supply and the runs the part belongs to.

Paths are relative to the repository root.

## Core tool

- `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml`
- `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml.cs`
- `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs`

## Print path

- `Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityPartDossier.cs`
- `Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityTransactionSheet.cs`
- `Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityPrintDocument.cs`
- `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`
- `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`
- `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml`
- `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml.cs`

## Drill-down dialogs

- `Module_ShipRec_Tools/Dialogs/Dialog_MaterialAvailabilityIncomingDetails.xaml`
- `Module_ShipRec_Tools/Dialogs/Dialog_MaterialAvailabilityIncomingDetails.xaml.cs`
- `Module_ShipRec_Tools/Dialogs/Dialog_MaterialAvailabilityWorkOrderDetails.xaml`
- `Module_ShipRec_Tools/Dialogs/Dialog_MaterialAvailabilityWorkOrderDetails.xaml.cs`
- `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityIncomingDetails.cs`
- `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails.cs`

## Service and data

- `Module_ShipRec_Tools/Contracts/IService_Tool_MaterialAvailabilityBoard.cs`
- `Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoard.cs`
- `Module_ShipRec_Tools/Data/Dao_Tool_MaterialAvailabilityReceipts.cs`
- `Database/InforVisualScripts/Queries/18_GetMaterialAvailabilityCurrentStock.sql`
- `Database/InforVisualScripts/Queries/19_GetMaterialAvailabilityIncomingSupply.sql`
- `Database/InforVisualScripts/Queries/20_GetMaterialAvailabilityAssociatedPartRuns.sql`
- `Module_Core/Contracts/Services/IService_InforVisual.cs`
- `Module_Core/Services/Database/Service_InforVisualConnect.cs`
- `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs`

## Models

- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityAssociatedPartRun.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityCard.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityDetailField.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityDetailSection.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityFieldDefinition.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityFieldSettings.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityIncomingDate.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityIncomingLine.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityLocation.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityLocationGroup.cs`
- `Module_ShipRec_Tools/Models/Model_Tool_MaterialAvailabilityRollup.cs`

## Settings and field selection

- `Module_ShipRec_Tools/Settings/ShipRecToolsSettingsKeys.cs`
- `Module_ShipRec_Tools/Settings/MaterialAvailabilityWorkOrderFieldCatalog.cs`
- `Module_ShipRec_Tools/Settings/MaterialAvailabilityWorkOrderDetailBuilder.cs`
- `Module_ShipRec_Tools/Contracts/IService_ShipRecToolsSettings.cs`
- `Module_ShipRec_Tools/Services/Service_ShipRecToolsSettings.cs`
- `Module_Settings.Core/Models/Model_Settings_MaterialAvailabilityFieldGroup.cs`
- `Module_Settings.Core/Models/Model_Settings_MaterialAvailabilityFieldOption.cs`
- `Module_Settings.Core/ViewModels/ViewModel_Settings_MaterialAvailabilityBoardFields.cs`
- `Module_Settings.Core/Views/View_Settings_MaterialAvailabilityBoardFields.xaml`
- `Module_Settings.Core/Views/View_Settings_MaterialAvailabilityBoardFields.xaml.cs`
- `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml.cs`
- `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml.cs`

## Entry, DI and help

- `Module_ShipRec_Tools/ViewModels/ViewModel_ShipRecTools_Main.cs`
- `Module_ShipRec_Tools/Views/View_ShipRecTools_Main.xaml.cs`
- `MainWindow.Search.cs`
- `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`
- `Module_Core/Services/Help/Service_Help.cs`

## Tests

- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoardTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoardTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoardPrintTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityStripTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_ShipRecTools_MainTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_ShipRecTools_ToolSelectionTests.cs`

## Documentation

- `Module_ShipRec_Tools/docs/MaterialAvailabilityTransactionSheet.md`
- `Module_ShipRec_Tools/docs/MaterialAvailabilityAssociatedPartsBalance.md`
- `Module_ShipRec_Tools/docs/MaterialAvailabilityLocationRange.md`
- `Module_ShipRec_Tools/Documentation/Change-Log.md`
- `Module_ShipRec_Tools/Documentation/Guardrails.md`
- `specs/020-unified-print-preview/spec.md`
- `specs/020-unified-print-preview/plan.md`
- `specs/020-unified-print-preview/tasks.md`
- `specs/020-unified-print-preview/contracts/print-type-catalogue.md`

## Not part of this tool

- `Module_ShipRec_Tools/docs/CoilInventorySummaryReport_Documentation.md`
- `Module_ShipRec_Tools/docs/CoilInventorySummaryReport_Plan.md`

Those two are planning documents for a coil inventory summary that has no implementation in the repository, so
no code belongs to them.


