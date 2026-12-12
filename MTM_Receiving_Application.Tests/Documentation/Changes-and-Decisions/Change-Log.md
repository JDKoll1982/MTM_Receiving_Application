<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-11
- Quick TOC:
  - Line 14-34: ## 2026-12-11 - The XAML scan guards were scanning the wrong folder
  - Line 36-66: ## 2026-12-10 - The nineteen Success Criteria, walked with their evidence
  - Line 68-84: ## 2026-12-10 - What this change added to the suite, and what it deleted
  - Line 86-90: ## 2026-12-07 - Master label tests
  - Line 92-95: ## 2026-12-01 - Private field naming
[DOC-META-END]
-->

# Change Log

## 2026-12-11 - The XAML scan guards were scanning the wrong folder

- **`HelpButtonUsageTests` had been passing without scanning a single view.** Its root finder walked up from the
  test output looking for a `Module_Core` folder, which the test project also has, so the search stopped one
  level too high and enumerated the *test* project's XAML. The two scanned guards therefore asserted against an
  empty offender list every run. The finder now uses `MainWindow.xaml`, the marker the other suites already use,
  and each scan asserts a floor on what it matched (20 help buttons, 9 date-range flyouts) so a broken scan fails
  instead of passing quietly.
- **Build output is excluded from both scans.** The XAML compiler leaves copies of every view under `obj\...`,
  and those stale copies were being read as views: a Dunnage flyout that had already dropped
  `ApplyButtonText`, and the shared theme file defining `HelpButtonStyle`, were reported from their `obj` copies.
  The scanners now skip `bin`, `obj`, `artifacts`, `.git`, `.vs`, `node_modules` and `TestResults`.
- **Two guards were wrong about their own subject.** The "old help glyph" check read every `FontIcon` in the
  tree, which flagged MainWindow's Documentation navigation icon, so it now looks only inside help buttons; the
  "own help style" check flagged the one legitimate home, `Module_Core/Themes/HelpButton.xaml`, which is now
  exempt.
- **New coverage from the same review:** `DateRangeFlyoutUsageTests` (no page sets the off-shape flyout
  attributes; the control still offers the five picks and the one accent apply button),
  `Helper_DateRangePresetDatesTests` (the five picks' dates, at a Sunday week, a quarter that starts in the
  previous month, and an unknown key) and the print-control help guard.
- Suite after the fix: **2506 passed, 0 failed, 291 skipped, 2797 total**.

## 2026-12-10 - The nineteen Success Criteria, walked with their evidence

Builds, both of them, run in this order: `dotnet build MTM_Receiving_Application.slnx` then
`dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`, both with **0 errors**;
then `dotnet test` on the test project: **2289 passed, 0 failed, 290 skipped, 2579 total**.

| Criterion | Result | Evidence |
| --- | --- | --- |
| SC-001 | Pass in tests, unconfirmed on hardware | Ten view models reach `IService_SharedPrintPreviewLauncher` (reporting, master dialog, batch report, dunnage book, the board and its two dialogs, delivery schedule, lot marking, receiving analytics) and the rest through `ViewModel_Shared_PrintControl`. No print path launches LABELVIEW except the label-file menu items the owner asked to keep. |
| SC-002 | Unverifiable here | Needs a printer to count dialogs after the preview. The direct path sets `PrintController = StandardPrintController` and the tests assert no dialog call is made, but only a machine with a driver can prove it. |
| SC-003 | Pass in tests | `LabelReceivingReferenceTests` compares the tag against the stored pre-change reference: four pixels differ in 8.4 million. The six named attributes are asserted by name in `LabelReceivingTemplateTests`. |
| SC-004 | Pass in tests | `PrintTypeCatalogTests` and `Model_PrintDocument` hold the rule: label-shaped print types offer no columns, sort, corrections or export; a table-shaped type offers them only when the document holds a table block. |
| SC-005 | Pass by inspection and tests | Exactly one `View_Shared_PrintPreviewWindow` and one `ViewModel_Shared_PrintPreview` exist in the source tree. |
| SC-006 | Pass in tests | `Service_SharedPrintSettingsTests` round-trips each print type for one operator and proves a second operator on the same PC sees their own; the JSON mirror's `SavedAt` decides which copy wins. |
| SC-007 | Pass in tests | `Service_SharedPrintExcelExporterTests` compares the workbook against the preview's visible columns, their order and the rows shown. |
| SC-008 | Pass | No source file, test, settings key or manifest entry mentions the Label Overlay except the assertion that forbids it (`ShellOverlayAbsenceTests`). The tag's lot mark is asserted by `Helper_ReceivingLabelContentTests`. |
| SC-009 | Pass | `git status` shows **zero** changed `.sql` files. No schema or procedure was altered; settings writes reuse `sp_SettingsCore_User_Upsert`. |
| SC-010 | Pass in tests | `ViewModel_Settings_PrintingTestPrintTests` holds the settings page in place and asserts one page is sent per print type, with the outcome reported on the page. |
| SC-011 | Pass in tests | `ViewModel_Shared_PrintControlTests` asserts one action with no modifier key, and the surfaces' tests assert no second button beside it. |
| SC-012 | Pass | The two builds above, 0 errors each, and the suite green. |
| SC-013 | Pass by inspection and tests | The control hosts at `View_Receiving_Workflow`, `View_Reprint_ModulePage` and `View_Shared_MasterLabelDialog`, with the tool surfaces hosting it in their own pages; no Shift-click path and no second print button remain. |
| SC-014 | Pass in tests | `ViewModel_Shared_PrintControlRepeatTests` asserts a repeat of *n* labels sends *n* on the same setup, and the single-label replacement sends one. |
| SC-015 | Pass in tests | `Service_SharedPrintJobValidatorTests` refuses a job whose printer, driver block, paper or tray no longer applies, naming the failing check, and never substitutes another printer. |
| SC-016 | Pass in tests | `ViewModel_Shared_PrintControlBusyStateTests` asserts two activations during one job submit exactly one. |
| SC-017 | Pass in tests | `Helper_SharedPrintResultTextTests` and `Helper_SharedPrintJobSummaryTextTests` assert every result names the printer, the count and the job identifier, and that no result claims a page physically printed. |
| SC-018 | Pass for the automated half, waiting on the owner for the physical half | Six layouts, six sample payloads, six fixtures, plus `PhysicalAcceptanceChecklist.md` and the contact sheet. The only retired fallback is `Receiving`, which is the parity anchor, not a converted label; the other five keep theirs until the checklist rows and the sign-off exist. |
| SC-019 | Partly verifiable | Preparation runs off the UI thread and the busy state is asserted against two activations; closing the preview during preparation is asserted to leave no job behind. No timing baseline can be measured without the real printers this change was never able to reach. |

**What this walk cannot say.** Four criteria need hardware or a person: SC-002 (no dialogs after the preview), the physical half of SC-018, and SC-019's timing. They are recorded as open, not as passes.

- Feature: the unified print refactor (T127).

## 2026-12-10 - What this change added to the suite, and what it deleted

- **Added** fixtures for the shared print stack (settings, capabilities, validator, job logger, the page plan,
  the mirror, the table and PDF exporters, the preview and the print control), the six label layouts, the
  five print surfaces of US6, the four added label surfaces, and `PhysicalAcceptanceChecklist.md` beside the
  label fixtures. `LabelContactSheetTests` renders all six labels into one image for the owner.
- **Deleted**, each after a grep showed no remaining caller: the eight Label Overlay fixtures and the
  `Helper_PrintDocumentHtml` fixture, and the sixteen board tests that described the HTML formatters
  removed in the same pass.
- **The convention guard still scans `tools/**` and every new file**, so a new source file has to satisfy
  it: file-scoped namespaces, `_camelCase` and `s_camelCase` fields, `Async` suffixes, no `async void`
  view-model methods, three-underscore test names and `TEST-` data.
- **Known tooling flake.** `write-context.py` renames its temporary file over the journal once, with no
  retry, so an indexer or antivirus holding the target for an instant fails the write. It happened twice in
  this run; each time the batch had applied and only `last_action` was stale, which was fixed by writing
  that field alone. The script was not changed and the journal was never rewritten to work around it.
- Feature: the unified print refactor (T126).

## 2026-12-07 - Master label tests

- New tests for the payload builder (both separators, field order, empty lots, comma preserved, separator substitution, invariant quantities), the master label service and its clear path, the shared dialog (empty selection, mixed identity, save then launch, unconfigured file, multi-label indices, 960 pieces into five 192s), path resolution precedence, the three settings round-trips, and the Volvo action-row contract.
- All use `TEST-` data and run in the unit suite.
- Feature: `specs/019-master-label-print`.

## 2026-12-01 - Private field naming

- Renamed 35 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.
