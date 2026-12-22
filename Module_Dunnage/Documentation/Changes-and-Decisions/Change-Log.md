<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-22
- Quick TOC:
  - Line 21-24: ## 2026-12-22 - Enlarged dunnage images name the part and category
  - Line 17-21: ## 2026-12-16 - Saved-label picker groups dunnage rows by receiving sequence
  - Line 23-33: ## 2026-12-15 - Clear Label Data previews the dunnage rows it will archive
  - Line 35-45: ## 2026-12-09 - Print Saved Labels sits beside Print Master Label
  - Line 30-42: ## 2026-12-10 - Print Label and Print Mini Label print the application's own tags
  - Line 44-48: ## 2026-12-07 - Print Master Label
  - Line 50-54: ## 2026-12-07 - Print Label and Print Mini Label at the review step
  - Line 56-60: ## 2026-12-07 - Image part search: 3 x 5 card grid and faster thumbnails
  - Line 62-66: ## 2026-12-04 - Date range flyout on the shared control
[DOC-META-END]
-->

# Change Log

## 2026-12-22 - Save finishes on a completion page and print moves there

- **Saving Non-Inventoried Labels now opens a completion page modeled on the Receiving finish screen.** It shows the success or failure icon, the loads saved, the save details, and a Start New Entry shell action; the Review page no longer hosts the print card.
- **A part on the no-label list hides the print card.** Its loads are written straight to history, the completion details explain that, and only label parts offer the Dunnage, Mini Dunnage, Master Dunnage and LabelView print actions.
- **The finish page prints only the labels from the save that just finished.** Print Dunnage Label(s) and Print Mini Dunnage Label(s) filter the queue to the loads in the completed save's snapshot, so older rows waiting in the table are not printed.
- **Every dunnage workflow step now shares one outer margin.** Quantity Entry, Details Entry, Review, Edit Mode, Part Selection and Search by Image rely on the workflow frame's 16px margin instead of adding differing inner padding.
- Files: `Views/View_Dunnage_WorkflowView.xaml`, `Views/View_Dunnage_QuantityEntryView.xaml`, `Views/View_Dunnage_DetailsEntryView.xaml`, `Views/View_Dunnage_ReviewView.xaml`, `Views/View_Dunnage_EditModeView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`, `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`, `ViewModels/ViewModel_Dunnage_ReviewViewModel.cs`, `Services/Service_DunnageWorkflow.cs`, `Contracts/IService_DunnageWorkflow.cs`, `Enums/Enum_DunnageWorkflowStep.cs`.

## 2026-12-22 - Dunnage cards and page footers match the shell layout

- **The current-part summary uses a metadata strip with dot dividers and pill badges, and Quantity Entry wraps its load tiles in a Load Quantities card.** The card header carries the Current Total badge and the tiles use 6px-rounded borders.
- **Page footers in the dunnage pages and dialogs use the shared Fluent style.** Part Selection, Type Selection, Review, Edit Mode pagination, the end-of-walk print area, Mini Part Labels, and dialog footers now draw a top divider over a layer surface with 32px, 6px-rounded buttons, and destructive buttons use the critical tint.
- Files: `Views/View_Dunnage_Control_CurrentPartSummary.xaml`, `Views/View_Dunnage_QuantityEntryView.xaml`, `Views/View_Dunnage_TypeSelectionView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_ReviewView.xaml`, `Views/View_Dunnage_EditModeView.xaml`, `Views/View_Dunnage_WorkflowView.xaml`, `Views/View_Dunnage_MiniPartLabelsPage.xaml`, `Views/View_Dunnage_QuickAddTypeDialog.xaml`, `Views/View_Dunnage_QuickAddPartDialog.xaml`, `Views/View_Dunnage_EditPartDialog.xaml`, `Views/View_Dunnage_EditModeColumnChooserDialog.xaml`, `Views/View_Dunnage_Window_ImageCrop.xaml`.

## 2026-12-22 - Enlarged dunnage images name the part and category

- **Shift+clicking a dunnage card image now carries a caption bar along the bottom of the enlarged view.** The part cards (Part Selection and Search by Image) show the part ID in bold with its dunnage category underneath; type cards show the type name. The bar is omitted when there is no caption.
- Files: `Module_Shared/Views/Controls/Control_Shared_ClickToEnlargeImage.xaml`, `Control_Shared_ClickToEnlargeImage.xaml.cs`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_TypeSelectionView.xaml`.

## 2026-12-18 - Raffle loads print the MTM Raffle Label

- **Raffle items keep printing from the Non-Inventoried workflow.** When a saved load's dunnage type is `Raffle`, the mini dunnage print now routes that load to `Label_RaffleTemplate`, which shows the item, quantity, PO number, received-by, and date on a dedicated 6 x 4 Raffle Prize tag with the MTM logo and a gift box graphic. Mixed runs of raffle and non-raffle loads print side by side on the same `mini-labels` setup.
- **Blank synthetic UDC lines are gone.** A dunnage type that declares no custom fields now returns only the populated slots from `Helper_DunnageLabelContent`, so labels no longer print blank `UDC1:` through `UDC4:` lines. This matches the LABELVIEW label logic, where an undeclared UDC name is empty and suppressed.
- Files: `Helpers/Helper_DunnageLabelContent.cs`, `Module_LabelPrinting/Labels/Raffle/Label_RaffleTemplate.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Assets/RaffleGift.png`, `Assets/RaffleGift.LICENSE.txt`.
- Tests: `Helper_DunnageLabelContentTests`, `LabelRaffleTemplateTests`, `Service_LabelPrintingTests`.

## 2026-12-17 - Mini Part Labels print four cut labels per 6 x 4 sheet

- **The Print flyout now offers Print Mini Part Labels for the Non-Inventoried Labels workflow.** The new window lists the signed-in operator's queued non-inventoried lines, with a switch to the archive and a date-range picker, plus a fuzzy search box across part ID, quantity, sheets, date, location, PO, label number and operator.
- **Each line's quantity is the number of cut labels it makes.** Cut labels pack four to a 6 x 4 inch sheet in line order, so 50 labels print as twelve full sheets and one sheet carrying the remaining two; the unused cells stay blank.
- **Each cut label carries the MTM logo and the part ID only.** The sheet draws dashed cut guides along the vertical and horizontal dividers so the four 3 x 2 inch labels can be cut with a paper cutter.
- Files: `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`, `ViewModels/ViewModel_Dunnage_MiniPartLabels.cs`, `Models/Model_DunnageMiniPartLabelRow.cs`, `Views/View_Dunnage_MiniPartLabelsWindow.cs`, `Views/View_Dunnage_MiniPartLabelsPage.xaml`, `Views/View_Dunnage_MiniPartLabelsPage.xaml.cs`, `Module_LabelPrinting/Labels/MiniPart/Label_MiniPartLabelTemplate.cs`, `Module_LabelPrinting/Models/Model_MiniPartLabelContent.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`, `Module_Shared/Settings/LabelCatalog.cs`, `Module_Core/Models/UI/Model_ShellActionBarState.cs`, `Module_Shared/ViewModels/ViewModel_Shared_ShellActionBar.cs`, `MainWindow.xaml`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Tests: `LabelMiniPartLabelTemplateTests`, `ViewModel_Dunnage_MiniPartLabelsTests`, `LabelCatalogTests`, `ViewModel_Shared_ShellActionBarTests`.

## 2026-12-16 - Clear Label Data preview shows when each row was entered

- **Each queued row now reads "user - date - time - age".** The preview uses the row's created timestamp (falling back to its received timestamp when missing), formats it as `12/16/2026 - 09:15 A.M.`, and adds the relative age such as `4.75 hours ago`.
- Files: `Helpers/Helper_DunnageClearLabelData.cs`.
- Tests: `Helper_DunnageClearLabelDataTests`.

## 2026-12-16 - Type sort counts the active label queue with history

- **Times Used and Last Used include labels saved but not yet cleared.** The type selection sort metrics now combine archived history with the active label queue, counting each load once by its load UUID so reprints are not double-counted. A type used today now sorts ahead of older history while its rows still sit in the queue.
- Files: `ViewModels/ViewModel_Dunnage_TypeSelectionViewModel.cs`.
- Tests: `ViewModel_Dunnage_TypeSelectionViewModelTests`.

## 2026-12-16 - Part selection cards stay square and resize with the page

- **Select Part cards are square and auto-sized.** The guided dunnage part cards take the largest 1:1 size that fits about four across and the space left above the Part Details card, accounting for the horizontal scroll bar, so the Select Part and Part Details cards fit without a vertical scroll bar. The row keeps its horizontal scroll bar for any parts beyond the visible cards.
- Files: `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml.cs`.

## 2026-12-16 - Card images enlarge through the waitlist picture control

- **Shift+click on a dunnage card now opens the picture's own popup, as the waitlist does.** The type, part-selection and image-search cards use the shared `Control_Shared_ClickToEnlargeImage`; the popup lives with the picture, is sized to the page, and closes on the backdrop, the top-right X, Esc, or when the card unloads. This replaces the window-wide overlay helper whose Shift+click stopped responding after several uses.
- Files: `Module_Shared/Views/Controls/Control_Shared_ClickToEnlargeImage.xaml`, `Control_Shared_ClickToEnlargeImage.xaml.cs`, `Control_Shared_ClickToEnlargeImageViewer.cs`, `Views/View_Dunnage_TypeSelectionView.xaml`, `Views/View_Dunnage_TypeSelectionView.xaml.cs`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml.cs`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml.cs`.

## 2026-12-16 - Search by Image falls back to the dunnage category picture

- **Parts without their own picture now draw their category's picture in Search by Image.** With Show all active the card uses the part's own image when it exists and its dunnage type's image otherwise, matching the part cards elsewhere. The Shift+click lightbox resolves the same fallback.
- Files: `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`.

## 2026-12-16 - Search by Image shows four by two square cards without scrolling

- **Search by Image pages eight cards at a time.** The grid now fits four columns by two rows of 1:1 cards into the available space, centred with no scroll bar; the pager moves between pages instead.
- **Shift+click opens a card's image in the waitlist-style lightbox.**
- Files: `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml.cs`, `ViewModels/ViewModel_Dunnage_ImagePartSearchDialog.cs`.

## 2026-12-16 - Dunnage card images enlarge on Shift+click like the waitlist

- **Every dunnage card with a picture now opens its image on Shift+click.** Type, part and image-search cards share the waitlist gesture: the press, release and tap are claimed so the card does not also select or pick, and the picture opens in a full-window modal with a top-right close X, backdrop-click close and Esc close.
- **The shared image lightbox matches the waitlist design.** The backdrop uses the modal scrim, the X sits in the top-right corner, clicking the image keeps it open, and only Esc closes from the keyboard.
- Files: `Dialogs/View_Shared_ImageLightbox.xaml`, `Dialogs/View_Shared_ImageLightbox.xaml.cs`, `Views/View_Dunnage_TypeSelectionView.xaml`, `Views/View_Dunnage_TypeSelectionView.xaml.cs`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml.cs`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml.cs`.

## 2026-12-16 - Dunnage type and part cards embed their pictures behind the words

- **Type, part, and image-search cards now match the waitlist choice cards.** Each card draws its picture across the card surface at a quarter opacity behind the card's text instead of inside a separate image pane; a type or part with no picture shows its icon faintly behind the text in the same position.
- Files: `Views/View_Dunnage_TypeSelectionView.xaml`, `Views/View_Dunnage_PartSelectionView.xaml`, `Views/View_Dunnage_Dialog_ImagePartSearch.xaml`.

## 2026-12-16 - Dunnage labels use the part's live inventory status

- **Labels no longer default to "MUST be Inventoried into VISUAL".** Active label rows are hydrated from the inventoried-dunnage list before printing, and a part with no inventory record prints the not-inventoried notice. The workflow's empty inventory-method fallback and the load default also use `Not Inventoried` instead of assuming `Adjust In`/`Receive In`.
- Files: `Services/Service_MySQL_Dunnage.cs`, `Services/Service_DunnageWorkflow.cs`, `Models/Model_DunnageLoad.cs`.
- Tests: `Service_MySQL_DunnageTests`, `Service_DunnageWorkflowTests`.

## 2026-12-16 - Saved-label picker groups dunnage rows by receiving sequence

- **Rows saved together share a collapsible group.** The dunnage saved-label rows pass their part and save timestamp to the shared print picker so each receiving sequence is grouped and the newest group opens expanded.
- Files: `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests`.

## 2026-12-15 - Clear Label Data previews the dunnage rows it will archive

- **Clear Label Data now opens the shared preview modal.** The confirmation lists each queued non-inventoried row with its type, PO, location, label, quantity and creator. The modal turns red only for an Admin or Developer Shift-click; a Shift-click without clear-all access falls back to clearing only the signed-in operator's rows.
- Files: `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `Helpers/Helper_DunnageClearLabelData.cs`.
- Tests: `Helper_DunnageClearLabelDataTests`.

## 2026-12-15 - Waitlist Item and Waitlist Name on dunnage parts

- **Dunnage parts carry waitlist settings.** `dunnage_parts` gains `waitlist_item` (default 0) and `waitlist_name` (unique when set). Existing part reads include both columns, and `sp_Dunnage_Parts_Waitlist_GetAll` / `sp_Dunnage_Parts_Waitlist_Set` serve the new settings page.
- **Add Part and Edit Part dialogs expose Waitlist Item and Waitlist Name.** Checking Waitlist Item requires a name; unchecking clears the stored name. `Service_MySQL_Dunnage` validates required/unique/100-character rules and writes the two fields after the part row change.
- **Batch waitlist save.** `IService_MySQL_Dunnage.SaveWaitlistNamesAsync` validates all changed rows against each other and existing parts before writing each row.
- Files: `Models/Model_DunnagePart.cs`, `Models/Model_DunnagePartDialogDraft.cs`, `Data/Dao_DunnagePart.cs`, `Services/Service_MySQL_Dunnage.cs`, `Contracts/IService_MySQL_Dunnage.cs`, part dialog views and `ViewModel_Dunnage_PartDialogValidation.cs`, plus `Database/Database_Deployment/Sql_Files/`.
- Tests: `Service_MySQL_DunnageTests`, `ViewModel_Dunnage_PartDialogValidationTests`.

## 2026-12-14 - Active label rows carry their type's UDC names

- **Printed dunnage tags show the declared custom-field names, not `UDC1`, `UDC2`, `UDC3`.** `Service_MySQL_Dunnage.GetActiveLabelDataAsync` now hydrates each load's `UdcFields` from its dunnage type before the queue list is returned, caching field definitions per type for the call. The tag builder then prints names such as `Heat:` and `Coil:` in the slots.
- Files: `Services/Service_MySQL_Dunnage.cs`.
- Tests: `Service_MySQL_DunnageTests.GetActiveLabelDataAsync_ShouldHydrateDeclaredUdcNames_WhenLoadsCarryATypeId`.

## 2026-12-14 - The dunnage print buttons report why they stop

- **A print started from Review now always shows its outcome.** The full dunnage and mini dunnage print
  commands previously wrote only the page's unbound `StatusMessage`, so a missing operator queue, a
  printer that was not available or a print refusal looked like an unresponsive button. They now raise
  the shared status bar with the message and severity, matching Receiving's print actions.
- **The full dunnage preview is no longer refused by validation.** Together with the shared rule change
  that accepts `HeaderText`, both native dunnage print buttons open the preview for the signed-in
  operator's queued loads.
- Files: `ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`.
- Tests: `ViewModel_Dunnage_LabelPrintTests` and `Service_SharedPrintJobValidatorTests`.

## 2026-12-14 - Dunnage workflow listeners detach when the page unloads

- **A revisit no longer leaves old step view models listening.** The workflow page now activates its
  root and step view models on load and deactivates them on unload. The shared workflow's
  `StepChanged`, `NavigationLockChanged`, `CurrentSession.PropertyChanged` and `LabelDataCleared`
  handlers are removed, so a superseded page cannot reload or update stale state.
- Files: `Views/View_Dunnage_WorkflowView.xaml.cs` and the workflow/step view models under
  `ViewModels/`.
- Tests: `ViewModel_Dunnage_WorkFlowViewModelTests.Deactivate_ShouldIgnoreStepChanges_WhenDeactivated`.

## 2026-12-09 - Print Saved Labels sits beside Print Master Label

- The shell action bar now carries **Print Saved Labels** left of Print Master Label, opening the shared
  `View_Shared_PrintSavedLabelsDialog` on the loads currently saved on the dunnage label data table.
- The control lets the operator tick the rows to send and offers **Print Normal Label** and **Print Mini
  Label**, both through the one preview; the tags come from `Helper_DunnageLabelContent`, so a load printed
  here matches the load the queue holds.
- **The button is disabled while the label data table is empty.** The slot shares
  `CanClearLabelData && CanAct` with the Clear All Labels button, so it only lights up when there is
  something the control can print.
- Files: `ViewModel_Dunnage_WorkFlowViewModel` (command, loader, print delegate, shell slot).

## 2026-12-10 - Print Label and Print Mini Label print the application's own tags

- The review step's **Print Label** and **Print Mini Label** now open the one shared print preview on the
  application's own dunnage tag and miniature tag, and print from there. Neither resolves the LABELVIEW
  executable any more.
- The two label files stay reachable from an **Open in LabelView** menu at the same step, so an operator can
  still use LABELVIEW while the native layouts wait on the owner's sign-off.
- Both actions print only the signed-in operator's queued rows, and report the one job result every other
  print surface reports.
- Fixed on the way: the dunnage reprint page could not recognise the rows it had just queued, because
  `Dao_DunnageLabelData` left the history row's `LoadId` empty. It is now the load UUID, which is what keys
  the queue row.
- Feature: the unified print refactor (T107).

## 2026-12-07 - Print Master Label

- New `Print Master Label` action on the Review step. It opens the shared master label dialog with the signed-in operator's active Dunnage rows.
- `ClearLabelDataAsync` now clears that operator's Dunnage master labels after the label clear succeeds, and every operator's when the clear-everything form runs. The existing gate is unchanged.
- Feature: `specs/019-master-label-print`.

## 2026-12-07 - Print Label and Print Mini Label at the review step

- The end of the guided walk (Review & Save) now shows `Print Label` and `Print Mini Label`, always visible rather than gated on a save.
- Both resolve through `IService_SettingsLabelPathResolver`: the operator's footer button (Dunnage / Mini Dunnage Label), then `Dunnage.UserLabels/*`, then `Dunnage.Labels/*`. The old command read only the system key, which no screen writes.
- New user-scoped key `MiniDunnageLabelPath` and system key `Dunnage.Labels.MiniDunnageLabelPath`, with a `Mini Non-Inventoried Label` field on the Dunnage label-path settings page.

## 2026-12-07 - Image part search: 3 x 5 card grid and faster thumbnails

- The Search Parts by Image page now lays out three columns by five rows instead of two rows of up to eight. Each card takes a third of the page width, the grid keeps its 3:5 shape, and a page taller than the viewport scrolls vertically.
- The card image area no longer caps at 88 px, so the picture fills the larger card, and changing page or filter returns the grid to the top.
- Card images now decode straight to a 512 px thumbnail and are cached on the part once built. Previously every binding evaluation decoded the full-resolution photo again, which is why the cards stayed blank until the page was left and re-opened.

## 2026-12-04 - Date range flyout on the shared control

- The filter-date flyout in `View_Dunnage_EditModeView` now hosts `Control_Shared_DateRangeFlyout` instead of its own copy of the pickers.
- The quick-range drop-down stayed as-is and moved into `PresetContent`; the start and end boxes now stretch to the popup width with `to` centred between them.
- Behaviour unchanged: the same commands, labels, and placeholders are bound, and the flyout still closes when a range is applied.

## 2026-12-01 - Private field naming

- Renamed 12 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 7 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.


## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)

- `xaml.spacing-scale`: 64 finding(s) resolved.
- `xaml.no-raw-fontsize`: 44 finding(s) resolved.
- `mvvm.thin-codebehind`: 16 finding(s) resolved.
- `naming.static-field-s`: 12 finding(s) resolved.
- `layout.file-scoped-namespace`: 7 finding(s) resolved.
- `async.no-async-void`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.


