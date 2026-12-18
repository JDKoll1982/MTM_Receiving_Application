# Tasks: Print Labels Directory Page

**Scale note**: ~30 files across Module_LabelPrinting, one method on IService_Window, MainWindow text, DI registration, and tests. Watch that gating stays pure/testable and each modal validates before printing.

## Phase 1: Setup

- [x] **T001** [US1] Add the page/session models · Module_LabelPrinting/Models/Model_PrintLabelsItem.cs, Model_PrintLabelsPanel.cs, Model_PrintLabelsGateInputs.cs
- [x] **T002** [US1] Add the seven modal input models · Module_LabelPrinting/Models/Model_PrintLabels_*.cs

**⟶ Wait for Wave 1 to finish, then:**

- [x] **T003** [US1] Add the eight-panel catalog helper · Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs
- [x] **T004** [US2] Add the pure gate helper · Module_LabelPrinting/Helpers/Helper_PrintLabelsGate.cs
- [x] **T005** [US4] Add document input validation helper · Module_LabelPrinting/Helpers/Helper_PrintLabelsDocumentInputs.cs

## Phase 2: Foundational

**Wave 2 — independent files:**

- [x] **T006** [US1] Add safe route-navigation method to IService_Window and MainWindow · Module_Core/Contracts/Services/IWindowService.cs, Module_Core/Services/Service_Window.cs, MainWindow.xaml.cs
- [x] **T007** [US1] Rename Other Labels to Print Labels in MainWindow markup and search catalog · MainWindow.xaml, MainWindow.Search.cs
- [x] **T008** [US3] Add tab selection to the hosted Home Location view · Module_LabelPrinting/Views/View_LabelPrinting_HomeLocation.xaml, View_LabelPrinting_HomeLocation.xaml.cs
- [x] **T009** [US4] Add document service contract · Module_LabelPrinting/Contracts/IService_LabelPrinting_PrintDocuments.cs
- [x] **T010** [US4] Add print document builders helper · Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs
- [x] **T011** [US4] Add print document service implementation · Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

**⟶ Wait for Wave 2 to finish, then:**

- [x] **T012** [US1] Rewrite the Print Labels page and view model with Expander panels and all item actions · Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml, View_LabelPrinting_OtherLabels.xaml.cs, ViewModels/ViewModel_LabelPrinting_OtherLabels.cs
- [x] **T013** [US4] Add the seven modal dialogs and their view models · Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_*.xaml(.cs), Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_*Dialog.cs
- [x] **T014** [US1] Register the new services, dialogs and view models in DI · Infrastructure/DependencyInjection/ModuleServicesExtensions.cs

## Phase 3: User Story 1 — Directory and navigation (Priority: P1)

Files: Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml, Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs, Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs

### Tests

- [x] **T015** [US1] Test the panel catalog (8 panels, order, exact titles/items, no Lookup/excluded) · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalogTests.cs

### Implementation

- [x] **T016** [US1] Verify directory items navigate (top-level via route service, hosted locations inside the page with back tooltip `Back to Print Labels`) · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs

**Checkpoint**: Print Labels page shows eight collapsed panels and all non-gated items open their destinations.

## Phase 4: User Story 2 — Gating (Priority: P1)

Files: Module_LabelPrinting/Helpers/Helper_PrintLabelsGate.cs, Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs

### Tests

- [x] **T017** [US2] Test gate rules for sign-in, lot code cards, saved-label queues, and unavailable services · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Helpers/Helper_PrintLabelsGateTests.cs
- [x] **T018** [US2] Test the page gate evaluation applies disabled reasons on service failure and refresh · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabelsGateTests.cs

### Implementation

- [x] **T019** [US2] Implement async gate evaluation on page load with error isolation and tooltip reason binding · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs, Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml

**Checkpoint**: Disabled buttons match the workflow gates and never crash the page on failures.

## Phase 5: User Story 3 — Label and saved-label actions (Priority: P1)

Files: Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs, Module_LabelPrinting/Helpers/Helper_PrintLabelsLabelRows.cs

### Implementation

- [x] **T020** [US3] Implement Master Label (Receiving/Dunnage/Volvo), Lot Code Cards, Blank Labels, Mini Part Labels, Saved Labels (Receiving/Dunnage), and label route actions with fresh dialog/window instances · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs, Module_LabelPrinting/Helpers/Helper_PrintLabelsLabelRows.cs

**Checkpoint**: Every label item opens its existing dialog, window, or route with the correct module configuration.

## Phase 6: User Story 4 — End of Day Report modal (Priority: P1)

Files: Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_EndOfDayReport.xaml(.cs), Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_EndOfDayReportDialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs, Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

### Tests

- [x] **T021** [US4] Test End of Day modal validation and saved-settings document shaping · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Helpers/Helper_PrintLabels_EndOfDayTests.cs

### Implementation

- [x] **T022** [US4] Implement the End of Day modal, document builder with saved row display mode/columns/sort, and preview launch · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_EndOfDayReportDialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs

**Checkpoint**: Valid selection opens the shared preview; invalid selection is refused with a message.

## Phase 7: User Story 5 — Analysis modals (Priority: P1)

Files: Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_DeliveryScheduleDialog.cs, ViewModel_LabelPrinting_ReceivingAnalyticsDialog.cs, ViewModel_LabelPrinting_PartDossierDialog.cs, ViewModel_LabelPrinting_TransactionSheetDialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs, Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

### Tests

- [x] **T023** [US5] Test Analysis modal validation and builder outputs · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Helpers/Helper_PrintLabels_AnalysisDocumentsTests.cs

### Implementation

- [x] **T024** [US5] Implement the four Analysis modals and their document builders (Delivery Schedule, Receiving Analytics with chart, Part Dossier, Transaction Sheet) · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_*Dialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs, Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

**Checkpoint**: Each Analysis modal validates inputs, loads data, and opens the shared preview.

## Phase 8: User Story 6 — Utilities modals (Priority: P2)

Files: Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_HeatLotReportDialog.cs, ViewModel_LabelPrinting_NonInventoriedBookDialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs, Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

### Tests

- [x] **T025** [US6] Test Utilities modal validation and document shaping · MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Helpers/Helper_PrintLabels_UtilitiesTests.cs

### Implementation

- [x] **T026** [US6] Implement the Heat / Lot Management Report and Non-Inventoried Book modals and document builders · Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_HeatLotReportDialog.cs, ViewModel_LabelPrinting_NonInventoriedBookDialog.cs, Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs, Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs

**Checkpoint**: Both Utility modals validate, load data with saved preferences, and open the shared preview.

## Phase 9: Polish

- [x] **T027** [P] Update Module_LabelPrinting documentation and any other docs mentioning Other Labels · Module_LabelPrinting/Documentation/Overview/About-This-Module.md, Module_LabelPrinting/Documentation/Changes-and-Decisions/Change-Log.md, Module_Shared/Settings/LabelCatalog.cs docs
- [x] **T028** Run solution build, test project build, and test suite; fix regressions and convention guard failures · MTM_Receiving_Application.slnx, MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj

## Dependencies & Execution Order

Setup (T001-T005) → Foundational waves (T006-T011, then T012-T014) → US1 (T015-T016) → US2 (T017-T019) → US3 (T020) → US4 (T021-T022) → US5 (T023-T024) → US6 (T025-T026) → Polish (T027-T028). T001→T002→T003/T004/T005 are sequential within Setup; Wave 2 files are independent; T012-T014 depend on Wave 2; tests in each story depend on that story's implementation files.

## Phase 10: Convergence

- [x] T029 Add unit tests proving every document preview method of IService_LabelPrinting_PrintDocuments opens the shared print preview with PrintTypeCatalog.NormalPrintPaperKey and the supplied owner window handle per SC-003 (partial)
