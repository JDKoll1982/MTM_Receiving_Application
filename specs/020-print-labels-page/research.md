# Research: Print Labels Directory Page

## Decision: One catalog helper owns the panel and item definitions

**Rationale**: The eight panels, their order, titles, and item keys are the contract the page and tests share. A static helper (`Helper_PrintLabelsCatalog`) returning fresh item instances lets the view model toggle enabled state without recreating the catalog, and lets tests assert panel count, order, titles, and the absence of Lookup/excluded items.

**Alternatives considered**: Hard-coding panels in XAML (not testable, duplicates keys), storing them only in the view model (harder to test gates in isolation).

## Decision: Gating rules in a pure helper over a gate-inputs record

**Rationale**: Disabled reasons depend on four async facts (session, receiving queue, dunnage queue, lot code card need) plus optional unavailable services. Extracting `Helper_PrintLabelsGate.ResolveDisabledReason(itemKey, inputs)` keeps the rules deterministic and unit-testable, while the view model performs the async reads in try/catch blocks so a failure disables only the dependent buttons.

**Alternatives considered**: Inline gates in the view model (tests would need mocks for every service just to assert a reason).

## Decision: Signed-in rule uses `IService_UserSessionManager.CurrentSession?.User?.EmployeeNumber`

**Rationale**: Matches the Receiving, Dunnage, and Volvo workflows exactly (operator number null or <= 0 means nobody signed in).

## Decision: Lot Code Cards gate mirrors the Receiving workflow rule

**Rationale**: A saved receiving row needs a card when `HeatLotNumber` and `HeatShapeCode` are non-empty and the part is on the enabled lot-marking list. An unreadable enabled list is treated as `null`, which means every row with a lot and shape code counts, matching `ViewModel_Receiving_Workflow.ReadEnabledLotMarkingPartsAsync`.

## Decision: Print Saved Labels gates use queue row counts

**Rationale**: Receiving uses `IService_MySQL_Receiving.GetCurrentLabelDataAsync` / `IService_ReceivingWorkflow.HasActiveLabelDataAsync`; Dunnage uses `IService_MySQL_Dunnage.GetActiveLabelDataAsync` / `IService_DunnageWorkflow.HasActiveLabelDataAsync`. Using the workflow service helper keeps the rule identical and cheap.

## Decision: Top-level navigation through a new method on `IService_Window`

**Rationale**: `IService_Window` already delegates to `MainWindow` for settings navigation. Adding `NavigateToRouteTagAsync(string routeTag)` that calls a public `MainWindow.NavigateToRouteTagAsync` reuses the existing route table, scanner allow-list, draft-state clearing, nav selection, and header update without duplicating routing.

**Alternatives considered**: Casting to `App.MainWindow` inside the view model (untestable, duplicates host coupling), or calling `NavigateToPage` (bypasses leave confirmation and scanner gate).

## Decision: Hosted location pages select their tab through the hosted view

**Rationale**: `View_LabelPrinting_HomeLocation` hosts the Home Location and Die Location tabs in a `TabView`. Adding a named `TabView` plus a `SelectTab(Enum_LabelLocationTab)` method on the view/code-behind gives the Print Labels page a clean way to show the requested tab, while the view model keeps the back action.

**Alternatives considered**: Duplicating two pages or exposing the TabView through XAML names from the parent (fragile).

## Decision: End of Day report applies saved Reporting preview settings in Module_LabelPrinting

**Rationale**: The saved settings (`IService_ReportingSettings.GetPreviewSettingsAsync`) carry the row display mode and per-module column/sort keys. The Reporting module's transformation lives inside a UI-bound preview card, so the Print Labels document helper applies the same rules to `Model_ReportSection` rows: group rows per the row display mode, sort by the saved column key and direction, and build the print document with columns matching the saved `IncludedColumnKeys` (falling back to the default reporting columns when none are saved). `Model_ReportRow.GetColumnValue(key)` supplies every cell value, so no Reporting module change is needed.

**Alternatives considered**: Reusing `Helper_ReportingPrintDocument.Create` (ignores saved settings), or constructing `Model_ReportingPreviewModuleCard` (UI brushes, heavy), or changing Reporting (out of scope).

## Decision: Document builders for the six ShipRec Tools reports

**Rationale**: All six modals use the existing tool services/helpers and open the shared preview via `IService_SharedPrintPreviewLauncher.ShowAsync` with `PrintTypeCatalog.NormalPrintPaperKey`.

- **Delivery Schedule**: reuse `IService_Tool_DeliverySchedule.SearchAsync` with the same filter mapping and quick-search token intersection, and build the same 13-column table as the tool.
- **Receiving Analytics**: reuse `IService_Tool_ReceivingAnalytics.GetAnalyticsAsync` and `ComputeStatsAsync`; render the chart headlessly with LiveCharts `SKCartesianChart` using the same series/axes logic as the tool and place it as an image block.
- **Stock & Supply Report / Transaction Sheet**: the existing tool helpers produce HTML for the browser; the shared preview accepts block documents only, so Module_LabelPrinting builds equivalent `Model_PrintDocument` block documents from the same board cards (part dossier: search/scope header plus per-part rollup, locations, inbound lines, runs; transaction sheet: per-part write-in sections). Both use the same card-loading contracts (`GetBoardByPartAsync`, `GetBoardByLocationAsync`, `IService_SharedLocationRange.ResolveRangeAsync`).
- **Heat / Lot Management Report**: reuse `IService_Tool_LotMarking.GetLedgerAsync` for the enabled part and optional search/date inputs, apply saved `GetLotMarkingListFilterAsync` sort and `GetLotMarkingListVisibleColumnKeysAsync` columns, and call `Helper_Tool_LotMarkingPrintDocument.Create`.
- **Non-Inventoried Book**: load groups via `IService_Tool_DunnageBook.LoadDunnageGroupsAsync`, apply the selected parts to each entry's `IsSelected`, and call `BuildBookAsync` which already returns a `Model_PrintDocument`.

**Alternatives considered**: Launching browsers via `IService_SharedHtmlPrinter` (violates the shared preview requirement), duplicating tool view models (heavy UI dependencies).

## Decision: Seven simple ContentDialog modals with pure input view models

**Rationale**: Each modal is a `ContentDialog` with a view model that holds the filter properties, computes validation via `Helper_PrintLabelsDocumentInputs`, and exposes `CanPrint`. The parent view model shows the dialog, and on Primary calls the document service with the input model built from the dialog view model. Validation logic is unit-tested without UI.

**Alternatives considered**: Reusing the full tool pages (heavy, not "simple modal"), or doing validation only in the service (harder for the modal to show an inline message).
