# Tasks: Unified Print Preview

**Scale note (oversized).** This change touches about 72 files across nine modules plus the shared print stack: one new preview window and its view model, three shared services, two catalogues, one settings page, eighteen migrated print surfaces, six label layouts, and the deletion of the Label Overlay. Read the **Ordering** note and the **Join points** before starting any wave, and treat the eighteen-row surface table in `plan.md` as the checklist that says when the work is finished.

## Ordering

The waves follow `spec.md` → **Recommended sequence** (Phase 0 through Phase 5), and the label conversion follows the order the spec fixes: receiving mini label, then the master label, then the dunnage label and the mini dunnage label together, then the Volvo label.

One deviation is deliberate and recorded here because the plan did not settle it. The review's Phase 1 (P-01, P-02, P-03, P-17, P-18, P-10) reads the print-type catalogue and the shared print-result model, so those two cannot be built last. The **shared print stack** (review Phase 2: P-07, P-04, P-13, P-14, P-15) is therefore hoisted into Phase 1, ahead of everything else, and Phase 2 onward runs in the spec's order. `P-12` (Ctrl+P) lands with the print control in this task list's Phase 3, where the control is built, rather than in the review's Phase 3 list of P-05, P-11 and P-12, because the accelerator lives in the one control and putting it there means it is written once instead of once per surface.

Legend: `[P]` independent task in its wave (different file, no incomplete dependency). `[USn]` user story from `spec.md`; `[FND]` shared foundation; `[SETUP]` / `[POLISH]` the framing phases. Every task names the exact file or files it creates or edits.

## Join points

Nine files are edited by more than one phase. Each phase's task names its own section and edits only that; these files are never worked in parallel.

- `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs` — Foundational adds the shared print services, US1 adds the preview launcher, US4 adds the Excel exporter, US8 removes the overlay registrations. Append or remove only, in the owning module's method.
- `Module_Settings.Core/Defaults/settings.manifest.json` — Foundational adds the `Printing` category, its three print-type keys and the `Printing.Migration.Completed` guard row; US8 removes the five `Receiving.LabelOverlay.*` keys and one UI-text key. Neither rewrites the other's section.
- `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs` — US9 hosts the one print control and removes the modifier-key path, US1 re-points the surface action at the launcher, US11 names the count beside the scope, US5 points the mini label action at its native layout, and US8 removes the two overlay command factories. In that order.
- `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs` — US9 gives it the one print control and removes the modifier-key path, US11 names `Selected reprint batch` with its count. In that order.
- `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs` — US9 removes the Shift-click handler with the buttons it belongs to, US8 removes the overlay handlers and their helper methods. US9 first, so US8 edits a file whose modifier path is already gone.
- `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs` — US9 gives the dialog the one control, US5 makes it print the master layout after the rows are saved. In that order.
- `Module_Shared/Settings/LabelCatalog.cs` — Foundational writes the six entries, `Receiving` native and the other five not yet, and US5 flips one entry at a time as each layout lands. One entry per edit, never a whole-file rewrite.
- `Module_Reprint/ViewModels/ViewModel_Reprint_Dunnage.cs` — US6 gives it the one print control and the `Selected reprint batch` scope in T091; US5 moves its print action to the native layout through the launcher in T107. In that order.
- `Module_Reprint/ViewModels/ViewModel_Reprint_Volvo.cs` — US6 gives it the one print control and the `Selected reprint batch` scope in T091; US5 moves its print action to the native layout through the launcher in T109. In that order.

---

## Phase 0: Setup

Spec Phase 0 — confirm the current behaviour. The storage question behind P-04 is already answered in `research.md` (per-user settings rows, code is the evidence), and the contradictory remarks are corrected where the reader will land: `Service_SharedPrintSettings`'s remark in Phase 1 and the Receiving change log in Phase 12. What remains here is the three mechanical prerequisites that must exist before any page is drawn.

**Files:** `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures/LabelReceiving.Reference.png`, `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/PreviewPrintControllerProbeTests.cs`, `MTM_Receiving_Application.csproj`

**Wave 1 — independent (different files):**

- [x] **T001** [P] [SETUP] Render the `TEST-` receiving payload through `Helper_LabelPageRenderer` and `Label_ReceivingTemplate` and commit the page as the pre-change reference, so FR-021 and SC-003 compare against today's output instead of a remembered one · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures/LabelReceiving.Reference.png`
- [x] **T002** [P] [SETUP] Prove the mechanism the whole plan rests on: `PreviewPrintController` produces one metafile per page for a label document built with `OriginAtMargins = false`, zero margins and a DEVMODE block applied, so FR-003 and FR-078 are reachable (this is `research.md`'s one open technical assumption) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/PreviewPrintControllerProbeTests.cs`
- [x] **T003** [P] [SETUP] Add the one approved package, `ClosedXML`, pin the version restore resolves and record it beside the reference, verifying its target frameworks against `net10.0-windows10.0.22621.0` (FR-032) · `MTM_Receiving_Application.csproj`

---

## Phase 1: Foundational — the shared print stack

Blocks every story: the catalogue that decides everything, the store a setup lives in, the one owner of printer capabilities, the validator, the result and log shapes, and the diagnostic wording. No story work begins until this phase is done.

**Files:** `Module_Shared/Enums/Enum_PrintTypeShape.cs`, `Module_Shared/Enums/Enum_PrintJobOutcome.cs`, `Module_Shared/Models/Printing/Model_PrintTypeDefinition.cs`, `Model_LabelDefinition.cs`, `Model_PrintDocument.cs`, `Model_PrintBlock.cs`, `Model_PrintColumn.cs`, `Model_PrintPageRange.cs`, `Module_Shared/Enums/Enum_PrintBlockKind.cs`, `Module_Shared/Enums/Enum_PrintTextStyle.cs`, `Model_PrintOptions.cs`, `Model_PrintJobResult.cs`, `Model_PrintJobSummary.cs`, `Model_PrinterCapabilities.cs`, `Model_PrintResolution.cs`, `Model_PrintPreviewRequest.cs`, `Model_PrintSetup.cs`, `Module_Shared/Settings/PrintTypeCatalog.cs`, `Module_Shared/Settings/LabelCatalog.cs`, `Module_Shared/Settings/PrintValidationRules.cs`, `Module_Shared/Contracts/IService_SharedPrintSettings.cs`, `IService_SharedPrinterCapabilities.cs`, `IService_SharedPrintPreviewLauncher.cs`, `Module_Shared/Helpers/Helper_SharedPrintSetupMirror.cs`, `Helper_SharedPrintResultText.cs`, `Module_Shared/Services/Service_SharedPrintSettings.cs`, `Service_SharedPrinterCapabilities.cs`, `Service_SharedPrintJobValidator.cs`, `Service_SharedPrintJobLogger.cs`, `Module_Core/Contracts/Services/IService_LoggingUtility.cs`, `Module_Core/Services/Database/Service_LoggingUtility.cs`, `Module_Settings.Core/Defaults/settings.manifest.json`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/` (five fixtures), `Tests/Unit/Module_Shared/Helpers/Helper_SharedPrintResultTextTests.cs`

**Wave 1 — independent (different files):**

- [x] **T004** [P] [FND] Print type shape, print-type entry and label entry, matching `data-model.md` field for field (FR-033, FR-034, FR-076) · `Module_Shared/Enums/Enum_PrintTypeShape.cs`, `Module_Shared/Models/Printing/Model_PrintTypeDefinition.cs`, `Module_Shared/Models/Printing/Model_LabelDefinition.cs`
- [x] **T005** [P] [FND] The one document a surface hands over: label pages in the order supplied, or an ordered body of blocks (a text line, an image, or a table of columns, rows and its own footer), because three of the eighteen surfaces are reports rather than a bare table: a chart with four summary lines, a book of cover and card sections, and an end-of-day report with stored photos. The document's `Enum_PrintDocumentKind` and `Model_PrintColumn` fields (Key, Header, WidthMm, AlignRight) follow `data-model.md` field for field (FR-003, FR-025, FR-030) · `Module_Shared/Models/Printing/Model_PrintDocument.cs`, `Module_Shared/Models/Printing/Model_PrintBlock.cs`, `Module_Shared/Models/Printing/Model_PrintColumn.cs`, `Module_Shared/Enums/Enum_PrintBlockKind.cs`, `Module_Shared/Enums/Enum_PrintDocumentKind.cs`, `Module_Shared/Enums/Enum_PrintTextStyle.cs`
- [x] **T006** [P] [FND] Page-range value with the three choices and the refusal rule for a last page before the first or past the count (FR-009) · `Module_Shared/Models/Printing/Model_PrintPageRange.cs`
- [x] **T007** [P] [FND] The operator's layer over a document: visible columns in order, sort, corrections width, orientation, colour, range, copies — absent meaning the document's own (FR-026, FR-027, FR-028, FR-031) · `Module_Shared/Models/Printing/Model_PrintOptions.cs`
- [x] **T008** [P] [FND] Job outcome, job result with its identifier and every field FR-073 names, and the one-line summary (FR-056, FR-066, FR-073) · `Module_Shared/Enums/Enum_PrintJobOutcome.cs`, `Module_Shared/Models/Printing/Model_PrintJobResult.cs`, `Module_Shared/Models/Printing/Model_PrintJobSummary.cs`
- [x] **T009** [P] [FND] What a printer reports and what a resolution concluded, including the failing settings named (FR-061, FR-062) · `Module_Shared/Models/Printing/Model_PrinterCapabilities.cs`, `Module_Shared/Models/Printing/Model_PrintResolution.cs`
- [x] **T010** [P] [FND] What a surface hands the launcher: document, print type, owner window handle, retained job data, cancellation token (FR-014) · `Module_Shared/Models/Printing/Model_PrintPreviewRequest.cs`
- [x] **T011** [P] [FND] `SavedAt` in UTC plus the remark rewritten from "a label, a card sheet, an overlay" to print types, so FR-038 has something to compare and FR-079's misleading sentence is gone from the shape that survives · `Module_Shared/Models/Printing/Model_PrintSetup.cs`
- [x] **T012** [P] [FND] One place that turns a job result into the operator's sentence, reading as sent to the printer and never printed (FR-072) · `Module_Shared/Helpers/Helper_SharedPrintResultText.cs`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — contracts and the one catalogue (different files, need the models):**

- [x] **T013** [P] [FND] The three shared contracts exactly as `contracts/` states them (FR-014, FR-036, FR-061) · `Module_Shared/Contracts/IService_SharedPrintSettings.cs`, `Module_Shared/Contracts/IService_SharedPrinterCapabilities.cs`, `Module_Shared/Contracts/IService_SharedPrintPreviewLauncher.cs`
- [x] **T014** [P] [FND] Catalogue tests written to fail first: the three display names verbatim, distinct keys, `mini-labels` reporting `UsesTray == false`, every label resolving to a real print type, every label carrying a revision and a fixture name (FR-034, FR-035, FR-076) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/PrintTypeCatalogTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/LabelCatalogTests.cs`
- [x] **T015** [FND] `PrintTypeCatalog` and `LabelCatalog`, throwing on an unknown key, with `Receiving` native and the other five labelled not-yet-native with their fallback still offered (FR-033, FR-054, FR-076, FR-077) · `Module_Shared/Settings/PrintTypeCatalog.cs`, `Module_Shared/Settings/LabelCatalog.cs`

**⟶ Wait for Wave 2 to finish, then:**

**Wave 3 — store, capabilities, logging (different files, need contracts and catalogue):**

- [x] **T016** [P] [FND] Local mirror `print-setups.local.json`, one entry per `{operatorId}|{printTypeKey}`, tolerant of an unreadable file (FR-037, FR-045) · `Module_Shared/Helpers/Helper_SharedPrintSetupMirror.cs`
- [x] **T017** [P] [FND] The one owner of printer discovery, validity, offered paper and tray, whole-or-nothing application to a job, with `Helper_PrinterDevMode` reused and the DEVMODE-wins trap closed by checking saved media against what the printer offers (FR-040, FR-061, FR-062, FR-063) · `Module_Shared/Services/Service_SharedPrinterCapabilities.cs`
- [x] **T018** [P] [FND] The one store keyed by print type and operator: total reads, most-recent-wins merge with the mirror written back to both, and the one-time legacy migration that deletes nothing (FR-036, FR-037, FR-038, FR-044, FR-045) · `Module_Shared/Services/Service_SharedPrintSettings.cs`
- [x] **T019** [P] [FND] One structured-property overload on the existing logging contract and its implementation, so the job entry carries properties rather than a formatted string and no second logger is introduced (FR-073) · `Module_Core/Contracts/Services/IService_LoggingUtility.cs`, `Module_Core/Services/Database/Service_LoggingUtility.cs`

**⟶ Wait for Wave 3 to finish, then:**

**Wave 4 — validation and the job entry (need capabilities and the catalogue):**

- [x] **T020** [FND] Per-print-type pre-print rules, held as the one rule table the plan carries, one entry per print type: required fields, unencodable barcode values, paper and tray support, orientation, the 50-copy cap and page fits the printable area, with optional label fields left optional and every refusal naming its rule before anything is sent (FR-064, FR-065) · `Module_Shared/Settings/PrintValidationRules.cs`
- [x] **T021** [FND] The validator that applies those rules and returns the failing check named, never throwing to the UI (FR-064, FR-065) · `Module_Shared/Services/Service_SharedPrintJobValidator.cs`
- [x] **T022** [FND] The one structured log entry per job: identifier, print type, label key, template revision, printer, copies, page count, operator and outcome (FR-073) · `Module_Shared/Services/Service_SharedPrintJobLogger.cs`

**⟶ Wait for Wave 4 to finish, then:**

**Wave 5 — tests (different files):**

- [x] **T023** [P] [FND] Store, mirror and migration tests: newer copy wins and is written back, unreadable payload yields defaults, `mini-labels` ignores a saved tray, migration keeps the newer of two candidates and writes nothing when the target is newer (FR-035, FR-038, FR-044, FR-045) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Service_SharedPrintSettingsTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Helper_SharedPrintSetupMirrorTests.cs`
- [x] **T024** [P] [FND] Capability tests: a removed printer resolves as not applicable with it named, a tray the printer does not offer fails the resolution, a DEVMODE that will not apply fails the whole resolution, the default printer is chosen when nothing is saved (FR-061, FR-062, FR-063) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Service_SharedPrinterCapabilitiesTests.cs`
- [x] **T025** [P] [FND] Validator and wording tests: each rule refuses with its own reason, and the result sentence says sent with the printer and the count (FR-064, FR-065, FR-072) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Service_SharedPrintJobValidatorTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Helpers/Helper_SharedPrintResultTextTests.cs`

**⟶ Wait for Wave 5 to finish, then:**

**Wave 6 — seeding and registration (different files):**

- [x] **T026** [P] [FND] Add the `Printing` category, the three `{printTypeKey}.PrintSetup` keys and the `Printing.Migration.Completed` guard row the one-time migration reads, so `InitializeDefaultsAsync` seeds them and the settings hub can list them; no other section of the manifest is touched (FR-041, FR-044, FR-046) · `Module_Settings.Core/Defaults/settings.manifest.json`
- [x] **T027** [P] [FND] Register the settings service, the capability service, the validator and the job logger for the shared module (FR-046) · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`

**Checkpoint**: the catalogue, the store, the capability owner, the validator and the result/log shapes exist and are proven by tests. Nothing user-visible has changed yet.

---

## Phase 2: User Story 3 — The printer is already right (Priority: P1)

**Goal:** a label job goes to the printer, tray, paper, orientation and copies that print type was set up with, with no dialog, returns the shared result, and never holds the UI thread (spec Phase 1: P-01, P-17).

**Independent Test:** save a printer and two copies for a print type, print from a surface of that type, and confirm the job used them with no dialog; point the type at a removed printer and confirm the refusal names the setting and sends nothing.

**Files:** `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Module_LabelPrinting/Services/Service_LabelPrintSettings.cs`, `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Service_LabelPrintingTests.cs`, `Service_LabelPrintingSetupRefusalTests.cs`, `Service_LabelPrintingCancellationTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T028** [P] [US3] Test, written to fail first: `PrintReceivingLabelsAsync` applies the saved printer, tray, paper, orientation, copies and settings block for the print type and returns a result carrying printer, copies and page count instead of reporting success itself, then saves what it used for the next job (FR-024, FR-039, FR-056) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Service_LabelPrintingTests.cs`
- [x] **T029** [P] [US3] Test, written to fail first: a saved printer that no longer exists, or saved media the printer does not offer, refuses the job with the failing setting named, keeps the saved values and never falls back to another printer (FR-062, FR-063, SC-015) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Service_LabelPrintingSetupRefusalTests.cs`
- [x] **T030** [P] [US3] Test, written to fail first: a cancelled job reports `Cancelled` and never `Sent`, no page is handed to the spooler after the token fires, and the caller's thread is free while the job prepares and spools (FR-069) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Service_LabelPrintingCancellationTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 2 — the direct path (different files):**

- [x] **T031** [US3] Return `Model_PrintJobResult` from both label paths, and rebuild the direct path as the preview's path minus the window: print type from `LabelCatalog`, the whole saved setup, resolve and validate, `Task.Run` with the token tested between pages, the result recorded and the retained job kept; drop the local `ApplySheet` and `ResolvePrinterName` now that the capability service owns them (FR-039, FR-040, FR-056, FR-062, FR-063, FR-069) · `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`
- [x] **T032** [P] [US3] Keep the label-keyed settings contract the spec pins, resolving the label to its print type through the catalogue and delegating to the one store (FR-036) · `Module_LabelPrinting/Services/Service_LabelPrintSettings.cs`

**Checkpoint**: one direct print path uses the complete saved setup, refuses a stale one by name, spools off the UI thread, and reports through the shared result. US3 is independently functional.

---

## Phase 3: User Story 9 — One obvious print action, and printing it again (Priority: P1)

**Goal:** one print control per surface, no modifier key, a named scope, and a `Print again` that repeats exactly the job that just went out (spec Phase 1: P-02, P-03; P-12 lands here because the accelerator belongs to the control).

**Independent Test:** activate the control on the receiving finish page and confirm one menu offers the ordinary print, the preview (once the launcher is registered), the mini label and any LABELVIEW fallback; after a job of three tags, `Print again` sends the same three to the same printer, and the single-label replacement sends one.

**Files:** `Module_Shared/Models/Printing/Model_PrintControlItem.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`, `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` (+`.xaml.cs`), `Module_Receiving/Views/View_Receiving_Workflow.xaml`, `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `Module_Reprint/Views/View_Reprint_ModulePage.xaml`, `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs`, `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml`, `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`, `Module_Core/Services/Help/Service_Help.cs`, `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_KeyboardShortcuts.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T033** [P] [US9] Test, written to fail first: one control offers the ordinary print, the preview, the mini label where the surface has one, and a LABELVIEW fallback named from the catalogue where the label has no native layout, so one action reaches the preview with no modifier key and no second action beside it (FR-014, FR-016, FR-054, SC-011, SC-013) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintControlTests.cs`
- [x] **T034** [P] [US9] Test, written to fail first: `Print again` repeats the retained job's labels and the setup actually used and never reads the shared queue, and the single-label replacement produces exactly one page (FR-057, FR-058, SC-014) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintControlRepeatTests.cs`
- [x] **T035** [P] [US9] Test, written to fail first: a second activation while a job prepares submits exactly one job, leaves the action disabled with the surface showing that a job is active until the outcome is known, and an uncertain outcome is never retried automatically (FR-070, FR-071, SC-016) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintControlBusyStateTests.cs`
- [x] **T036** [P] [US9] Test, written to fail first: the strip names the printer and the count and reads as sent, a cancelled job reads as cancelled and sent nothing, and a failure names the printer or the setting (FR-011, FR-059, FR-072) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintControlResultTests.cs`
- [x] **T037** [P] [US9] Edit the reprint tests to assert the one control instead of the Shift-click caption (FR-016, FR-055, SC-013) · `MTM_Receiving_Application.Tests/Unit/Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBaseTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 1 — independent (different files):**

- [x] **T038** [P] [US9] The menu item a control offers: label, action key, and whether it is the primary action · `Module_Shared/Models/Printing/Model_PrintControlItem.cs`
- [x] **T039** [P] [US9] The printing help topic: one print control, what each choice does, the preview, and Ctrl+P, reachable from the surfaces and from the `Printing` settings page (FR-060) · `Module_Core/Services/Help/Service_Help.cs`
- [x] **T040** [P] [US9] List Ctrl+P beside the receiving shortcuts the operator can see in settings (FR-060) · `Module_Settings.Receiving/ViewModels/ViewModel_Settings_Receiving_KeyboardShortcuts.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T041** [US9] The control's view model: the primary print command, the menu built from the catalogue, the scope name and count, one active job guarded by a single flag that disables the action and shows the job is active, the retained job for `Print again`, the single-label replacement, and the result strip fed by `Helper_SharedPrintResultText`, naming the printer and the count on success and the failed printer or setting otherwise (FR-011, FR-054, FR-057, FR-058, FR-059, FR-070, FR-071, FR-072) · `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`

**⟶ Wait for T041 to finish, then:**

- [x] **T042** [US9] The control itself: one `SplitButton` with its menu, the result strip, theme and type-ramp resources only, `x:Bind` only, the Ctrl+P accelerator so the shortcut runs the same control wherever it is hosted, and the help action that opens the printing topic by key so every host reaches it without its own button (FR-054, FR-060, FR-013) · `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml`, `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml.cs`

**⟶ Wait for T042 to finish, then:**

**Wave 4 — the three surfaces, independent files:**

- [x] **T043** [P] [US9] Receiving finish page: replace the three buttons and the Shift-click path with the one control, keeping the wording `Print Label`, `Print Mini Label` and `Print Master Label`; the `Click` handler that reads the Shift state at `View_Receiving_Workflow.xaml.cs:564–571` leaves with the path it belongs to (FR-002, FR-016, FR-055) · `Module_Receiving/Views/View_Receiving_Workflow.xaml`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs`
- [x] **T044** [P] [US9] Reprint pages: one control, the Shift hint removed and the `Click` handler that reads the Shift state at `View_Reprint_ModulePage.xaml.cs:118–125` deleted with it, and the selected batch named with its count beside the action (FR-002, FR-054, FR-055, FR-067) · `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `Module_Reprint/Views/View_Reprint_ModulePage.xaml`, `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs`
- [x] **T045** [P] [US9] Master label dialog: one control with `Print Master Label` unchanged and the save-before-send order untouched (FR-002, FR-053, FR-055) · `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml`, `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`

**⟶ Wait for Wave 4 to finish, then:**

- [x] **T046** [US9] Update the master-label action-row contract test to the one control and its menu (FR-055, SC-013) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Views/MasterLabelActionRowContractTests.cs`

**Checkpoint**: every surface that had a hidden gesture now has one control with a named scope, no modifier key reaches the preview, and a sent job can be repeated. US9 is independently functional on the receiving finish page, the reprint pages and the master label dialog.

---

## Phase 4: User Story 10 — Printing is dependable, and it tells the truth (Priority: P2)

**Goal:** the pre-print rules are one table with their own test in Foundational, the operator sees a compact summary before paper is spent, and every job is traceable by an identifier that appears in the log (spec Phase 1 tail and Phase 2: P-15, P-19, P-10).

**Independent Test:** confirm the rule table's own test refuses each check with its own reason (missing field, unencodable barcode, unsupported paper, unsupported tray, unsupported orientation, too many copies, page that does not fit); then confirm a sent job's identifier appears in the log entry with every field FR-073 names.

**Files:** `Module_Shared/Helpers/Helper_SharedPrintJobSummaryText.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/PrintDocumentImmutabilityTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Helpers/Helper_SharedPrintJobSummaryTextTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedPrintJobLoggerTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T047** [P] [US10] Test, written to fail first: previewing, printing and exporting a document leaves its blocks and rows exactly as they were, so a second preview shows the same pages and no print action changes the data a surface prints (FR-052) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/PrintDocumentImmutabilityTests.cs`
- [x] **T048** [P] [US10] Test, written to fail first: the summary reads count, printer, paper, orientation and copies on one line, and the log entry carries the same job identifier with print type, label key, template revision, printer, copies, page count, operator and outcome (FR-066, FR-073, SC-017) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Helpers/Helper_SharedPrintJobSummaryTextTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedPrintJobLoggerTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 2 — the summary line:**

- [x] **T049** [US10] The one-line job summary every surface and `Test print` render, from `Model_PrintJobSummary` (FR-066) · `Module_Shared/Helpers/Helper_SharedPrintJobSummaryText.cs`

**Checkpoint**: every refusal names itself before anything is sent, the summary is one line, and every job is findable in the log by its identifier. US10 is independently verifiable.

---

## Phase 5: User Story 1 — See the pages before paper is spent (Priority: P1)

**Goal:** one WinUI 3 window, one view model, showing the pages the printer will receive, from the same document and the same printable-area calculation, with no dialog on the ordinary path (spec Phase 3: P-11).

**Independent Test:** with queued tags and an installed printer, press the print action, confirm the unified preview opens, page to the last page, press `Print`, and confirm the outcome names the printer and that no other window appeared.

**Files:** `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` (+`.xaml.cs`), `Module_Shared/Helpers/Helper_PrintPreview.cs` (deleted), `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintPreviewTests.cs`, `ViewModel_Shared_PrintPreviewRangeTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Service_SharedPrintPreviewLauncherTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T050** [P] [US1] Test, written to fail first: paging moves first, previous, next and last with the indicator reading page and total and the ends disabling, zoom includes fit-to-window, orientation and colour open on the saved values, closing without printing returns a cancelled result, and a change made in the preview is saved as that print type's setup for the next job (FR-004, FR-005, FR-007, FR-008, FR-012, FR-039, FR-043) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintPreviewTests.cs`
- [x] **T051** [P] [US1] Test, written to fail first: a custom range whose last page precedes its first or exceeds the count is refused with the reason, and a job with no pages is refused before the window opens (FR-009, FR-018) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintPreviewRangeTests.cs`
- [x] **T052** [P] [US1] Test, written to fail first: the pages shown come from the job's own document under `PreviewPrintController` and the print runs the same document under `StandardPrintController`, so page count, paper, margins and printable area agree, and a second concurrent call for one surface is refused (FR-003, FR-070, FR-078) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Service_SharedPrintPreviewLauncherTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 2 — the launcher:**

- [x] **T053** [US1] The launcher: one window per surface, centred on the owner, preparation and spooling on a worker thread honouring the token, every UI update marshalled back, and `Print setup` offered only as the exception path through `Helper_PrintDialog` (FR-010, FR-013, FR-014, FR-015, FR-069) · `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`

**⟶ Wait for T053 to finish, then:**

**Wave 3 — the view model and the window (different files):**

- [x] **T054** [US1] The preview view model: page image, navigation, zoom, printer list with the saved printer selected and the machine default when none is saved, orientation, colour, page range, job summary and result (FR-003, FR-004, FR-005, FR-006, FR-007, FR-008, FR-009, FR-012, FR-066, FR-078); it also owns the table-shaping slot, a `ViewModel_Shared_PrintTableOptions` it holds only when the print type is table-shaped and the document it is sending holds at least one table block, exposing that view model's visible columns, sort, corrections and `Export to Excel`, and nothing at all on a label type or on a table document with no table (FR-022, FR-026, FR-027, FR-028, FR-030, FR-031, SC-004). The type itself is defined in T076, so the slot stays null and every table control stays collapsed until Phase 8 fills it. Saving what the operator used as that print type's setup happens here too, from the in-preview controls, so the next job opens on it without the operator entering it again (FR-039, FR-043) · `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`
- [x] **T055** [US1] The window: a shell with a `ScrollViewer` holding the page, the navigation and zoom strip, the printer and option controls, the optional table controls bound to the preview view model's table-shaping slot and collapsed when it is null (the visible-column list with its ticks and `Move up`/`Move down`, the sort choice, the corrections column and `Export to Excel`), the job summary and the result strip; no drawing in XAML, `x:Bind` only, theme and type-ramp resources only (FR-003, FR-015, FR-022, FR-026, FR-027, FR-028, FR-030, FR-031) · `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml.cs`

**⟶ Wait for T054 and T055 to finish, then:**

**Wave 4 — registration and the old helper's removal (different files):**

- [x] **T056** [P] [US1] Register the launcher so the control's `Preview` action appears on every surface that hosts it (FR-014, SC-005) · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`
- [x] **T057** [P] [US1] Delete the WinForms preview helper and its printer-dialog print action, leaving one preview in the solution (FR-010, FR-014) · `Module_Shared/Helpers/Helper_PrintPreview.cs`

**⟶ Wait for T056 to finish, then:**

**Wave 5 — the finish page:**

- [x] **T058** [US1] Re-point the receiving finish page's print action at the launcher so the surface's ordinary print opens the preview, and keep the direct path available only where the surface says so (FR-001, FR-002) · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`

**Checkpoint**: the receiving label opens the one preview, pages can be reviewed and zoomed, `Print` sends with no dialog, and closing sends nothing. US1 is independently functional.

---

## Phase 6: User Story 2 — The receiving tag still prints exactly as it does today (Priority: P1)

**Goal:** the tag printed through the window is the tag verified on paper, element for element against the pre-change rendering captured in Phase 0 (spec Phase 3/5: P-11 parity, P-20 seed).

**Independent Test:** print one tag through the preview, compare it on the six named attributes, and compare the rendered page against `LabelReceiving.Reference.png`.

**Files:** `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingTemplateTests.cs`, `LabelReceivingReferenceTests.cs`, `LabelReceivingCopiesTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures/ReceivingSample.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintPreviewLabelTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T059** [P] [US2] Test, written to fail first: the fixed `TEST-` receiving payload produces a page of the expected size and orientation that holds all six named parity attributes: its geometry, the lot mark at its verified position, the blue created-by line, the scrap line, the part-type caption, and the barcode content and symbol (FR-020, FR-021, SC-003) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingTemplateTests.cs`
- [x] **T060** [P] [US2] Test, written to fail first: the rendered page equals the pre-change reference pixel for pixel (FR-021, SC-003) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingReferenceTests.cs`
- [x] **T061** [P] [US2] Test, written to fail first: a label-shaped print type shows no column list, no sort choice, no corrections option and no `Export to Excel` (FR-022, SC-004) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintPreviewLabelTests.cs`
- [x] **T062** [P] [US2] Test, written to fail first: one page per tag in the order supplied, and a saved copies count of two produces each page twice, held to 50 (FR-024, FR-025) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingCopiesTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 2 — the shared sample payload:**

- [x] **T063** [US2] The shared sample payload the tag fixtures use, prefixed `TEST-`, so every label's fixture reads one shape (FR-074) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures/ReceivingSample.cs`

**⟶ Wait for T063 to finish, then:**

**Wave 3 — the parity wiring:**

- [x] **T064** [US2] Make the tests pass without editing `Label_ReceivingTemplate`: the preview and the printer consume `RenderReceivingLabel` through the launcher, and the copies rule multiplies pages without reordering them (FR-020, FR-021, FR-024, FR-025) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingReferenceTests.cs`

**Checkpoint**: the receiving tag is proven unchanged against the pre-change rendering through the new window. US2 is independently verifiable.

---

## Phase 7: User Story 7 — See and fix the printer for each print type in Settings (Priority: P3)

**Goal:** the `Printing` page lists every print type with its saved setup, its page and orientation defaults and `Test print` (spec Phase 3: P-05).

**Independent Test:** change the printer for a print type on the page, press `Test print`, confirm one page and an in-place outcome, reopen the page and confirm the value persisted; sign in as a second operator and confirm their own setups.

**Files:** `Module_Settings.Core/Views/View_Settings_Printing.xaml` (+`.xaml.cs`), `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`, `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml`, `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/ViewModels/ViewModel_Settings_PrintingTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/ViewModels/ViewModel_Settings_PrintingTestPrintTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T065** [P] [US7] Test, written to fail first: the page lists every catalogue entry exactly once with its saved setup and its page and orientation defaults, and a value saved and reopened reads back unchanged for the same operator (FR-041, FR-043, SC-006) · `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/ViewModels/ViewModel_Settings_PrintingTests.cs`
- [x] **T066** [P] [US7] Test, written to fail first: `Test print` produces exactly one page for that print type and reports the outcome in place without leaving the page (FR-042, SC-010) · `MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/ViewModels/ViewModel_Settings_PrintingTestPrintTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 1 — independent (different files):**

- [x] **T067** [P] [US7] The page's view model: one row per catalogue entry, the saved device setup, the page and orientation defaults, save, and `Test print` reporting through the job summary and result text (FR-041, FR-042, FR-043) · `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`
- [x] **T068** [P] [US7] The `Printing` card in the settings hub, so the page is reachable from Settings alone and from no print job (FR-041) · `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T069** [US7] The page itself: one row per print type with `Test print` and the in-place outcome, and the help link that opens the printing topic, `x:Bind` only, theme and type-ramp resources only, code-behind for navigation only (FR-041, FR-042, FR-060) · `Module_Settings.Core/Views/View_Settings_Printing.xaml`, `Module_Settings.Core/Views/View_Settings_Printing.xaml.cs`
- [x] **T070** [US7] The header mapping and registration of the `Printing` page (FR-041) · `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml.cs`

**Checkpoint**: an administrator can see and correct which printer each print type uses without printing a real job, and `Test print` proves one page. US7 is independently functional.

---

## Phase 8: User Story 4 — Shape a table print before it goes to paper (Priority: P2)

**Goal:** a table print gains the column list, sort, corrections column and `Export to Excel`, all decided by the catalogue, with the page count recalculated as they change (spec Phase 3/4).

**Independent Test:** drive the table controls, the renderer and the exporter from one known table document: hide a column and see the page count change, move a column, sort, add the corrections column, set a custom range and see the shown page clamped inside the new count, then export and confirm the workbook holds the visible columns in on-screen order and the rows shown, in order. This is a unit-level proof: no converted table surface exists until Phase 9, so the walk on a real surface runs there.

**Files:** `Module_Shared/Helpers/Helper_SharedPrintTablePageRenderer.cs`, `Module_Shared/Services/Service_SharedPrintExcelExporter.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintTableOptions.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Helper_SharedPrintTablePageRendererTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedPrintExcelExporterTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintTableOptionsTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T071** [P] [US4] Test, written to fail first: a hidden column leaves the page and the page count updates, a moved column prints in its new position, a sort orders the rows, the corrections option appends an empty column, and the last visible column cannot be hidden (FR-026, FR-027, FR-028, FR-031, FR-019) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintTableOptionsTests.cs`
- [x] **T072** [P] [US4] Test, written to fail first: the exported workbook holds the visible columns in on-screen order and the rows currently shown, in order, and an export with no rows is refused rather than written empty (FR-029, FR-032, SC-007) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedPrintExcelExporterTests.cs`
- [x] **T073** [P] [US4] Test, written to fail first: the table page renderer fits a portrait page with the corrections column without clipping, and the page count recalculates when columns or orientation change it while the shown page stays inside the new count, and a body of lines and a chart image with no table still paginates (FR-019, FR-078) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Helper_SharedPrintTablePageRendererTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 1 — independent (different files):**

- [x] **T074** [P] [US4] The shared page renderer: an ordered body of text lines, images and tables into pages using the options, splitting a table between rows and starting a new page where a block asks for one, with the printable area taken from the printer so a clipping regression cannot hide (FR-003, FR-019, FR-078) · `Module_Shared/Helpers/Helper_SharedPrintTablePageRenderer.cs`
- [x] **T075** [P] [US4] The Excel export over the same columns and rows with `ClosedXML`, refusing an empty visible set (FR-029, FR-032) · `Module_Shared/Services/Service_SharedPrintExcelExporter.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T076** [US4] The table controls' view model: visibility ticks, `Move up` and `Move down`, sort drawn from the visible columns and falling back when its column is hidden, corrections, and the page-count recalculation with the clamped page (FR-019, FR-026, FR-027, FR-028, FR-031). This is the type the preview view model's table-shaping slot holds from T054, so filling it here is what makes the column list, sort, corrections and `Export to Excel` appear on a table-shaped document that holds a table block · `Module_Shared/ViewModels/ViewModel_Shared_PrintTableOptions.cs`

**⟶ Wait for T076 to finish, then:**

- [x] **T077** [US4] Register the Excel exporter (FR-032) · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`

**Checkpoint**: the table shaping exists and is proven at unit level. The controls, the renderer and the exporter work from one table document, both conditions that hide them are proven, and a label type still has none of them, all decided from the catalogue. The end-to-end walk on a real table surface waits for Phase 9, because no converted table surface exists before it.

---

## Phase 9: User Story 6 — Every tool, dialog and report print uses the same window (Priority: P2)

**Goal:** the twelve remaining FR-002 surfaces stop handing HTML to a browser or launching LABELVIEW and open the one preview (spec Phase 3/4: P-11 and P-02 remainder).

**Independent Test:** walk the nine tool, dialog and report surfaces US6 names, plus the three reprint pages, twelve in all; press each print action and confirm the unified preview shows that surface's pages with no browser, temporary file or LABELVIEW process, and that the dunnage and Volvo reprint pages keep their current output until T107 and T109.

**Files:** `Module_ShipRec_Tools/Views/View_Tool_LotMarking.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_LotMarking.cs`, `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityIncomingDetails.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails.cs`, `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_DunnageBookPreview.cs`, `Module_ShipRec_Tools/Views/View_Tool_DeliverySchedule.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DeliverySchedule.cs`, `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalytics.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_BatchReport.cs`, `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml`, `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml`, `Module_Reporting/ViewModels/ViewModel_Reporting_Main.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Dunnage.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Volvo.cs`, `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoardPrintTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_BatchReportPrintTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Reporting/ViewModels/ViewModel_Reporting_MainPreviewTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DeliverySchedulePrintTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalyticsPrintTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T078** [P] [US6] Test, written to fail first: the material availability board, its incoming-details dialog and its work-order-details dialog each hand a table document to the launcher and open no browser and write no temporary file (FR-001, FR-017) · `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoardPrintTests.cs`
- [x] **T079** [P] [US6] Test, written to fail first: lot marking and the dunnage book preview hand their documents to the launcher, and the edit-mode batch report hands the same document the receiving batch report does (FR-001, FR-017) · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_BatchReportPrintTests.cs`
- [x] **T080** [P] [US6] Test, written to fail first: the end-of-day report opens the shared preview with photos on their pages and its saved PDF output still works (FR-051) · `MTM_Receiving_Application.Tests/Unit/Module_Reporting/ViewModels/ViewModel_Reporting_MainPreviewTests.cs`
- [x] **T081** [P] [US6] Test, written to fail first: the delivery schedule tool and the receiving analytics tool each hand a document to the launcher and open no browser and write no temporary file, the analytics document still carries its chart and its four summary lines, and that `normal print paper` document, which holds no table block, opens the preview with no column list, no sort, no corrections and no `Export to Excel`, while the delivery schedule's table document shows all four (FR-001, FR-017, FR-030, SC-004) · `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DeliverySchedulePrintTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalyticsPrintTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 1 — independent surfaces (different files):**

- [x] **T082** [P] [US6] Material availability board: the HTML build and `Process.Start` leave code-behind and become a table document built in the view model and shown by the launcher (FR-002, FR-017) · `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs`
- [x] **T083** [P] [US6] Lot marking: the browser hand-off becomes a table document through the launcher (FR-002, FR-017) · `Module_ShipRec_Tools/Views/View_Tool_LotMarking.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_LotMarking.cs`
- [x] **T084** [P] [US6] The dunnage book preview dialog: the HTML hand-off becomes a report document through the launcher, a cover, a contents page and card sections, and the dialog's embedded `WebView2` preview goes with it so the surface shows one preview (FR-002, FR-003, FR-014, FR-017) · `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml`, `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_DunnageBookPreview.cs`
- [x] **T085** [P] [US6] Delivery schedule tool: the hand-built thirteen-column HTML table becomes a table document built by the existing `BuildExportDocument()` at 243 and shown by the launcher, and the `RequestExportAsync` delegate and its browser hand-off go (FR-001, FR-002, FR-017) · `Module_ShipRec_Tools/Views/View_Tool_DeliverySchedule.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DeliverySchedule.cs`
- [x] **T086** [P] [US6] Receiving analytics tool: the HTML fragment becomes a report document of four summary lines and the chart image, still rendered headlessly, shown by the launcher, and the `RequestExportAsync` delegate and its browser hand-off go (FR-001, FR-002, FR-017) · `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalytics.cs`

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T087** [P] [US6] The two material-availability dialogs print the board's document rather than their own path (FR-002, FR-017) · `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityIncomingDetails.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails.cs`
- [x] **T088** [P] [US6] The edit-mode batch report and the receiving batch report share one table document and one launcher call, and the dialog's embedded `WebView2` preview goes with them so the surface shows one preview (FR-002, FR-003, FR-014, FR-017) · `Module_Receiving/ViewModels/ViewModel_Receiving_BatchReport.cs`, `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml`, `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml.cs`
- [x] **T089** [P] [US6] The end-of-day report keeps its saved PDF and adds the shared preview for the pages (FR-002, FR-051) · `Module_Reporting/ViewModels/ViewModel_Reporting_Main.cs`

**⟶ Wait for Wave 2 to finish, then:**

- [x] **T090** [P] [US6] The receiving reprint page prints its queued labels through the launcher with the selected batch as its scope (FR-002, FR-067) · `Module_Reprint/ViewModels/ViewModel_Reprint_Receiving.cs`
- [x] **T091** [P] [US6] The dunnage and Volvo reprint pages adopt the one print control and name `Selected reprint batch` with its count now, and keep their current LABELVIEW print path until their native layouts exist; their print action moves to the launcher in T107 and T109, after T105 and T108 (FR-054, FR-067) · `Module_Reprint/ViewModels/ViewModel_Reprint_Dunnage.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Volvo.cs`

**Checkpoint**: eleven of the eighteen FR-002 surfaces reach the one preview here — the receiving label from Phase 5, the receiving reprint page, and the nine tool, dialog and report surfaces — and none of them opens a browser or writes a temporary file. The other seven are not on it yet. The five native label layouts arrive in Phase 11 and take the count to sixteen, and the dunnage and Volvo reprint pages follow: their layouts arrive with T105 and T108 and their print action in T107 and T109, which takes it to eighteen. SC-001 is confirmed at Phase 11's checkpoint rather than this one. US6 is otherwise verifiable surface by surface.

---

## Phase 10: User Story 11 — The queue scope is unmistakable (Priority: P2)

**Goal:** every print action names the records it will use, with a count beside the name, and includes nothing outside that name (spec Phase 4: P-16, P-09).

**Independent Test:** queue rows for two operators, print from the finish page and from the reprint page, and confirm each sends only its named scope with its count shown, and that the queue is unchanged afterwards.

**Files:** `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `Module_Receiving/Models/Model_ReceivingQueueScopeCounts.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_PrintScopeTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBaseScopeTests.cs`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T092** [P] [US11] Test, written to fail first: the finish page sends only this receipt's labels, and the shared queue's rows from other operators are never included and never cleared or marked as printed (FR-067, FR-068) · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_PrintScopeTests.cs`
- [x] **T093** [P] [US11] Test, written to fail first: the reprint page's scope reads as the selected batch with its count, and the queue panel shows the receipt, batch and shared queue as three separate counts (FR-067, FR-068) · `MTM_Receiving_Application.Tests/Unit/Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBaseScopeTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 2 — the scope counts:**

- [x] **T094** [US11] The three named counts, held as one shape so a panel cannot show an ambiguous total (FR-067) · `Module_Receiving/Models/Model_ReceivingQueueScopeCounts.cs`

**⟶ Wait for T094 to finish, then:**

**Wave 2 — independent surfaces (different files):**

- [x] **T095** [P] [US11] The finish page names `This receipt` with its count and includes nothing else (FR-002, FR-067, FR-068) · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`
- [x] **T096** [P] [US11] The reprint pages name `Selected reprint batch` with its count and the queue panel names `Shared receiving queue` separately (FR-002, FR-067, FR-068) · `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`

**Checkpoint**: no print action can include another operator's rows by accident, and printing leaves the queue exactly as it was. US11 is independently verifiable.

---

## Phase 11: User Story 5 — The other labels print from the app too (Priority: P2)

**Goal:** the receiving mini label, master label, dunnage label, mini dunnage label and Volvo label each get a native layout that prints through the same window, in the spec's conversion order: mini receiving, master, dunnage and mini dunnage together, then Volvo (spec Phase 5: P-06, P-21).

**Independent Test:** print each of the five labels through the unified preview and compare the page against its existing LABELVIEW output field for field.

**Files:** `Module_LabelPrinting/Labels/ReceivingMini/Label_ReceivingMiniTemplate.cs`, `Module_LabelPrinting/Labels/Master/Label_MasterTemplate.cs`, `Module_LabelPrinting/Labels/Dunnage/Label_DunnageTemplate.cs`, `Module_LabelPrinting/Labels/DunnageMini/Label_DunnageMiniTemplate.cs`, `Module_LabelPrinting/Labels/Volvo/Label_VolvoTemplate.cs`, `Module_Shared/Settings/LabelCatalog.cs`, `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Dunnage.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Volvo.cs`, plus one fixture and one reference rendering per label under `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/`

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T097** [P] [US5] Test, written to fail first: the receiving mini label template produces its page size, orientation, element bounds and encoded barcode from a `TEST-` payload, and its reference rendering matches (FR-020, FR-021, FR-074) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingMiniTemplateTests.cs`
- [x] **T098** [P] [US5] Test, written to fail first: the master label template holds the same check, and the save-before-send order is asserted on the dialog that owns it (FR-020, FR-021, FR-053, FR-074) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelMasterTemplateTests.cs`
- [x] **T099** [P] [US5] Test, written to fail first: the dunnage and mini dunnage templates each hold the same check, the mini dunnage one on the `mini labels` type (FR-020, FR-021, FR-035, FR-074) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelDunnageTemplateTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelDunnageMiniTemplateTests.cs`
- [x] **T100** [P] [US5] Test, written to fail first: the Volvo label's data mapping into the template's content shape is correct on its own, before its layout is compared, then its layout check (FR-020, FR-021, FR-074) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelVolvoTemplateTests.cs`

### Implementation

**⟶ Wait for the tests for a label to exist (they fail), then build that label and flip its catalogue entry, in this order:**

**Wave 1 — the receiving mini label (spec conversion order, step 1):**

- [x] **T101** [P] [US5] The receiving mini label layout, authored from `docs/labelview/`, with every offset and font size a named millimetre constant and its reference rendering stored with its test (FR-020, FR-023, FR-074) · `Module_LabelPrinting/Labels/ReceivingMini/Label_ReceivingMiniTemplate.cs`
- [x] **T102** [US5] The receiving mini label action prints the native layout through the launcher on the `mini labels` type and no longer launches LABELVIEW (FR-002, FR-023, FR-035) · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — the master label (step 2):**

- [x] **T103** [P] [US5] The master label layout, its template revision recorded, with its reference rendering stored with its test (FR-020, FR-023, FR-074) · `Module_LabelPrinting/Labels/Master/Label_MasterTemplate.cs`
- [x] **T104** [US5] The master label dialog prints the native layout after the rows are saved and before anything is sent, keeping the order it already has (FR-002, FR-023, FR-053) · `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`

**⟶ Wait for Wave 2 to finish, then:**

**Wave 3 — dunnage and mini dunnage together (step 3):**

- [x] **T105** [P] [US5] The dunnage label layout with its reference rendering stored with its test (FR-020, FR-023, FR-074) · `Module_LabelPrinting/Labels/Dunnage/Label_DunnageTemplate.cs`
- [x] **T106** [P] [US5] The mini dunnage label layout on the `mini labels` type, with its reference rendering stored with its test (FR-020, FR-023, FR-035, FR-074) · `Module_LabelPrinting/Labels/DunnageMini/Label_DunnageMiniTemplate.cs`
- [x] **T107** [US5] The dunnage label and mini dunnage label actions print their native layouts, stop resolving the LABELVIEW executable, and the dunnage reprint page prints that layout through the launcher (its launcher path, deferred from T091) (FR-002, FR-023, SC-001) · `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Dunnage.cs`

**⟶ Wait for Wave 3 to finish, then:**

**Wave 4 — the Volvo label (step 4):**

- [x] **T108** [P] [US5] The Volvo label layout, authored from its decoded definition, with its reference rendering stored with its test (FR-020, FR-023, FR-074) · `Module_LabelPrinting/Labels/Volvo/Label_VolvoTemplate.cs`
- [x] **T109** [US5] The Volvo label action prints the native layout, stops resolving the LABELVIEW executable, and the Volvo reprint page prints that layout through the launcher (its launcher path, deferred from T091) (FR-002, FR-023, SC-001) · `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_Volvo.cs`

**⟶ Wait for Wave 4 to finish, then:**

- [x] **T110** [US5] Mark each converted label native and keep its LABELVIEW fallback offered by name until its physical acceptance record and owner sign-off exist, so retirement stays per label (FR-054, FR-076, FR-077) · `Module_Shared/Settings/LabelCatalog.cs`

**Checkpoint**: each label prints from the application through the same window, every layout has a sample payload, an automated check and a stored reference, and no fallback is retired without its record. T107 and T109 also move the dunnage and Volvo reprint pages onto their native layouts through the launcher, so all eighteen surfaces of FR-002 are on the one preview here and SC-001 is confirmed. US5 is independently functional label by label.

---

## Phase 12: User Story 8 — The Label Overlay is gone and nothing else is lost (Priority: P3)

**Goal:** the overlay leaves entirely, and the tag still prints its lot mark because the receiving label draws it from the load's own shape and colour code (spec Phase 4/5: P-08, P-04 remainder).

**Build boundary:** this phase compiles only at its end. The overlay views, services and models removed in Wave 1 are still named by `View_Receiving_Workflow.xaml.cs`, `View_Receiving_Review.xaml.cs`, `ViewModel_Receiving_Review`, `ViewModel_Shared_ShellActionBar` and `ModuleServicesExtensions` until Wave 2 lands, so no wave in this phase is a building checkpoint. Treat the phase as one change and build at its checkpoint. Removing every reference before deleting the type it names would mean reordering the phase; it is small enough to build once instead.

**Independent Test:** no surface offers an Overlay action, no source or test references it, the five overlay settings keys and the `Receiving.UiText.Shell.Overlay` entry are gone from the settings store and the defaults manifest, and a freshly printed receiving tag still carries its lot mark and caption.

**Files:** the five overlay views, the overlay view model, the two overlay services, the three overlay helpers, the nine overlay models and the enum, the two overlay contracts, `Module_Receiving/Helpers/Helper_PrinterDevMode.cs`, `Module_Receiving/Settings/ReceivingSettingsKeys.cs`, `Module_Receiving/Settings/ReceivingSettingsDefaults.cs`, `Module_Settings.Core/Defaults/settings.manifest.json`, `MainWindow.xaml`, `Module_Shared/ViewModels/ViewModel_Shared_ShellActionBar.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs`, `Module_Receiving/Views/View_Receiving_Review.xaml` (+`.xaml.cs`), `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, and the eight overlay test files

### Tests

**Tests wave — independent files, written to fail first:**

- [x] **T111** [P] [US8] Test, written to fail first: the receiving tag produced from a `TEST-` load carries the lot mark and its caption through `Helper_ReceivingLabelContent`, so the removal's precondition is proven rather than assumed (FR-048) · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_ReceivingLabelContentTests.cs`
- [x] **T112** [P] [US8] Test, written to fail first: no shell mode exposes an Overlay action and no settings category lists an overlay key (FR-047, FR-048) · `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_ShellActionBarTests.cs`

### Implementation

**⟶ Wait for the Tests to exist (they fail), then:**

**Wave 1 — independent removals (different files):**

- [x] **T113** [P] [US8] Delete the overlay surfaces and their view model, nothing replacing them (FR-047, FR-050) · `Module_Receiving/Views/View_Receiving_LabelOverlayWindow.cs`, `View_Receiving_LabelOverlayDialog.xaml`, `View_Receiving_LabelOverlayDialog.xaml.cs`, `View_Receiving_LabelOverlayAdvancedWindow.cs`, `View_Receiving_LabelOverlayAdvancedDialog.xaml`, `View_Receiving_LabelOverlayAdvancedDialog.xaml.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_LabelOverlay.cs`
- [x] **T114** [P] [US8] Delete the overlay services, helpers, models, enum and contracts, including the duplicated `Helper_PrinterDevMode` and the settings model with its misleading storage remark (FR-047, FR-079) · `Module_Receiving/Services/Service_ReceivingLabelOverlay.cs`, `Service_ReceivingLabelOverlaySettings.cs`, `Module_Receiving/Helpers/Helper_LabelOverlayPrinter.cs`, `Helper_LabelOverlayPrintPreview.cs`, `Helper_LabelOverlayPrintDialog.cs`, `Helper_PrinterDevMode.cs`, `Module_Receiving/Models/Model_LabelOverlay*.cs`, `Model_ReceivingLabelOverlayItem.cs`, `Module_Receiving/Enums/Enum_LabelOverlayPrintFormat.cs`, `Module_Receiving/Contracts/IService_ReceivingLabelOverlay.cs`, `IService_ReceivingLabelOverlaySettings.cs`
- [x] **T115** [P] [US8] Delete the overlay tests (FR-047) · `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Helpers/Helper_LabelOverlayPrinterTests.cs`, `Helper_LabelOverlayPrinterCardSheetTests.cs`, `Helper_LabelOverlayPrinterGlyphTests.cs`, `Helper_LabelOverlayPrinterGlyphInkTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Models/Model_LabelOverlayPrintSettingsTests.cs`, `Model_ReceivingLabelOverlayItemTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_LabelOverlayPreselectionTests.cs`, `ViewModel_Receiving_LabelOverlayWorkOverlayTests.cs`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — the wiring that pointed at it (different files):**

- [x] **T116** [P] [US8] Remove the overlay action-bar slot and its `Overlay` mode from the shell, and every assignment of them: the receiving workflow's two command factories (`ViewModel_Receiving_Workflow.cs:1301–1420` and `:1473–1477`) and their handlers (`View_Receiving_Workflow.xaml.cs:49`, `:97`, `:395–439`); the review page's overlay button and handler (`View_Receiving_Review.xaml:595`, `View_Receiving_Review.xaml.cs:32–55`, `ViewModel_Receiving_Review.cs:347–500`); and the hidden assignment Dunnage makes to the same slot (`ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs:561`) (FR-047) · `MainWindow.xaml`, `Module_Shared/ViewModels/ViewModel_Shared_ShellActionBar.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs`, `Module_Receiving/Views/View_Receiving_Review.xaml`, `Module_Receiving/Views/View_Receiving_Review.xaml.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Review.cs`, `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`
- [x] **T117** [P] [US8] Remove the overlay settings keys and the literal `Overlay` UI-text default at `ReceivingSettingsDefaults.cs:27` from the receiving key set and its defaults map, with no overlay button to remove because the manifest and store are the real hooks (FR-047, FR-049, FR-079) · `Module_Receiving/Settings/ReceivingSettingsKeys.cs`, `Module_Receiving/Settings/ReceivingSettingsDefaults.cs`
- [x] **T118** [P] [US8] Remove the five `Receiving.LabelOverlay.*` entries and the `Receiving.UiText.Shell.Overlay` entry from the manifest, touching no other section (FR-047) · `Module_Settings.Core/Defaults/settings.manifest.json`

**⟶ Wait for Wave 2 to finish, then:**

- [x] **T119** [US8] Remove the overlay registrations, leaving the module registrations otherwise intact (FR-047) · `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`
- [x] **T120** [US8] Record the removal in the Receiving change log: the storage finding, the lot-mark check, the retired card sheet, and the settings rows left for the owner to approve separately (FR-048, FR-049, FR-079) · `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`

**Checkpoint**: no source file, test, settings key or manifest entry mentions the Label Overlay, no MySQL object was touched, and the tag still prints its lot mark. US8 is independently verifiable.

---

## Phase 13: Polish

**Files:** `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/PhysicalAcceptanceChecklist.md`, the change logs of every touched module, `Module_Shared/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_LabelPrinting/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Reprint/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_ShipRec_Tools/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Reporting/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Dunnage/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Volvo/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Core/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Core/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, `MTM_Receiving_Application.Tests/Documentation/Changes-and-Decisions/Change-Log.md`, `docs/development/Change-Log.md`, `Module_Core/Helpers/Helper_PrintDocumentHtml.cs`, `Module_ShipRec_Tools/Helpers/Helper_HtmlReportExport.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Core/Helpers/Helper_PrintDocumentHtmlTests.cs`

**Wave 1 — independent (different files):**

- [x] **T121** [P] [POLISH] Delete the HTML page path its last caller left behind: `Helper_PrintDocumentHtml`, `Helper_HtmlReportExport` and the helper's tests, so no surface can reopen a browser hand-off once FR-017 is satisfied (FR-017) · `Module_Core/Helpers/Helper_PrintDocumentHtml.cs`, `Module_ShipRec_Tools/Helpers/Helper_HtmlReportExport.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Core/Helpers/Helper_PrintDocumentHtmlTests.cs`
- [x] **T122** [P] [POLISH] The physical acceptance record per printer, driver and media combination — correct tray, no clipped edges, readable text, a scannable barcode, the copy count, cut lines — beside the label fixtures, stating that a label's LABELVIEW fallback is retired only when its line here and its owner sign-off exist, and naming the combinations still unanswered in open decision 5 (FR-075, FR-077, SC-018) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/PhysicalAcceptanceChecklist.md`

**⟶ Wait for Wave 1 to finish, then:**

**Wave 2 — independent change logs (different files):**

- [x] **T123** [P] [POLISH] Change log for the shared print stack: the decision that services are not mediator handlers with the waiver's owner and expiry date, the mirror-as-cache rule, the ClosedXML addition, and the reminder that no stored procedure was added to either MySQL or SQL Server · `Module_Shared/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T124** [P] [POLISH] Change log for label printing: print-type setups, the direct path's move off the UI thread, the retained job, and the six label revisions · `Module_LabelPrinting/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T125** [P] [POLISH] Change logs for the surface modules: reprint, ShipRec tools, reporting, dunnage and Volvo, each recording the one control, the scope name and the browser hand-off it retired · `Module_Reprint/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_ShipRec_Tools/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Reporting/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Dunnage/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Volvo/Documentation/Changes-and-Decisions/Change-Log.md`
- [x] **T126** [P] [POLISH] Change logs for the core, settings and test modules, and the development log's Last Updated line · `Module_Core/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Core/Documentation/Changes-and-Decisions/Change-Log.md`, `Module_Settings.Receiving/Documentation/Changes-and-Decisions/Change-Log.md`, `MTM_Receiving_Application.Tests/Documentation/Changes-and-Decisions/Change-Log.md`, `docs/development/Change-Log.md`

**⟶ Wait for Wave 2 to finish, then:**

- [x] **T127** [POLISH] Validate against the Success Criteria: build `MTM_Receiving_Application.slnx`, then build and run the test project on its own, and walk all nineteen criteria against the eighteen-surface table, recording each result with its evidence (SC-001, SC-002, SC-003, SC-004, SC-005, SC-006, SC-007, SC-008, SC-009, SC-010, SC-011, SC-012, SC-013, SC-014, SC-015, SC-016, SC-017, SC-018, SC-019) · `MTM_Receiving_Application.Tests/Documentation/Changes-and-Decisions/Change-Log.md`

---

## Dependencies & Execution Order

**Phase order.** Setup → Foundational → US3 → US9 → US10 → US1 → US2 → US7 → US4 → US6 → US11 → US5 → US8 → Polish. This is `spec.md`'s Recommended sequence Phase 0 through 5, with the shared foundation hoisted ahead of Phase 2 because Phase 1 reads the catalogue and the result model.

**Waves, phase by phase.**

- **Setup.** One wave of three independent tasks. Everything after it depends on it; T001 in particular must run before any renderer or template is touched.
- **Foundational.** Six waves: models, then contracts and the catalogue (tests then source), then the mirror, capabilities and logging, then the rule table, validator and job logger, then the test wave, then seeding and registration. Waves 2 to 6 each depend on the one before.
- **US3.** Tests wave, then one implementation wave of two independent tasks, the direct path and the label-keyed settings face.
- **US9.** Tests wave, then the item model, the help topic and the settings shortcut (wave 1), the control's view model (wave 2), the control (wave 3), the three surfaces (wave 4), and the contract test (wave 5). Each wave waits for the one before.
- **US10.** One tests wave, then T049.
- **US1.** Tests wave, then the launcher, then the view model and the window, then registration and the removal of the old helper, then the finish page's re-point. T054 and T055 are independent of each other; T056 and T057 are independent of each other.
- **US2.** One tests wave of four independent fixtures, then the shared sample payload, then the parity wiring.
- **US7.** Two tests, then the view model and the hub card (independent), then the page and the header mapping.
- **US4.** Three tests, then the renderer and the exporter (independent), then the table controls' view model, which fills the preview view model's table-shaping slot opened in US1, then registration.
- **US6.** Four tests, then the board, lot marking, the dunnage book, the delivery schedule and the receiving analytics tool (independent), then the two dialogs, the batch report and the end-of-day report (independent), then the three reprint pages (independent). T091 gives the dunnage and Volvo reprint pages their control and scope here and leaves their print action on the LABELVIEW path; that action moves to the launcher in US5's T107 and T109, after T105 and T108, so Phase 9's checkpoint counts eleven surfaces, the five native labels take it to sixteen, and T107 and T109 take it to eighteen when SC-001 is confirmed at Phase 11 instead.
- **US11.** Two tests, then the counts shape, then the finish page and the reprint surface (independent, after the counts shape).
- **US5.** One tests wave of four fixtures, then four implementation waves in the spec's conversion order: mini receiving; master; dunnage and mini dunnage together; Volvo. T110 closes the phase and depends on all four.
- **US8.** Two tests, then the removal of the overlay surfaces and their view model, of the services, models and contracts, and of the overlay tests (independent files), then the shell wiring, the receiving keys and the manifest (independent files), then registration and the change log. The phase compiles only at its end, because the removed types stay named by the shell and the receiving views until the second wave lands; build at the Phase 12 checkpoint, not at a wave boundary.
- **Polish.** The checklist, the retirement rule and the removal of the HTML page path (independent), then the change logs (independent), then the Success Criteria run, which depends on everything.

**What each earlier phase unblocks.** Foundational unblocks every story. US3's complete setup and result model unblock US9's primary action and `Print again`. US9's control unblocks every surface that hosts it. US1's launcher unblocks the preview on all eighteen surfaces. US4's table renderer and its table options unblock US6's table surfaces: until US4 fills the preview's table-shaping slot, a table document opens with no column list, sort, corrections or export, which is the state US2 and US1 are proven in. US5 unblocks US8, which lands only after the native receiving and mini labels are proven.

**Answers the plan left open, decided here.** The print control's `Preview` action is bound to the launcher as a nullable dependency, so US9 lands before US1 without a dead menu entry: the item is absent while no launcher is registered and appears on every host once US1 registers it. The per-surface `IsPrintActive` flag lives on `ViewModel_Shared_PrintControl`, one instance per surface, rather than being redeclared on eighteen view models. The review's circular dependency between P-11 and P-20 is broken by capturing the receiving tag's reference rendering in Setup, before any renderer changes; each new label's reference is captured with its own fixture in US5.

## Phase 14: Convergence

Six gaps between the built tree and `spec.md` were found after the 127 tasks were closed. Three are view-model and service work that no window binds, one is messaging the preview never shows, one is a test-side reference the change log argues against, and one is an instruction file the overlay removal left contradicting the code. None changes a schema, a stored procedure, a package or a public contract, and none reopens a task above.

- [x] **T128** [US4] Bind the table-shaping controls in the preview window: the visible-column list with its ticks and `Move up`/`Move down`, the sort choice, the corrections column and `Export to Excel`, shown only when the preview view model's table-shaping slot is present and absent on every label print type, exporting through `ViewModel_Shared_PrintTableOptions.ExportAsync` from a save picker, and re-rendering with the shown page clamped on each change, because `View_Shared_PrintPreviewWindow.xaml` binds none of the completed and unit-tested table view model, table renderer and `ClosedXML` exporter and its code-behind has no picker, so no operator can reach the controls per FR-026, FR-027, FR-028, FR-029, FR-031, US4, SC-004, SC-007 (missing) · `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml.cs`
- [x] **T129** [US9] Give the one result strip `Print again`, `Details` and the single-label replacement on every surface: bind `CanPrintAgain` and run `ViewModel_Shared_PrintControl.PrintAgainAsync` and `PrintSingleLabelAsync` from the host, and show `Model_PrintJobResult.Message` behind `Details`, because the two methods and the flag exist and are only ever called by tests while `Control_Shared_PrintControl.xaml` binds the result sentence alone, so US9's repeat and damaged-label scenarios cannot be reached from any surface per FR-057, FR-059, US9/AC2, US9/AC3, SC-014 (missing) · `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml`, `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml.cs`
- [x] **T130** [US1] State the job's outcome in the preview itself: keep the window open until the launcher has spooled the job and show sent or failed there with the printer named and another attempt offered, or record why the preview closes first, because `ViewModel_Shared_PrintPreview.PrintAsync` completes and the window closes before `Service_SharedPrintPreviewLauncher.ShowCoreAsync` spools, so the preview's strip can only carry a range refusal, a redraw failure or a setup-save failure and FR-011's outcome wording never appears in the preview per FR-011 (partial) · `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`, `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml.cs`
- [x] **T131** [US1] Make the preview state the printer situation and hold `Print` disabled when there is no printer: say that no printer is installed, or that the saved printer is not on this machine and which one was chosen instead, and keep `Print` disabled in the first case, because `ResolvePrinter` falls back silently, the window binds no such message and `ResultText` is assigned only for a range refusal, a redraw failure and a setup-save failure, so the two printer edge cases behave as the spec writes them to forbid per spec Edge Cases (no printer installed, saved printer no longer present), FR-006 (missing) · `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml`
- [x] **T132** [POLISH] Give the master, dunnage, mini dunnage and Volvo layouts the stored reference rendering FR-074 asks for, or record the owner's decision not to take one beside the label, because each already holds a fixed `TEST-` payload and page-size, frame-bounds and barcode assertions while only the receiving tag and the mini label's header band hold a reference image, and the change log's reason argues against certifying a guessed value rather than against pinning a rendering per FR-074 (partial) · `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/`, `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures/`
- [x] **T133** [US8] Correct `.github/instructions/architecture/labelview-mainwindow-user-label-buttons.instructions.md`, which still tells a reader that the receiving label overlay keeps its own `Helper_PrinterDevMode`, that the Shift-clicks open the old WinForms preview through `Helper_PrintPreview` and the printer dialog, that setups are stored per label, and to keep the cut-out card sheet and the overlay print settings, because every one of those was removed or replaced by this change and the last instruction contradicts FR-050 per FR-050, SC-008 (contradicts) · `.github/instructions/architecture/labelview-mainwindow-user-label-buttons.instructions.md`

## Phase 15: Convergence

Second pass. The six gaps the last convergence appended (T128–T133) are closed; what remains is four more cases of the class that pass named — behaviour that exists in a view model, a service or a page and that no runtime path reaches — plus five smaller unmet obligations. None changes a schema, a stored procedure, a package or a public contract, and none reopens a task above. The evidence is the built tree on `020-unified-print-preview`, read against `spec.md`, `plan.md` and the constitution. The 290 pre-existing skips, the printer-dependent half of SC-002, SC-018 and SC-019, the six recorded label assumptions, the five overlay settings rows left by owner decision, the deliberate paper-layout changes and the two tooling flakes are the accepted boundaries and are not findings.

- [x] **T134** [US3] Resolve the printer before any refusal so the preview can open on the default: when nothing is saved for the print type, when the saved printer is not on this machine, and when no printer is installed, choose from `GetInstalledPrinters`/`GetDefaultPrinter` and reach `ViewModel_Shared_PrintPreview`, which already selects the default, names the swap and keeps `Print` disabled with the reason, because `ShowCoreAsync` calls `FindRefusal` (line 157) before it constructs the view model (line 182) and the validator refuses an empty printer name (line 65) and any `Resolve` failure, so a first run with no saved setup, a stale saved printer, or a machine with no printer is refused before the window opens instead of the preview opening per FR-006, US3/AC2 and the spec's Edge Cases (no printer installed; saved printer no longer exists; no saved setup and no mirror), while `ResolvePrinter` (view model line 752), `PrinterMessage` and `CanPrint` (line 204) are unit-tested and unreachable (contradicts) · `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`, `Module_Shared/Services/Service_SharedPrintJobValidator.cs`
- [x] **T135** [US9] Make the strip's `Print again`, `Details` and the single-label replacement work from the surface that offers them: give each host's control what a repeat needs, or a repeat path for its surface-print branch, because the three hosts pass `printAction` only — `ViewModel_Receiving_Workflow.cs:410`, `ViewModel_Reprint_ModuleBase.cs:147`, `ViewModel_Shared_MasterLabelDialog.cs:175` — so the result is applied with `request: null` (control line 368), `PrintAgainAsync` returns at line 285 without sending or saying anything, and `CanReplaceSingleLabel` (line 214) stays false, while the other thirteen surfaces report only a status sentence (`ViewModel_Tool_MaterialAvailabilityBoard.cs:614`, `ViewModel_Tool_DeliverySchedule.cs:220`, `ViewModel_Reporting_Main.cs:544`, `ViewModel_Volvo_ShipmentEntry.cs:1145`, `ViewModel_Dunnage_WorkFlowViewModel.cs:633`) and show no strip at all; `CanPrintAgain` is also false after a failure (line 437) although plan §2 gives a failed job an explicit `Print again`, per FR-057, FR-059, FR-071, US9/AC2, US9/AC3, SC-014 (missing) · `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`, the thirteen surface view models and their views
- [x] **T136** [US7] Run the legacy per-label setup migration once per operator: call `Service_SharedPrintSettings.MigrateLegacySetupsAsync` (line 135) from the first read of an operator's print settings — sign-in, startup, or the `Printing` page's load — behind the existing `Printing.Migration.Completed` guard, because no production file calls it (`MigrateLegacy` is found only in the definition, its private helpers and one test), so no existing per-label setup is ever moved to the print type that label now uses per FR-044 (missing) · `Module_Shared/Services/Service_SharedPrintSettings.cs` caller, `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs` or the startup/session path
- [x] **T137** [US10] Offer `Reconfigure` and `Use printer defaults` when a saved setup no longer applies: bind the two choices beside the failure, because `IService_SharedPrintSettings.ApplyDefaultsAsync` (line 127) is called by nothing and the refusal sentence names both actions (validator line 95) with neither reachable, so FR-062's offer exists only as wording per FR-062, SC-015 (missing) · `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml`, `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`, `Module_Shared/Services/Service_SharedPrintJobValidator.cs`
- [x] **T138** [US7] Make `Test print` prove the row the operator is looking at: pass the row's setup to the test page, or save the row before testing, because the page calls `_testPage.PrintOnePageAsync(row.PrintType.Key, …)` (line 107) and the service re-reads the store (line 99), so an unsaved printer choice is ignored and a fresh row whose printer is visibly chosen prints nothing per FR-042, US7/AC2, SC-010 (partial) · `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`, `Module_Shared/Services/Service_SharedPrintTestPage.cs`
- [x] **T139** [US10] Render the preview's pages off the UI thread and let the job's token stop them: move `RenderPreviewPages` (line 122) into the worker path for the first open and for every `Rerender` (lines 191-192, today synchronous on the caller's thread for each orientation, printer or table change) and test the token between pages, per FR-069 (partial) · `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`
- [x] **T140** [US1] Disable First, Previous, Next and Last at the ends of the job: the state is computed (`CanGoPrevious` line 481, `CanGoNext` line 484) and asserted by tests, but the commands are always executable (lines 552, 562) and the window binds only `Command` (`View_Shared_PrintPreviewWindow.xaml` lines 224, 226), so the buttons never grey out per US1/AC2 (partial) · `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`, `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml`
- [x] **T141** [US1] Open the preview centred on its owning window: `ShowWindowAsync` (line 100) creates and activates it with no owner and no placement, and `Model_PrintPreviewRequest.OwnerWindowHandle` is used only for `Print setup`, per FR-015 (missing) · `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`
- [x] **T142** [US9] Remove or justify `PrintLabelsNativelyCommand`: the view model still exposes the command at `ViewModel_Receiving_Workflow.cs:973`, no XAML binds it since the Shift-click path went with US9/T043, and three test files still exercise it, so it is an orphaned public entry point left by the removal per FR-016, US9/T043 (unrequested) · `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_WorkflowTests.cs`, `MTM_Receiving_Application.Tests/Unit/Module_Receiving/ViewModels/ViewModel_Receiving_PrintScopeTests.cs`