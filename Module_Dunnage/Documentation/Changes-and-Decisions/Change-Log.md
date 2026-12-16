<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-16
- Quick TOC:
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


