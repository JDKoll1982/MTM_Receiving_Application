<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-21
- Quick TOC:
  - Line 27-42: ## 2026-12-21 - Volvo discrepancy editing and Fluent preview dialogs
  - Line 43-48: ## 2026-12-16 - Volvo footer print actions move into a Print menu
  - Line 49-54: ## 2026-12-15 - Clear Label Data previews the Volvo rows it will archive
  - Line 55-64: ## 2026-12-15 - Volvo print row trimmed to the two working actions
  - Line 65-73: ## 2026-12-14 - Volvo shipment card padding and discrepancy colour
  - Line 74-85: ## 2026-12-14 - Add Part dialog follows the shipment mock-up
  - Line 86-89: ## 2026-12-11 - Shipment history filters by the shared date flyout
  - Line 90-101: ## 2026-12-09 - Print Saved Labels sits beside Print Master Label
  - Line 102-112: ## 2026-12-10 - Print Label prints the application's own Volvo tag
  - Line 113-118: ## 2026-12-07 - Print Master Label and Print Label
  - Line 119-124: ## 2026-12-07 - Print Label and Print Mini Label at the end of the shipment
  - Line 125-130: ## 2026-12-04 - Date range row uses the shared control
  - Line 131-138: ## 2026-12-01 - Removed dead interfaces, a dead model and a dead helper
  - Line 139-144: ## 2026-12-01 - Three async void shipment members
  - Line 145-160: ## 2026-12-01 - Convention remediation (specs 011, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-21 - Volvo discrepancy editing and Fluent preview dialogs

- **An existing line discrepancy can be edited.** The File Discrepancy row now puts Edit between
  Report and Remove; it enables only when the line has a discrepancy and opens the same editor
  prefilled with the current expected skid count and note. Files:
  `Views/View_Volvo_ShipmentEntry.xaml`, `Views/View_Volvo_ShipmentEntry.xaml.cs`,
  `ViewModels/ViewModel_Volvo_ShipmentEntry.cs`.
- **Generated Label Data and Email Preview share the layered dialog design.** Both use a rounded
  bordered dialog surface, a top-right close control, custom footers with a primary accent action,
  card-backed table/preview containers and theme-aware text hierarchy. The label table right-aligns
  numeric columns and ellipsizes Description; the email metadata fields ellipsize their display
  text while the full recipient/subject values remain the clipboard source. Files:
  `Views/View_Volvo_GeneratedLabelDataDialog.xaml`, `Views/View_Volvo_GeneratedLabelDataDialog.xaml.cs`,
  `Views/View_Volvo_EmailPreviewDialog.xaml`, `Views/View_Volvo_EmailPreviewDialog.xaml.cs`.
- Tests: `View_Volvo_ShipmentEntryContractTests`.

## 2026-12-16 - Volvo footer print actions move into a Print menu

- **The two Volvo print actions now share one Print flyout.** The shipment footer shows a single Print menu containing `Print Volvo Label(s)` and `Print Master Volvo Label(s)`.
- Files: `Views/View_Volvo_ShipmentEntry.xaml`.
- Tests: `View_Volvo_ShipmentEntryContractTests`.

## 2026-12-15 - Clear Label Data previews the Volvo rows it will archive

- **Volvo shipment Clear Label Data now opens the shared preview modal.** The confirmation lists each queued generated-label row with its part, shipment, date, quantity, skid and owner. The modal turns red only for an Admin or Developer Shift-click; a Shift-click without clear-all access falls back to clearing only the signed-in operator's rows.
- Files: `ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `Helpers/Helper_VolvoClearLabelData.cs`.
- Tests: `Helper_VolvoClearLabelDataTests`.

## 2026-12-15 - Volvo print row trimmed to the two working actions

- **The LabelView flyout menu and the Print Saved Volvo Label(s) button were removed.** The shipment
  action row now offers only `Print Volvo Label(s)` and `Print Master Volvo Label(s)`.
- Removed the view-model commands, the saved-label dialog factory, the LabelView launcher dependency and
  the saved-row state that served them.
- Files: `Views/View_Volvo_ShipmentEntry.xaml`, `ViewModels/ViewModel_Volvo_ShipmentEntry.cs`.
- Tests: `View_Volvo_ShipmentEntryContractTests` pins the two remaining actions and the absence of the
  LabelView flyout and saved-label button; `ViewModel_Volvo_LabelPrintTests` covers `Print Volvo Label(s)`.

## 2026-12-14 - Volvo shipment card padding and discrepancy colour

- **The expanded card body aligns with the header and the discrepancy block uses theme colours.**
  Added the missing body padding so the Skids, Qty per Skid, Calculated Piece Count and discrepancy
  sections share the header's inset. Replaced the `LightSalmon`/`DeepPink` discrepancy block with
  `SystemFillColorAttentionBackgroundBrush` and `SystemFillColorAttentionBrush`, and turned its read-only
  value boxes into text so odd padding and underlines no longer appear inside the tinted panel.
- Files: `Views/View_Volvo_ShipmentEntry.xaml`.

## 2026-12-14 - Add Part dialog follows the shipment mock-up

- **The Add Part to Shipment dialog now matches the approved layout.** Replaced the code-built dialog
  with `View_Volvo_AddPartDialog`: Available Parts label, search box with a leading search icon, bordered
  single-line part list, Received Skids field below the list, and the critical error message with its icon
  directly under the skid count. The hidden Location field is gone; the location is still resolved from
  Infor Visual when Add runs.
- Files: `Views/View_Volvo_AddPartDialog.xaml`, `Views/View_Volvo_AddPartDialog.xaml.cs`,
  `ViewModels/ViewModel_Volvo_AddPartDialog.cs`, `Views/View_Volvo_ShipmentEntry.xaml.cs`.
- Tests: `ViewModel_Volvo_AddPartDialogTests` covers alphabetical ordering, search filtering and skid-count
  validation.

## 2026-12-11 - Shipment history filters by the shared date flyout

- The two date boxes on the history ribbon are one Date Range button that opens the shared flyout and applies
  through `FilterCommand`: the same five picks and the same "Apply Date Range" as every other date filter.
## 2026-12-09 - Print Saved Labels sits beside Print Master Label

- The shipment page now carries **Print Saved Labels** immediately left of Print Master Label. It opens the
  shared `View_Shared_PrintSavedLabelsDialog` on the rows currently saved in the Volvo generated-label table
  (`GetVolvoGeneratedLabelDataQuery`), so a queued tag can be printed again without regenerating the
  shipment's labels.
- Volvo has no miniature tag, so the control offers only **Print Normal Label**; the tags are built with
  `Helper_VolvoLabelContent` and shown through the one preview.
- **The button is disabled while the queue is empty.** Its command carries
  `CanPrintSavedLabels` (`!IsBusy && HasActiveQueueRows`), the same availability Clear Label Data uses.
- Files: `ViewModel_Volvo_ShipmentEntry` (command, loader, print delegate), `View_Volvo_ShipmentEntry.xaml`.

## 2026-12-10 - Print Label prints the application's own Volvo tag

- `Print Label` now opens the one shared print preview on the application's own Volvo tag and prints from
  there, instead of launching LABELVIEW. It no longer resolves the LABELVIEW executable.
- What it prints is the signed-in operator's queued tags. The re-queue procedure mints a fresh row id, so a
  queued tag cannot be traced back to the history row it came from; the queue does record the operator who
  queued it, so that is the scope and a colleague's tags are never printed.
- The label file stays reachable from a **LabelView** menu beside the button, so an operator can still use
  LABELVIEW while the native layout waits on the owner's sign-off.
- Feature: the unified print refactor (T109).

## 2026-12-07 - Print Master Label and Print Label

- The shipment entry action row gains `Print Master Label` (the shared dialog over the operator's generated label rows) and `Print Label` bound to the existing `OpenVolvoLabelCommand`. There is no `Print Mini Label` and no mini-label command; Volvo has no mini label.
- `ClearLabelDataCommandHandler` now clears that operator's Volvo master labels after the generated label clear succeeds, or every operator's when `ClearAllRows` is set. The existing authorization gate is unchanged.
- Feature: `specs/019-master-label-print`.

## 2026-12-07 - Print Label and Print Mini Label at the end of the shipment

- The shipment entry action row now offers `Print Label` and `Print Mini Label` beside `Complete Shipment`.
- Both resolve through `IService_SettingsLabelPathResolver`: the operator's footer button (Volvo / Mini Volvo Label), then `Volvo.UserLabels/*`, then `Volvo.Labels/*`.
- New user-scoped key `MiniVolvoLabelPath` and system key `Volvo.Labels.MiniVolvoLabelPath`, with a `Mini Volvo Label` field on the Volvo label-path settings page.

## 2026-12-04 - Date range row uses the shared control

- The history filter bar now hosts `Control_Shared_DateRangeRow` instead of two fixed-width pickers of its own.
- The start and end boxes keep the app-wide caption headers and the centred `to`, and the row keeps its 412 epx share of the ribbon so the status filter and buttons stay put.
- Behaviour is unchanged: the same `StartDate` and `EndDate` properties feed the filter.

## 2026-12-01 - Removed dead interfaces, a dead model and a dead helper

- Deleted the `Module_Volvo/Interfaces/` folder: `IDao_VolvoPart`, `IDao_VolvoShipment`, `IDao_VolvoShipmentLine`. No DAO implemented them and none was registered.
- Deleted `ViewModel_Volvo_ShipmentEntry.FormatRecipientsFromJson`, which nothing called.
- Deleted `Model_EmailRecipient`, which only that helper used.
- Kept `RemovePartFromShipmentCommandHandler`: it is dispatched through `IMediator.Send` from the same view model, so the scan's `unused-type` row is a false finding.
- Source: `cleanup-findings.json` `unused-type` and `unused-member` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Three async void shipment members

- Converted `ViewModel_Volvo_ShipmentEntry.UpdatePartSuggestions`, `AddPart` and `RemovePart` to `Task`. The suggestion refresh is discarded from the generated `partial void` change handler, which already catches; the two commands keep the generated `AddPartCommand` because CommunityToolkit strips a trailing `Async` from the method name.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.


## 2026-12-01 - Convention remediation (specs 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 16 finding(s) resolved.
- `mvvm.thin-codebehind`: 5 finding(s) resolved.
- `async.no-async-void`: 4 finding(s) resolved.
- `xaml.no-raw-fontsize`: 3 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.


