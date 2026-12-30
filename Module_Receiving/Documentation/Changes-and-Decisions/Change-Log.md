<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-30
- Quick TOC:
  - Line 30-34: ## 2026-12-23 - Edit Mode saves Part and PO cell edits, and the selection bar drops the reconciliation strip
  - Line 36-48: ## 2026-12-22 - Module Receiving audit remediation (24 findings)
  - Line 28-34: ## 2026-12-22 - Load Entry cards align inputs and refresh recommended locations
  - Line 26-38: ## 2026-12-14 - New heat/lot presets keep their casing
  - Line 39-48: ## 2026-12-14 - The receiver search matches any readable column
  - Line 49-63: ## 2026-12-14 - A revisit no longer saves the receipt twice
  - Line 64-73: ## 2026-12-14 - A reprint keeps its weight through the archive
  - Line 74-102: ## 2026-12-11 - Heat/Lot presets are a list the operator can add to, and Apply says Apply
  - Line 103-118: ## 2026-12-11 - The end-of-receipt print buttons say what they are doing, and wait less
  - Line 119-135: ## 2026-12-11 - A welded coil's receiving tag carries the weld notice
  - Line 136-178: ## 2026-12-10 - A marked lot's print run offers its cut-out cards
  - Line 179-191: ## 2026-12-09 - Print Saved Labels sits beside Print Master Label
  - Line 192-214: ## 2026-12-10 - The Label Overlay is gone
  - Line 215-226: ## 2026-12-08 - The reprint archive keeps the part type
  - Line 227-235: ## 2026-12-08 - The receiving tag prints its own lot marking
  - Line 236-252: ## 2026-12-08 - An open label is focused instead of opened twice
  - Line 253-264: ## 2026-12-08 - Print Label prints from the app on Shift-click
  - Line 271-278: ## 2026-12-07 - Edit Mode saves only the rows that changed
[DOC-META-END]
-->

# Change Log

## 2026-12-30 - Edit Mode Remove Row button becomes Remove Rows for a multi-row selection

- **The selection action now names the plural operation.** With two or more skids selected, the Edit Mode button reads `Remove Rows`; with zero or one selected it keeps the configured singular label (`Remove Row` by default). The label follows selection changes and remains based on the existing configurable UI text.
- Files: `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.Selection.cs`, `Module_Receiving/Views/View_Receiving_EditMode.xaml`.
- Verification: receiving Edit Mode selection tests cover zero, one, multiple selected skids, and returning to one; build and test project pass.

## 2026-12-28 - Edit Mode reads and writes the quantity column

- **Edit Mode quantity source.** Edit Mode now loads and edits the `quantity` column instead of the legacy `weight_quantity` column, so the Weight/Qty cell shows the quantity stored for each load. `sp_Receiving_Load_GetAll` returns `quantity`, and `sp_Receiving_Load_Update` writes the rounded quantity back to both `receiving_history` and the active `receiving_label_data` row when the WeightQuantity edit mark is set.
- Files: `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql`, `sp_Receiving_Load_Update.sql`, `Module_Receiving/Data/Dao_ReceivingLoad.cs`.
- Tests: `ReceivingHistoryEditSaveTests`, `StoredProcedureInitialCoverageIntegrationTests`.

## 2026-12-28 - Receiver search also matches the package estimate columns

- **Typing in the By Receiver search box now matches the Avg / Package, Est. Left and expected package type values too.** The readable-column matcher also accepts unpadded dates such as `1/5/2026`, so any value shown in the table can be searched.
- File: `Module_Receiving/ViewModels/ViewModel_Receiving_ReceiverSelection.cs`.

## 2026-12-23 - Receiving tooltips use the shared custom tooltip behavior

- **All Receiving tooltips now attach through `TooltipBehavior` instead of `ToolTipService.ToolTip`
  or code-behind wiring.** The 30 authored help tooltips across Edit Mode, Heat/Lot, Manual Entry,
  Part Selection and PO Entry use `ResourceKey` and resolve to the rich shared card; the saved
  non-PO reference delete button moved its tooltip from its `Loaded` handler into XAML.
- **The 12 bound value echoes use `FallbackText`** so selected part/location details, auto-fill
  hints and receiver/receiver-row values stay compact and update with their binding.
- The Receiving help records gained titles, body copy and icons for the same keys so the cards show
  the shared header and icon tile without changing which key each control uses.
- Tests: `View_Receiving_TooltipUsageTests`, `Service_SharedTooltipTests`.

## 2026-12-23 - Edit Mode saves Part and PO cell edits, and the selection bar drops the reconciliation strip

- **An inline edit to Part ID, PO Number, PO Line or Load Number now triggers a save for that row only.** The pending edit snapshot and diff omitted those columns, so `Save & Finish` treated the edit as no change; the snapshot now records and compares them alongside the other writable columns, and writes only the edited row and the cells that moved.
- **The reconciliation strip card is removed from the Edit Mode selection bar.** The strip control is deleted; the selection summary, Print Report, Reprint Labels, Remove and Clear remain.
- Files: `Models/Model_ReceivingEditSnapshot.cs`, `Helpers/Helper_Receiving_EditDiff.cs`, `Views/View_Receiving_EditMode.xaml`.

## 2026-12-22 - Module Receiving audit remediation (24 findings)

- **History edits write only the fields the operator changed (C01, H02, H07).** `sp_Receiving_Load_GetAll` returns the recorded `weight_quantity`, `received_date` and the real `part_type`; `sp_Receiving_Load_Update` takes `p_ChangedColumns` and keeps every unmarked column as stored; Edit Mode snapshots rows under `history:{id}`, `queue:{id}` or `load:{guid}` and diffs against them, so untouched, filtered and blank-heat rows never update.
- **An Edit Mode save is all-or-nothing (H03).** One connection and transaction covers every staged deletion and every changed row through `Dao_ReceivingLoad.ApplyEditBatchAsync`, commits only when every call confirms, and reports exact confirmed counts.
- **A receipt counts as saved only when the queue confirms it (C02, H12).** `sp_Receiving_LabelData_InsertWithTimestamp` uses plain `INSERT` with nullable `p_heat_shape_code` and `p_heat_color_code`; a zero-row insert fails, a duplicate is classified by `Helper_Receiving_ReceiptReplay` as a replay or a conflict naming the load, and a resolved lot marking stores in the same save. `sp_Receiving_LabelData_SetMarking` stays as the idempotent marking-only retry.
- **A failed or cancelled save keeps the operator on the working screen (H06).** `Service_ReceivingWorkflow` holds a save guard released on every outcome, never advances on failure, keeps the draft and returns a reconcile-ready `Model_ReceivingReceiptSaveResult` on `Model_SaveResult`; `ViewModel_Receiving_Workflow` reconciles before a retry after an uncertain outcome and offers only confirmed stored rows for printing.
- **Switching edit sources clears stale state (H04, H05).** A source switch prompts when edits or staged deletions are pending; accept clears rows, snapshots, staged deletions and selection; an empty source shows the empty state and disables Save; history reads stay out of the live receipt draft.
- **Stale reads cannot overwrite newer input (H09, H10, H11, H14).** Load Entry recommendation reads and PO Entry part lookups are versioned and discarded when the step, input or flow mode changes; the Non-PO default applies only to an untouched field and confirmation waits until it is known; Receiver Selection rows are selectable only for the current loaded result and a read finishing after leaving the step is rejected.
- **Operator messages are safe and traceable (M06, M09).** `Helper_Receiving_OperatorMessage` builds `Reference {incident}` text with no provider, procedure, server or exception text and logs the detail under the same incident code; `TestConnectionAsync` performs one bounded real probe.
- **Leaving the module asks when work is pending (H13).** `ConfirmLeaveModuleAsync` consults the shared draft state, blocks while a save is running and skips the prompt when clean.
- **Compact-width, theme and consistency fixes (M01, M02, M03, M04, M05, M07, M08, M10).** The column chooser drops its fixed minimum and reflows one, two or three columns at 620 and 900 effective pixels; Receiver Selection uses a matched compact header and two-line row with keyboard-expandable estimates; status messages use `SystemFillColorSuccessBrush`, the shared critical brush and the themed warning template, with words as well as colour; every guided step uses one host-owned page inset; Manual Entry and Edit Mode share one quality-hold confirmation (M07); the Non-PO saved-reference delete is named `Remove saved reference {value}` with inline confirmation, focus move and retry (M05); the weight reminder plays once and stops when hidden (M08); manual row removal confirms any changed editable field (M10).
- Files: `Module_Receiving/Models/`, `Module_Receiving/Helpers/Helper_Receiving_*.cs`, `Module_Receiving/Data/Dao_ReceivingLoad.cs`, `Module_Receiving/Data/Dao_ReceivingLabelData.cs`, `Module_Receiving/Services/Service_MySQL_Receiving.cs`, `Module_Receiving/Services/Service_ReceivingWorkflow.cs`, `Module_Receiving/Services/Service_QualityHoldWarning.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_*.cs`, `Module_Receiving/Views/View_Receiving_*.xaml(.cs)`, `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml(.cs)`, `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_Load_GetAll.sql`, `sp_Receiving_Load_Update.sql`, `sp_Receiving_LabelData_InsertWithTimestamp.sql`, `sp_Receiving_LabelData_SetMarking.sql`.
- **Decisions.** The history read now separates stored values from edited marks; the edit batch and the receipt save each use one transaction; receipt replays are classified against the stored payload instead of silently ignored; operator text is decoupled from logged detail through an incident code; Module_Receiving keeps its existing service and DAO contracts instead of adding MediatR handlers (see `specs/025-module-receiving-multifix/`).

## 2026-12-22 - Batch Edit is removed from Edit Mode

- **Edit Mode no longer offers the Batch Edit window.** The selection bar keeps its summary, reconciliation strip, Print Report, Reprint Labels, Remove and Clear actions, but there is no longer a button that opens a multi-row edit dialog.
- **The Batch Edit dialog, view model, field and finding models, acknowledgement helper, and their tests were removed.** Pending-batch-change marking was also removed from the Edit Mode grid and `Model_ReceivingLoad`; ordinary inline edits and Save and Finish still write changed rows as before.
- Files: `Views/View_Receiving_EditMode.xaml`, `Views/View_Receiving_EditMode.xaml.cs`, `ViewModels/ViewModel_Receiving_EditMode*.cs`, `ViewModels/ViewModel_Receiving_BatchEdit.cs`, `Dialogs/Dialog_Receiving_BatchEdit.*`, `Models/Model_ReceivingBatch*.cs`, `Helpers/Helper_ReceivingBatchAcknowledgement.cs`, `Settings/ReceivingSettingsKeys.cs`, `Settings/ReceivingSettingsDefaults.cs`.
- **Batch Edit documentation and the feature spec were removed, and the version 7.0.0 update catalog was updated.** `NEW-005` now describes selection, reconciliation, batch report and Reprint handoff only; see `docs/features/receiving/batch-skid-editing-and-label-reprints.md` and `docs/update-catalog/`.

## 2026-12-22 - Load cards tab through every tile and pages share one outer margin

- **Weight/Quantity, Package Type and Heat/Lot load cards use a non-virtualized `UniformGrid` panel, so Tab visits every load card in order again.** Restoring `ItemsControl` keeps every input in the tab order while the tiles still stretch to fill the card width.
- **Hosted receiving step pages no longer add their own outer padding.** The workflow frame margin is the single page margin across PO Entry, Receiver Selection, Part Selection, Load Entry, Weight/Quantity, Heat/Lot, Package Type, Review, Manual Entry and Edit Mode.
- Files: `Views/View_Receiving_WeightQuantity.xaml`, `Views/View_Receiving_PackageType.xaml`, `Views/View_Receiving_HeatLot.xaml`, `Views/View_Receiving_POEntry.xaml`, `Views/View_Receiving_PartSelection.xaml`, `Views/View_Receiving_ReceiverSelection.xaml`, `Views/View_Receiving_Review.xaml`, `Views/View_Receiving_EditMode.xaml`, `Views/View_Receiving_ManualEntry.xaml`.

## 2026-12-22 - Step cards and the shared footer share the Fluent layout

- **The Weight/Quantity, Package Type, and Heat/Lot step cards now use one metadata strip with dot-divided Part, PO, and description values and pill badges on the right.** Each Load Quantities grid sits in its own card with a list-icon header, and Weight/Quantity moves Current Total into that header and slims the pulsing Packing Slip reminder beside Auto Fill.
- **The shared shell footer uses a top divider, a layer surface, and 32px, 6px-rounded buttons.** Active mode chips take a subtle fill, the right action group uses 8px spacing, and the help button shares the same corner radius.
- Files: `Views/View_Receiving_WeightQuantity.xaml`, `Views/View_Receiving_PackageType.xaml`, `Views/View_Receiving_HeatLot.xaml`, `Views/View_Receiving_LoadEntry.xaml`, `ViewModels/ViewModel_Receiving_PackageType.cs`, `ViewModels/ViewModel_Receiving_HeatLot.cs`, `MainWindow.xaml`, `Module_Core/Helpers/UI/Helper_ShellBrush.cs`, `Module_Core/Themes/HelpButton.xaml`.

## 2026-12-22 - Load Entry cards align inputs and refresh recommended locations

- **The Load Entry summary card groups Part, PO, and the part description in a metadata strip.** A divider separates the strip from the inputs, and the remaining-quantity readout sits in a pill badge on the right instead of under the inputs.
- **Number of Labels and Location now share one aligned 50/50 row.** Both labels use the same text style and both inputs stretch across equal columns; the lookup control collapses its own header when none is supplied so the input heights line up.
- **Recommended Locations tiles show location, activity, and on-hand stock at a glance.** Each fixed-width tile in the left-aligned horizontal strip carries a folder badge, the location and activity lines on the left, and the on-hand quantity in accent text on the right. Recommendations now carry the latest activity date from Infor Visual.
- **The activity date is the last transfer of any kind for that location and material.** The tile reads `Last Activity: MM/dd/yyyy`, and the card is wide enough for the longer label. `16_GetReceivingLocationEvidence.sql` now returns `LocationLastActivityDate` from every `INVENTORY_TRANS` row for the part, warehouse, and location; the shared `receiving_location_evidence` mirror shape in `MTM_Waitlist` carries the same column.
- Files: `Views/View_Receiving_LoadEntry.xaml`, `Models/Model_ReceivingRecommendedLocation.cs`, `Services/Service_ReceivingLocationReconciliation.cs`, `ViewModels/ViewModel_Receiving_LoadEntry.cs`, `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml`, `Database/InforVisualScripts/Queries/16_GetReceivingLocationEvidence.sql`, `Module_Core/Models/InforVisual/Model_InforVisualLocationEvidence.cs`, `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs`, `Module_Core/Services/Database/Service_InforVisualConnect.cs`.
- Tests: `Service_ReceivingLocationReconciliationTests`, `Service_InforVisualConnectTests`.

## 2026-12-16 - Receiving estimates remaining loads and offers partial auto-fill

- **The PO's remaining quantity is estimated in loads/skids.** A read-only procedure combines receiving history and the active label data table, excluding reprints, into a per-part average weight/quantity. Guided Part Selection and the By Receiver table show the historical average and an expected remaining package count. The Success screen, just under Save Details, shows the average including this receipt's loads with those loads subtracted from the remaining PO quantity.
- **Partially entered load pages offer to auto-fill before continuing.** Weight/Quantity, Heat/Lot, and Package Type ask whether to fill the blank rows when some are filled; choosing No stays on the page, and an all-empty page keeps the existing validation.
- Files: `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetPartPackageAverages.sql`, `Helpers/Helper_ReceivingPackageEstimate.cs`, `Helpers/Helper_ReceivingAutoFill.cs`, `Services/Service_ReceivingPackageEstimate.cs`, `ViewModels/ViewModel_Receiving_PartSelection.cs`, `ViewModels/ViewModel_Receiving_ReceiverSelection.cs`, `ViewModels/ViewModel_Receiving_Workflow.cs`, `Views/View_Receiving_PartSelection.xaml`, `Views/View_Receiving_ReceiverSelection.xaml`, `Views/View_Receiving_Workflow.xaml`.
- Tests: `Helper_ReceivingPackageEstimateTests`, `Helper_ReceivingAutoFillTests`, `Service_ReceivingPackageEstimateTests`, `ViewModel_Receiving_EstimateSurfacesTests`, `ViewModel_Receiving_PartSelectionTests`, `View_Receiving_ReceiverSelectionColumnsTests`.
- 2026-12-16 follow-up: auto-fill now also fills leading blank rows from the first entered value, and the preview resolves its printer and driver block in the worker setup before opening.
- 2026-12-16 print order: duplicate-queue rows, master-label source rows, and reprint history rows now come back in database entry order so the picker, preview, and printed label sequence stay in the order the rows were saved.
- 2026-12-16 saved-label groups: the saved-label picker receives each receiving load's batch key and save timestamp so rows saved together in one guided sequence appear in one collapsible panel.
- 2026-12-18 saved-label groups no longer split when a save crosses a second: `sp_Receiving_LabelData_InsertWithTimestamp` takes `p_created_at`, and both receiving save DAOs pass one timestamp for the whole save so all rows of a batch share the same group key. The three already-split MMC0000652 queue rows were aligned to the same `created_at`. The legacy 35-parameter `sp_Receiving_LabelData_Insert` stays deployed for live builds that predate `p_created_at`, using the table's default timestamp, so live and current builds both save successfully.

## 2026-12-15 - Receiving button panel prints blank labels

- **The shell action bar offers Print Blank Label.** The new button opens a small selection window: the blank label type is editable, defaults to Receiving, offers the application's label types, and accepts a free-hand type name; the label count is chosen between 1 and 50. The labels open in the shared print preview with writing lines in place of the data fields.
- Files: `ViewModels/ViewModel_Receiving_Workflow.cs`, `ViewModels/ViewModel_Receiving_BlankLabelDialog.cs`, `Dialogs/Dialog_Receiving_BlankLabel.xaml`, `Dialogs/Dialog_Receiving_BlankLabel.xaml.cs`, `Module_Core/Models/UI/Model_ShellActionBarState.cs`, `Module_Shared/ViewModels/ViewModel_Shared_ShellActionBar.cs`, `MainWindow.xaml`.
- Tests: `ViewModel_Receiving_BlankLabelDialogTests`, `ViewModel_Receiving_ShellActionTests`, `ViewModel_Receiving_WorkflowTests`.

## 2026-12-15 - Clear Label Data previews the receiving rows it will archive

- **Clear Label Data now opens the shared preview modal.** The confirmation lists each queued receiving row with its part, PO/non-PO and location context, quantity and owner. The modal turns red only for an Admin or Developer Shift-click; a Shift-click without clear-all access falls back to clearing only the signed-in operator's rows.
- Files: `ViewModels/ViewModel_Receiving_Workflow.cs`, `Helpers/Helper_ReceivingClearLabelData.cs`.
- Tests: `Helper_ReceivingClearLabelDataTests`.

## 2026-12-14 - New heat/lot presets keep their casing

- **Custom preset names are recognised by the uppercase guard too.** The heat/lot textbox and the
  load model kept their own hardcoded copies of the five original preset names, so a preset added
  from the dropdown was still forced to uppercase when applied. Both now share one registered list,
  and the page registers the names loaded from settings so new presets keep the casing they were
  saved with.
- Files: `Module_Core/Behaviors/Behavior_TextBoxCharacterCasing.cs`,
  `Module_Receiving/Models/Model_ReceivingLoad.cs`,
  `Module_Receiving/ViewModels/ViewModel_Receiving_HeatLot.cs`.
- Tests: `Behavior_TextBoxCharacterCasingTests.NormalizeText_ShouldPreserveRegisteredPresetCasing_WhenCustomPresetIsUsed`,
  `ViewModel_Receiving_HeatLotPresetTests.ApplyHeatLotPreset_ShouldPreserveCustomPresetCasing_WhenCustomPresetComesFromSettings`.

## 2026-12-14 - The receiver search matches any readable column

- **The search covers every column, visible or not.** The By Receiver search only compared the
  receiver number and part number, so a term from the PO, vendor, warehouse, location, quantity or
  received date found nothing. It now matches every readable field, including the hidden columns,
  with dates accepted as `MM/dd/yyyy` or `yyyy-MM-dd`.
- Files: `ViewModels/ViewModel_Receiving_ReceiverSelection.cs`,
  `Settings/ReceivingSettingsDefaults.cs`.
- Tests: `ViewModel_Receiving_ReceiverSearchTests.SearchText_ShouldMatchReadableColumn_WhenTheTermIsInThatColumn`.

## 2026-12-14 - A revisit no longer saves the receipt twice

- **The save runs once.** The receiving view model listened to the shared workflow's `StepChanged`
  forever, so navigating Receiving → Dunnage → Receiving left the first view model subscribed. Both
  handled `Saving`, saved the same session concurrently, and one advanced to Complete before the
  visible page had a save result — briefly showing the null-result "Save Failed" page before the
  success arrived. The view model now activates/deactivates with its page, matching the scanner
  workbench lifecycle.
- **Every hosting view model detaches.** The root view model and all nine hosted step view models now
  activate/deactivate with the page, so a superseded Receiving page keeps no `StepChanged` listener
  and cannot run duplicate refreshes.
- Files: `ViewModels/ViewModel_Receiving_Workflow.cs`,
  `Views/View_Receiving_Workflow.xaml.cs`, and the step view models under `ViewModels/`.
- Tests: `ViewModel_Receiving_WorkflowTests.Deactivate_ShouldIgnoreStepChanges_WhenDeactivated`.

## 2026-12-14 - A reprint keeps its weight through the archive

- **The archive now carries `weight_quantity`.** Clearing label data to history left the column out,
  so a history row queued for reprint had a NULL weight and the saved-label list and native tag showed
  0 while LABELVIEW printed the correct `quantity`. The archive copies the weight, the reprint queue
  falls back to `quantity` for older history rows, and the queue reader returns the effective weight.
- Files: `sp_Receiving_LabelData_ClearToHistory.sql`, `sp_Receiving_LabelData_InsertFromHistory.sql`,
  `sp_Receiving_LabelData_GetAll.sql`.
- Tests: `StoredProcedureInitialCoverageIntegrationTests` covers the archive and reprint copies.

## 2026-12-11 - Heat/Lot presets are a list the operator can add to, and Apply says Apply

- **The five preset fillers were compiled into the page.** "Refer to Vendor Tag", "N/A", "Old Coil",
  "Old Flatstock" and "Old Product" were a literal array in `ViewModel_Receiving_HeatLot`, so a sixth
  name nobody had anticipated could not be added at all. The list now comes from the site-wide setting
  `Receiving.UiText.HeatLot.PresetFillers` (`settings_universal`, scope `system`) — not a per-user
  value, because the words written on a heat tag are the same for every operator and a name added at
  one terminal has to be offered at the next. It is re-read every time the page is entered, not only
  when the application starts, so another terminal's new name is there without a restart.
- **A name can be added from the page.** The preset box is editable: type the name, press the plus
  button, and the name is saved into the list and selected. A name that is already a preset is never
  stored twice — the box takes the stored spelling instead — and the page reads the list back after
  saving, so it shows what the next terminal will load rather than what it hoped it stored.
- **The palette icon is now a button that says what it does.** The glyph gave no hint that it wrote
  the preset into every load, so it is the word **Apply** with the same tooltip. Adding has its own
  button with a tooltip of its own (`Tooltip.Button.AddHeatLotPreset`). The row reads as one control
  strip: the preset box, Apply, the add button and Auto-Fill are all 32 px tall, so their baselines and
  edges line up instead of each sizing itself to its own padding.
- **The five original names are seed data now.** `SeedData/07_seed_settings_receiving_heatlot_presets.sql`
  writes them into `settings_universal` for a database that has no row yet, sets `default_value` so a
  reset lands on them, and deliberately leaves a list that already holds names alone. It has been run
  against the live database, where the row already held the five names and is unchanged.
- Files: `ViewModels/ViewModel_Receiving_HeatLot.cs`, `Views/View_Receiving_HeatLot.xaml`,
  `Module_Core/Services/Help/Service_Help.cs`,
  `Database/Database_Deployment/Sql_Files/SeedData/07_seed_settings_receiving_heatlot_presets.sql`.
- Tests: `ViewModel_Receiving_HeatLotPresetTests` covers adding a name (saved site-wide, in order),
  the duplicate case, the blank box, the stored list being re-read on entry, and a stored value that
  is not a list falling back to the five original names.

## 2026-12-11 - The end-of-receipt print buttons say what they are doing, and wait less

- **The finish page's print buttons open a status page, not a frozen window.** Print Receiving Labels and
  Print Mini Receiving Labels now run inside one shared status window
  (`IService_SharedProgressStatus`): it names the step being done — reading the welded-coil and lot-marking
  lists, laying out the tags, rendering the pages, opening the preview — and closes as soon as the preview
  is on screen, so the operator is told what the wait is for instead of watching an unresponsive page.
- **The two part lists are read at the same time.** They answer unrelated questions and neither needs the
  other's answer, so reading them side by side removes one whole round trip from every print.
- **The per-part scrap lookups run side by side.** A receipt of thirty coils asked Infor Visual thirty
  times, one after another; the same questions are now asked four at a time, which is the whole reason a
  multi-coil print felt slower than a single-coil one.
- Files: `ViewModels/ViewModel_Receiving_Workflow.cs`, `Helpers/Helper_ReceivingLabelScrapType.cs`.
- Tests: `ViewModel_Receiving_PrintScopeTests` and the scrap-type tests cover the unchanged results — the
  same tags, the same scrap words, in the same order.

## 2026-12-11 - A welded coil's receiving tag carries the weld notice

- **Every receiving print path now passes the welded-coil list to the tag.** `settings_weldedcoils` is the
  list the material handlers work from, and the tag built from it draws the welder with **WELDED** under it
  instead of the company logo. `Helper_ReceivingLabelContent.Build` takes an optional welded-part set;
  `IService_MySQL_Receiving.GetWeldedCoilPartsAsync` reads the list through the Welded Coils tool's service
  (active rows only, matched without regard to case), and both the receipt's own print actions and the saved
  rows pass it. The Reprint page reads the same list through `IService_Reprint_Receiving`.
- **A list that cannot be read prints the logo.** The weld graphic is an instruction, so a failed read never
  invents one; the warning names the reason and the tag prints what it printed before.
- Files: `Helpers/Helper_ReceivingLabelContent.cs`, `Contracts/IService_MySQL_Receiving.cs`,
  `Contracts/IService_Reprint_Receiving.cs`, `Services/Service_MySQL_Receiving.cs`,
  `Services/Service_Reprint_Receiving.cs`, `ViewModels/ViewModel_Receiving_Workflow.cs`,
  `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`.
- Tests: `Helper_ReceivingLabelContentTests` covers the case-insensitive match, an unlisted part and an
  unknown list; `Label_ReceivingTemplateTests` covers the swap and the caption.

## 2026-12-10 - A marked lot's print run offers its cut-out cards

- **The print control grows a Lot Code Cards button when it matters.** A saved row is flagged
  `RequiresLotCode` when its lot carries a heat number and a marking shape, which is only ever the case for
  a part on the lot-marking enabled list; when at least one ticked row is flagged, the shared control shows
  **Lot Code Cards**, and hides it again when the last such row is cleared. Nothing is shown for a run of
  unmarked parts.
- **The window is one row per lot.** `View_Receiving_LotCodeCardsDialog` lists each unique lot number from
  the ticked labels with the parts it covers, its marking in words, and a sheet count held between one and
  twenty (default one). The shared date range flyout sets the days the report covers, and it opens on the
  days the ticked labels themselves were received.
- **One Print sends the cards, then the report if asked.** The cards are built by
  `Helper_ReceivingLotCodeCards` (one card per lot, marking read through `Helper_ReceivingLabelContent` so a
  card and its tag cannot disagree) and print on the normal label's setup. The optional **Heat / Lot
  Markings** report is `Helper_Tool_LotMarkingPrintDocument` for the chosen range, printing on normal print
  paper. A refused or cancelled card run stops there: a report about cards that never printed describes
  nothing.
- **The preview closes itself once a job is spooled.** The same change applies to every print surface: the
  window goes as soon as the spooler has the job, and stays open only when the send failed, on the reason and
  the same button as a second attempt.
- Files: `Helpers/Helper_ReceivingLotCodeCards.cs`, `Models/Model_ReceivingLotCodeCardRow.cs`,
  `ViewModels/ViewModel_Receiving_LotCodeCards.cs`, `Views/View_Receiving_LotCodeCardsDialog.xaml(.cs)`,
  `ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Shared` saved-label control and preview view model,
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Tests: one card per lot with the parts joined, no card without a lot number, the sheet count held to its
  range and falling back to one on an empty box, one sheet per counted sheet, the report sent only when asked
  and only after the cards went out, and the button appearing and going with the selection.
- **The card sheet passes the pre-print rules.** The label rules refuse a job whose page has no element named
  `Part ID` with a value, which is why the first card carries that name and the other seven are numbered
  (`Part ID 2` … `Part ID 8`); without it the cards were refused with "Tag 1 has no value for 'Part ID'".
  A card whose part is genuinely blank is still refused.
- **The card window is a page in its own window**, with one Close button: `View_Receiving_LotCodeCardsWindow`
  hosts `View_Receiving_LotCodeCardsPage` and closes when the page raises `CloseRequested`. It is built fresh
  for each run from a `Func<…>` in the container, because a window cannot be shown twice.
- **A part taken off the lot-marking list prints no lot code.** A saved row keeps the shape code it was
  given while its part was marked, so the tag used to print a code for a part that no longer gets one.
  `Helper_ReceivingLabelContent.Build` now takes the lot-marking tool's enabled parts
  (`IService_MySQL_Receiving.GetLotMarkingEnabledPartsAsync`, also surfaced through the reprint service) and
  leaves the marking off a part the list does not name; every receiving print path — the receipt's labels,
  the miniature, the repeat, the saved rows, the cards and the reprint page — passes it. A list that cannot
  be read prints what each row carries, because hiding a valid code is worse than printing one. The row's
  `RequiresLotCode` flag follows the same rule, so the cards button no longer appears for a disabled part.

## 2026-12-09 - Print Saved Labels sits beside Print Master Label
- The shell action bar now carries **Print Saved Labels** immediately left of Print Master Label
  (`Model_ShellActionBarState.PrintSavedLabels`, drawn by `MainWindow`). It opens the shared
  `View_Shared_PrintSavedLabelsDialog` on the rows currently saved on `receiving_label_data`, so a
  receipt that was already saved can be printed again without re-entering it.
- The control lists each saved row with a tick box and offers **Print Normal Label** and **Print Mini
  Label**; both go through the one preview, and the tags are built from the same
  `Helper_ReceivingLabelContent` mapping the save path uses, so a reprinted tag says what the first one did.
- **The button is disabled while the label data table is empty.** The slot shares
  `CanClearLabelData` with the Clear Label Data button (`HasActiveLabelDataAsync()`), so it only lights up
  when there is something the control can print.
- Files: `ViewModel_Receiving_Workflow` (command, loader, print delegate, shell slot).

## 2026-12-10 - The Label Overlay is gone

- The Label Overlay is deleted: its two dialogs and two window hosts, its view model, both services, its
  three print helpers, its nine models, its enum and both contracts. Nothing replaces them.
- **Why it was safe.** The receiving tag draws the lot's marking itself from the load's own shape and colour
  code, so the pass that stamped an already printed tag had nothing left to do (FR-048). The check that
  proves it is a test rather than a reading: `Helper_ReceivingLabelContentTests` builds a tag from a `TEST-`
  load and finds its glyph, caption and fill colour on the tag.
- The second `Helper_PrinterDevMode` went with it. The surviving copy is `Module_Shared`'s, which is the one
  that carries the field-offset and printer-name fixes.
- Removed with it: the shell action bar's `Overlay` chip and its `MainWindow` button, the review page's
  **Save & print symbol** button and its handler, the receiving workflow's two command factories, and the
  hidden slot the Dunnage shell action bar assigned to the same chip. The review page's symbol card stays and
  now says the truth: each tag prints its own symbol, so no second pass is needed.
- **The storage finding**, recorded rather than acted on: the five `Receiving.LabelOverlay.*` keys and the
  `Receiving.UiText.Shell.Overlay` caption are gone from the key set, the defaults map and the settings
  manifest, but their rows in the MySQL settings table were **not** deleted. No schema change was made and no
  stored procedure was touched; dropping the orphaned rows is the owner's decision and is listed as an open
  item.
- Feature: the unified print refactor (T111–T120).
- Tests: eight overlay fixtures deleted; `ShellOverlayAbsenceTests` added, which reads the shell and the
  settings surfaces by reflection so a slot or a key that creeps back fails the suite.

## 2026-12-08 - The reprint archive keeps the part type

- Found while checking a reprinted tag that printed "ID" and "Receiving Tag" instead of "Coil ID" and
  "Coil Tag": `sp_Receiving_LabelData_ClearToHistory` copied the queue row into `receiving_history`
  without `part_type`. History has the column, `sp_Receiving_LabelData_InsertFromHistory` copies it, and
  the original queue insert fills it — the archive step was the only place it was dropped, so every
  history row carried NULL and every reprint inherited it.
- The archive now carries `part_type`, so a reprinted tag names the part type exactly as the original
  did. Rows already archived keep their NULL and cannot be recovered; they reprint as before.
- The procedure's header now records the rule: a column the label reads must be carried by this copy,
  or the reprint is the copy that goes wrong.

## 2026-12-08 - The receiving tag prints its own lot marking

- A marked tag now carries its lot symbol on the tag itself, so the separate overlay pass is no longer
  part of receiving. `Helper_ReceivingLabelContent` carries the marking from the load's heat codes and
  `Module_LabelPrinting` draws it in the tag's free gutter, at the position the overlay used.
- The finish page no longer shows the "Colored symbol needed" reminder or its overlay button. The
  overlay screen, its cut-out card sheet and its print settings are untouched and still reachable from
  the action bar until they are retired.

## 2026-12-08 - An open label is focused instead of opened twice

- Corrected later the same day: the focus attempt below was removed. Raising LABELVIEW's window with
  user32 calls shrank that window and then closed LABELVIEW, so every label button now just hands the
  file to the Windows shell, exactly as the MainWindow footer buttons always did. LABELVIEW 2022 is a
  single-instance program — the shell raises its one window and switches it to the requested label, so
  opening the same label twice is impossible and there is nothing for the application to focus.
- Every end-of-workflow label button opens its label through the same launcher as the footer buttons:
  the finish page's Print Label and Print Mini Label, the Dunnage workflow, Volvo shipment entry, the
  shared master-label dialog and the Reprint Labels page.
- The Reprint Labels receiving page gained the same two print routes at the end of its own workflow,
  with Shift-click printing through `Module_LabelPrinting` instead of opening LABELVIEW.
- Shift-click on the finish page now prints only the labels the receipt that was just saved created.
  The save clears the session, so the old code printed nothing at all; the labels are now held before
  the save and printed from that snapshot, and a press before the save saves first so the tags printed
  are always the tags the save created.

## 2026-12-08 - Print Label prints from the app on Shift-click

- The finish page's **Print Label** button now has two routes. A plain click still opens the receiving
  label in LABELVIEW; holding Shift prints the queued tags from `Module_LabelPrinting`, which draws the
  label itself, so the tag no longer needs LABELVIEW installed or licensed.
- `ViewModel_Receiving_Workflow` gained `PrintLabelsNativelyCommand`. It maps the saved session loads to
  label values through `Helper_ReceivingLabelContent`, which follows the same rules the label-queue insert
  uses (rounded quantity, date-only transaction date, `Nothing Entered` location, per-part "x of y"
  counter), so a natively printed tag says what a LABELVIEW tag says.
- A failed job reports the printer's own reason in the status bar instead of opening a dialog.
- Tests: prints the queued tags, refuses an empty session, and reports a printer failure.

## 2026-12-07 - Print Master Label

- New `Print Master Label` action on the completion label panel. It opens the shared master label dialog with the signed-in operator's current Receiving rows, after resolving the master label path (footer button, user key, system fallback).
- `ResetLabelDataAsync` now clears that operator's Receiving master labels after the label queue clear succeeds; its clear-everything form clears every operator's Receiving master rows. The existing Admin/Developer gate is unchanged.
- Feature: `specs/019-master-label-print`.

## 2026-12-07 - Edit Mode saves only the rows that changed

- Opening Edit Mode and pressing Save used to send every row on screen to `sp_Receiving_LabelData_Update` / `sp_Receiving_Load_Update`, so an untouched page rewrote the whole table.
- Each loaded row is now snapshotted from the fields the update procedures write. A save sends only rows whose snapshot moved, rows a batch apply marked pending, and new rows; deletes still send only the rows removed.
- A save with nothing changed reports `No changes to save.` and writes nothing. A value changed and then changed back counts as unchanged.
- The Reprint handoff now names the rows that were actually written instead of the whole filtered list.
- Tests: one edited row out of three is the only one sent, an untouched page writes nothing, and a reverted edit writes nothing.

## 2026-12-07 - Print Label and Print Mini Label at the end of the workflow

- The finish page now offers `Print Label` and `Print Mini Label` side by side, both gated on `CanPrintLabels` so they appear once the save has queued labels.
- `Print Mini Label` resolves through the same three stores as the main label: the operator's Mini Receiving footer button, `Receiving.UserLabels/MiniReceivingLabelPath`, then `Receiving.Labels.MiniReceivingLabelPath`. It previously read the system key alone, which no screen writes, so it always redirected to settings.
- `IService_ReceivingLabelPathResolver` gained `ResolveMiniAsync()`.

## 2026-12-07 - Edit Mode crash fixed: the page checkbox left the grid header

- Opening Edit Mode crashed the app with `System.NotSupportedException: Content does not support UIElement; use ContentTemplate instead.` The toolkit `DataGrid` (`CommunityToolkit.WinUI.UI.Controls` 7.1.2) assigns every column header to a `ContentControl.Content`, and WinUI 3 refuses a `UIElement` there, so the header `CheckBox` threw the first time the grid applied its template.
- The page-level tick now sits in the footer beside the pagination controls and still selects only the visible page. The checkbox column keeps an empty, unsortable header.
- No view model or test change was needed: the same `IsPageSelectionChecked` and `SelectPageAccessibleText` members serve the new position.

## 2026-12-07 - Optional Print Labels button on the finish page

- The Receiving finish page now offers a `Print Labels` button. It is optional: the labels are already queued by the time it appears, and pressing it only opens the receiving label file in LabelView so the operator can print.
- The button appears when the finish page has queued labels (`CanPrintLabels` is the complete page plus `LabelQueueSuccess`). A save whose label queue failed leaves it hidden.
- Path resolution now lives in one shared service, `Service_ReceivingLabelPathResolver`: the operator's Receiving button path, then `Receiving.UserLabels/ReceivingLabelPath`, then `Receiving.Labels.ReceivingLabelPath`. Reprint Labels and the finish page both use it, so the two cannot disagree about which file to print.
- A missing LabelView executable or label file opens the LabelView settings page instead of failing silently.
- Tests: four resolver cases, the finish-page command's open and redirect paths, and two visibility cases; the full suite is green.

## 2026-12-05 - Reconciliation acknowledgement gate and the batch window below 900 pixels

- FR-018: Save and Finish now refuses to reach storage while the selection sits outside tolerance and the acknowledgement is unticked. The check runs before any write, so no source mode (memory, label queue or history) can persist an unacknowledged out-of-tolerance batch.
- FR-017: the acknowledgement is dropped when the set of ticked skids changes, even if the totals happen to land on the same value, and it survives a refresh that leaves the comparison untouched. Select-all-matching and Clear Selection now recompute the comparison, which they never did because those rows raise no row-level change.
- FR-035: the batch window's preview lists every field, and `Only the fields that change` (on by default) trims it to the ones that move.
- FR-036: every finding shows the skids it affects, not only the sentence.
- FR-037: Apply is disabled while a blocking finding stands, and stays enabled behind the acknowledgement for a confirmation finding.
- FR-065: the batch window's field row reflows below a 900 pixel window width, stacking the toggle, the current value, the operation and the new value instead of squeezing them into fixed columns.
- The batch report and the Reprint banner name the operator, and the remaining operator-facing messages in the batch window and the hand-off come from settings keys.
- `CoreWebView2.PrintToPdfAsync` exists in the pinned Windows SDK projection and compiles with `Environment.CreatePrintSettings()`; the solution builds against it. Its runtime behaviour was not exercised in this environment, and a failed save falls back to a message that points at the print page's own Save as PDF.

## 2026-12-04 - Batch skid edit and batch report

- Edit Mode gained a selection bar (count, combined total, distinct parts and locations), a reconciliation strip with the configurable `BatchEdit.ReconciliationTolerance`, and a `Batch Edit` window that previews and applies field changes across the selection in memory only.
- A successful save publishes a session-only batch handoff to Reprint Labels: id `B-YYYYMMDD-NNN`, source and target part, skids and load identifiers, locations, selected and expected totals, variance, operator, and source mode. A failed save publishes nothing; a short save reports how many rows did not save and leaves those rows marked.
- The batch report reuses `Model_FormattedReportDocument` through the new `Service_ReceivingBatchReport` and is shown in `Dialog_Receiving_BatchReport` with print and Save as PDF.
- `Helper_PrintDocumentHtml` moved from `Module_ShipRec_Tools/Helpers` to `Module_Core/Helpers`, so one copy of the page CSS and print script serves every report; its five call sites were re-pointed.
- Save log lines now carry the batch id, so one batch's sequence can be followed in the log.
- Both open decisions were approved by the receiving owner on 2026-12-05: OD-002 (one change to `sp_Receiving_History_GetForReprint`, no schema change) and OD-003 (tolerance of 25, absolute, in the selected skids' unit, configurable).

## 2026-12-04 - Date range flyout on the shared control

- The filter-date flyout in `View_Receiving_EditMode` now hosts `Control_Shared_DateRangeFlyout` instead of its own copy of the pickers.
- The five preset buttons moved into `PresetContent` and sit in an `Auto`/`*` grid, so the row spans the popup edge to edge while each button keeps its natural width.
- The start and end boxes now stretch to the popup width and line up with the preset row and the `Apply Date Range` button; `to` stays centred between them.
- Behaviour unchanged: the same commands, labels, active-button backgrounds, and placeholders are bound, and the flyout still closes when a range is applied.

## 2026-12-01 - Private field naming

- Renamed 25 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 41 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - Removed three dead members

- Deleted `ViewModel_Receiving_EditMode.CanReprintFromHistory` and `TryLoadFromDefaultLabelDataAsync`, neither of which had a caller.
- Deleted the `_currentLabelDataPath` field, which only the removed method read.
- Deleted `ViewModel_Settings_Receiving_UserPreferences.ReplaceVendorVariableMappings` and `DeserializeVendorVariableMappings`, plus `CreateDefaultVendorVariableMapping` which only the latter used.
- Source: `cleanup-findings.json` `unused-member` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Six async void conversions - Module_Receiving part

- Converted `ViewModel_Receiving_POEntry.InitializeAsync` from `async void` to `async Task`. Its one caller is the constructor, which now discards explicitly with `_ = InitializeAsync();`; the method keeps its own `catch`, so nothing escapes to the synchronization context.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.

## 2026-12-01 - Part-number rules moved out of view code

- Moved the canonical PO-number rule out of `View_Receiving_ManualEntry` into `Helper_ReceivingPoNumber.FormatCanonical`, with tests for the zero-padding, the `PO-`/`PO` prefix, the blanket `B` suffix, and the unrecognised shapes.
- Moved the part-padding settings load out of `View_Receiving_EditMode`, `View_Receiving_POEntry` and `View_Receiving_ManualEntry` into the view models, which now call the one shared parser.
- Replaced the duplicated "resolved value unless blank, else formatted, trimmed" rule in the edit-mode lookup handlers with `Model_SharedLookupValidationResult.CanonicalValue`.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.


## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 92 finding(s) resolved.
- `xaml.no-raw-fontsize`: 49 finding(s) resolved.
- `layout.file-scoped-namespace`: 41 finding(s) resolved.
- `naming.static-field-s`: 25 finding(s) resolved.
- `mvvm.thin-codebehind`: 14 finding(s) resolved.
- `async.no-async-void`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.


