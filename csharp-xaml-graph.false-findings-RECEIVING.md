# C#/XAML Dependency Graph — False Findings Report (MTM_Receiving_Application)

Last Updated: 2026-12-07 (re-validated after the extension was rebuilt at 06:16)

Validation of the extension's three features (Dependency, Conventions, Workflow Logic) against
the actual `MTM_Receiving_Application` working tree. Root-cause investigation of the extension
was deliberately not carried out; this report records **where** a claim does not match the code.

- Repository: `C:\Users\johnk\Source\repos\MTM_Receiving_Application`
- Extension: `mtm-local.csharp-xaml-graph-0.8.2`, rebuilt and reinstalled 2026-12-07 06:16
- First run: `1430` files (`1274` `.cs`, `156` `.xaml`), generated `2026-12-07T11:23:26Z`
- Re-run: same file set, generated `2026-12-07T12:19:22Z`
- Scope: this is the Receiving report. `MTM_Waitlist` and `MTM_WIP` produced their own
  false-findings reports, so the `-RECEIVING` suffix keeps the three apart.

## Summary

| Feature | First run | Reported false then | Re-run | False now | Fixed |
| --- | --- | --- | --- | --- | --- |
| Dependency | 210 findings | 200 | 10 findings | **0** | 200 |
| Conventions | 219 violations | 217 | 55 violations | **46** (plus 1 deliberate) | 164 |
| Workflow entry points | 707 | 4 | 743 | **0** | 4 |
| Workflow risk spots | 2 | 2 | 0 | **0** | 2 |
| Workflow trace steps | 3 sampled traces wrong | 2 traces | sampled 133 traces | **58 traces still carry a wrong step** | 1 of 3 sampled traces fully fixed |

All 10 dependency findings that remain were verified in the first run as true, and were
re-checked in this run. The 46 convention rows that remain false are one rule
(`mvvm.thin-codebehind` view mechanics) plus the two documented `PaneDisplayMode` deviations.
The remaining workflow defect is confined to trace steps: duplicate steps and BCL members.

## Dependency

### Fixed in this build

All 200 rows the first report listed are gone. Spot-checked against the re-run payload:

| Former false category | Rows | Now |
| --- | --- | --- |
| `unused-type` on xUnit test classes | 199 | Not reported. `summary.dependency.csharpFiles` still counts 1274 files, but test projects are analysed and excluded from findings. |
| `unused-type` on `RemovePartFromShipmentCommandHandler` | 1 | Not reported. MediatR handlers resolved by `RegisterServicesFromAssembly` are treated as used. |

### Remaining 10 findings — all verified true

| Kind | Target | Location | What the code shows |
| --- | --- | --- | --- |
| `cycle` | `Model_Tool_DunnageBook_Entry` ↔ `Model_Tool_DunnageBook_TypeGroup` | `Module_ShipRec_Tools/Models/Model_Tool_DunnageBook_Entry.cs:10` | `Entry.Group` (`:22`) and `TypeGroup.Entries` (`:24`) type each other. |
| `cycle` | `Model_ReconciliationFinding` ↔ `Model_ReconciliationGroup` ↔ `Model_ReconciliationProofContext` | `Module_Reconciliation/Models/Model_ReconciliationProofContext.cs:10` | `ProofContext.ToGroup()`, `Group.Findings`, `Finding.ProofContext` (`:129`) form the loop. |
| `cycle` | 104 types around `App`, `MainWindow` | `App.xaml.cs:27` | Real tangle; the detail now states 26 declared and 215 low-confidence references instead of claiming all edges are weak. |
| `unused-type` | `Model_Application_Variables` | `Module_Receiving/Models/Model_Application_Variables.cs:9` | One textual hit in the repository: its own declaration. |
| `unused-type` | `Model_AppSettings` | `Module_Core/Models/Systems/Model_AppSettings.cs:6` | One hit. `Service_AppSettings` reads `IConfiguration` directly, never this model. |
| `unused-type` | `Model_InforVisualConnection` | `Module_Core/Models/InforVisual/Model_InforVisualConnection.cs:9` | One hit. |
| `unused-type` | `Model_ReportSummaryRow` | `Module_Core/Models/Reporting/Model_ReportSummaryRow.cs:5` | One hit. |
| `unused-type` | `Enum_LabelType` | `Module_Core/Models/Enums/Enum_LabelType.cs:6` | One hit. |
| `unused-type` | `Enum_LotColor` | `Module_ShipRec_Tools/Enums/Enum_LotColor.cs:7` | One hit outside `docs/` and `specs/`. |
| `unused-member` | `Model_ReportingPreviewModuleCard.GetCommonDateTextValue` | `Module_Reporting/Models/Model_ReportingPreviewModuleCard.cs:827` | One hit: the declaration. |

## Conventions

55 violations remain, across three rules: `mvvm.thin-codebehind` 50, `naming.constant-pascal` 3,
`xaml.pane-display-auto` 2. Each of the 55 was opened at its reported line.

### Fixed in this build (164 of 219 rows)

| Former rule | Rows | Status |
| --- | --- | --- |
| `async.no-async-void` | 16 | Gone. XAML-wired and `+=`-wired handlers and `ContentDialog` overrides are recognised. |
| `naming.async-suffix` | 70 | Gone. MediatR `Handle` and test code are exempt. |
| `naming.acronym-casing` | 18 | Gone. `MySQL` and all-caps interop structs are exempt. |
| `data.no-credentials` | 12 | Gone. Only literal secrets are flagged. |
| `di.centralised-registration` | 1 | Gone. Test projects are skipped. |
| `xaml.spacing-scale` | 6 | Gone. A multiple of 4 (80, 220, 260) passes. |
| `mvvm.thin-codebehind` | 44 of 94 | Gone. Event-handler bodies and guard clauses are no longer counted. |

### `mvvm.thin-codebehind` — 44 of 50 still false

| Field | Value |
| --- | --- |
| Feature | Conventions |
| Rule / Kind | `mvvm.thin-codebehind` |
| Target / Symbol | 44 `.xaml.cs` files (one row each) |
| Location | e.g. `Module_Core/Dialogs/Dialog_FuzzySearchPicker.xaml.cs:62`, `Module_Dunnage/Views/View_Dunnage_EditModeColumnChooserDialog.xaml.cs:137` |
| Extension Claimed | "N statements of logic in the code-behind, first at line L." |
| Actual Codebase | View mechanics: control-tree construction, `FindAncestor`/`FindDescendant` walks, layout measurement, focus and sort state, column-chooser building, dialog constructors. Two of these files also call `IService_DunnageImageStorage` for image preview paths; that is view asset plumbing, not domain logic. |

Sample (each opened at the reported line): `Dialog_FuzzySearchPicker` constructor wiring
(`:62`), `CloseOpenFlyout`/`FindAncestor` (`View_Scanner_Workbench.xaml.cs:109`),
`GetHostFrame` (6 settings hubs), `BuildGroupedColumnOptions` (2 column choosers),
`SelectFirstEditableCell`, `SyncSortIndicator`, `TriggerCurrentTotalReminderAnimation`,
`BuildChangeList`, `FindPartFromElement`.

All 44 rows, as reported in the re-run:

| File:line | Statements | Flagged member (view mechanics) |
| --- | --- | --- |
| `Module_Core/Dialogs/Dialog_FuzzySearchPicker.xaml.cs:62` | 7 | `Dialog_FuzzySearchPicker` |
| `Module_Dunnage/Views/View_Dunnage_EditModeColumnChooserDialog.xaml.cs:137` | 9 | `BuildGroupedColumnOptions` |
| `Module_Dunnage/Views/View_Dunnage_EditModeView.xaml.cs:230` | 2 | `SelectFirstEditableCell` |
| `Module_Dunnage/Views/View_Dunnage_EditPartDialog.xaml.cs:106` | 35 | `View_Dunnage_EditPartDialog` |
| `Module_Dunnage/Views/View_Dunnage_PartSelectionView.xaml.cs:82` | 1 | `FindPartFromElement` |
| `Module_Dunnage/Views/View_Dunnage_QuantityEntryView.xaml.cs:65` | 1 | `SyncNumberOfLoadsText` |
| `Module_Dunnage/Views/View_Dunnage_QuickAddPartDialog.xaml.cs:102` | 34 | `View_Dunnage_QuickAddPartDialog` |
| `Module_Dunnage/Views/View_Dunnage_WorkflowView.xaml.cs:116` | 9 | `ApplyKeyboardShortcuts` |
| `Module_Receiving/Dialogs/Dialog_Receiving_BatchEdit.xaml.cs:41` | 1 | `Dialog_Receiving_BatchEdit` |
| `Module_Receiving/Dialogs/Dialog_Receiving_BatchReport.xaml.cs:50` | 3 | `LoadPreviewAsync` |
| `Module_Receiving/Dialogs/Dialog_Receiving_EditModeColumnChooser.xaml.cs:115` | 9 | `BuildGroupedColumnOptions` |
| `Module_Receiving/Views/View_Receiving_EditMode.xaml.cs:339` | 13 | `FindLoadUnder` |
| `Module_Receiving/Views/View_Receiving_HeatLot.xaml.cs:117` | 1 | `FindDescendant<T>` |
| `Module_Receiving/Views/View_Receiving_PackageType.xaml.cs:108` | 1 | `FindDescendant<T>` |
| `Module_Receiving/Views/View_Receiving_PartSelection.xaml.cs:74` | 2 | `SyncSortIndicator` |
| `Module_Receiving/Views/View_Receiving_WeightQuantity.xaml.cs:134` | 2 | `TriggerCurrentTotalReminderAnimation` |
| `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs:182` | 10 | `View_Receiving_Workflow_LayoutUpdated` |
| `Module_Reprint/Dialogs/Dialog_Reprint_ColumnChooser.xaml.cs:70` | 6 | `BuildColumnOptions` |
| `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs:68` | 2 | `OnReprintCompleted` |
| `Module_Scanner/Views/View_Scanner_ManageItemsDialog.xaml.cs:43` | 3 | `View_Scanner_ManageItemsDialog` |
| `Module_Scanner/Views/View_Scanner_Workbench.xaml.cs:109` | 23 | `CloseOpenFlyout` |
| `Module_Settings.Dunnage/Views/View_Settings_Dunnage_CategoryHub.xaml.cs:28` | 4 | `GetHostFrame` |
| `Module_Settings.Dunnage/Views/View_Settings_Dunnage_WorkflowHub.xaml.cs:23` | 12 | `GetHostFrame` |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_CategoryHub.xaml.cs:28` | 4 | `GetHostFrame` |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_PartFormatting.xaml.cs:36` | 1 | `UpdateRuleEditor` |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_UserPreferences.xaml.cs:40` | 1 | `UpdateRuleEditor` |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_VendorVariables.xaml.cs:50` | 4 | `TriggerVendorSearchAsync` |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_WorkflowHub.xaml.cs:22` | 15 | `GetHostFrame` |
| `Module_Settings.Reporting/Views/View_Settings_Reporting_WorkflowHub.xaml.cs:23` | 8 | `GetHostFrame` |
| `Module_Settings.Volvo/Views/View_Settings_Volvo_WorkflowHub.xaml.cs:23` | 8 | `GetHostFrame` |
| `Module_Shared/Views/Controls/Control_Shared_MathQuantityTextBox.xaml.cs:398` | 9 | `Commit` |
| `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml.cs:254` | 12 | `ValidateAsync` |
| `Module_Shared/Views/View_Shared_NewUserSetupDialog.xaml.cs:92` | 20 | `LoadDepartmentsAsync` |
| `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs:41` | 4 | `LoadPreviewAsync` |
| `Module_ShipRec_Tools/Dialogs/Dialog_LotMarkingRealignConfirm.xaml.cs:85` | 4 | `BuildChangeList` |
| `Module_ShipRec_Tools/Dialogs/Dialog_POLineSpecSearchOptions.xaml.cs:80` | 2 | `Dialog_POLineSpecSearchOptions` |
| `Module_ShipRec_Tools/Views/View_ShipRecTools_Main.xaml.cs:99` | 9 | `UpdateActiveViewStatus` |
| `Module_ShipRec_Tools/Views/View_Tool_LotMarkingFilterDialog.xaml.cs:48` | 2 | `View_Tool_LotMarkingFilterDialog` |
| `Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml.cs:199` | 3 | `ApplyRangeFormatting` |
| `Module_ShipRec_Tools/Views/View_Tool_OutsideServiceHistory.xaml.cs:110` | 1 | `ResetAllColumnSortDirections` |
| `Module_ShipRec_Tools/Views/View_Tool_POLineSpecSearch.xaml.cs:96` | 1 | `ApplyColumnVisibility` |
| `Module_Volvo/Views/View_Volvo_EmailPreviewDialog.xaml.cs:54` | 2 | `LoadPreviewAsync` |
| `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml.cs:236` | 6 | `ShowPartNumberEditDialogAsync` |
| `Module_Volvo/Views/VolvoShipmentEditDialog.xaml.cs:80` | 9 | `ConfigureMode` |

One row is false by the rule's own stated scope: `View_Reprint_ModulePage.xaml.cs:68` is the body
of `OnReprintCompleted`, an event handler subscribed at `:32`, which the re-run elsewhere treats as
an entry point rather than code-behind logic.

### `mvvm.thin-codebehind` — 6 of 50 now genuine

These are not view mechanics. A view holds a data or business service and uses it directly,
skipping the view model:

| Location | Service held by the view | Work done in code-behind |
| --- | --- | --- |
| `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:40` | `IService_MySQL_Receiving` | `LoadSavedEntriesAsync` calls `GetNonPOEntriesAsync` and `GetNonPOPartDefaultAsync` |
| `Module_Dunnage/Views/View_Dunnage_Dialog_NonPOEntry.xaml.cs:45` | `IService_MySQL_Dunnage` | Same shape |
| `Module_Dunnage/Views/View_Dunnage_ChangeTypeDialog.xaml.cs:74` | `IService_MySQL_Dunnage` | `LoadFieldsHydratedAsync` calls `GetCustomFieldChoicesAsync` per field |
| `Module_Receiving/Views/View_Receiving_ManualEntry.xaml.cs:187` | `IService_QualityHoldWarning` | Quality-hold rule check and warning flow |
| `Module_Receiving/Views/View_Receiving_POEntry.xaml.cs:213` | `IService_ReceivingSettings` | `App.GetService<IService_ReceivingSettings>()` with an obsolete-warning suppression and a bare `catch` |
| `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml.cs:41` | `IService_UserPrivileges` | `InitializeAccessAsync` performs the permission decision |

### `naming.constant-pascal` — 2 true, 1 deliberate

| Location | Constant | Verdict |
| --- | --- | --- |
| `Module_Dunnage/ViewModels/ViewModel_Dunnage_EditModeViewModel.cs:68` | `PAGE_SIZE` | True. `.editorconfig` requires PascalCase constants (warning severity). |
| `Module_Shared/Views/View_Shared_IconSelectorWindow.xaml.cs:22` | `ICONS_PER_PAGE` | True. Same rule. |
| `Module_Dunnage/Views/View_Dunnage_Window_ImageCrop.xaml.cs:30` | `GWLP_HWNDPARENT` | Deliberate. It is the Win32 `GetWindowLongPtr` index name and must match the Windows header. |

### `xaml.pane-display-auto` — 2 still false (documented deviations)

| Field | Value |
| --- | --- |
| Feature | Conventions |
| Rule / Kind | `xaml.pane-display-auto` |
| Location | `MainWindow.xaml:218`, `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml:43` |
| Extension Claimed | "`PaneDisplayMode="Left"` pins the pane; the mode is `Auto`." |
| Actual Codebase | The attribute is `Left`, so the observation is correct, but both are recorded accepted deviations: the shell pane carries the mode chips (`Auto` collapses it to a top strip on a narrow window), and the settings window mirrors it so navigation does not shift. |

## Workflow Logic

### Fixed in this build

- Entry points: 743 distinct ids, `totalMatches` 743, `truncated` false. The 4 false `Command`
  entries from `Command="{x:Bind ShellActionBar.X.Command}"` are gone; no entry has the method
  `Command`. Composition is 449 UI events, 286 commands, 8 lifecycle, with evidence
  `xaml-handler` 328, `xaml-command` 286, `code-subscription` 121, `app-constructor` 4,
  `lifecycle-override` 4.
- Code-registered handlers are now entry points (`sessionManager.SessionTimedOut += OnSessionTimedOut`
  at `App.xaml.cs:194`, `ContentFrame.NavigationFailed += …` at `MainWindow.xaml.cs:141`) — sampled
  and confirmed against the wiring lines.
- Risk spots: 0, and `--risks` and `--validate-all` now agree (both empty). The two
  `workflow.swallowed-catch` spots in `Service_AuthenticationCredentialProtection.cs:242-243` are
  gone.
- `NavView_Loaded` trace: 2 steps (`UpdateSettingsToggleText`, `UpdateSettingsBackButtonState`);
  the two expression fragments are gone.
- `NavView_SelectionChanged` trace: step count 1 → 300 (truncated, which is reported). The body is
  read from the `MainWindow.Search.cs` partial.
- `UserLogOutMenuItem_Click` trace: `nameof`, `Thickness`, `SolidColorBrush`, `FromArgb` and
  `ThrowIfNull` steps are gone.

### Remaining trace defects (2 classes)

| Field | Value |
| --- | --- |
| Feature | Workflow Logic |
| Rule / Kind | `--sequence` steps |
| Target / Symbol | Sampled 133 sequences (all 121 `code-subscription` entries plus the first 12 UI events) |
| Location | e.g. `MainWindow.xaml.cs:702`, `App.xaml.cs:371`, `MainWindow.xaml.cs:936` |
| Extension Claimed | Each step is one call in the traced flow. |
| Actual Codebase | Two defects, both sampled and confirmed against source. |

1. **One call site emitted several times.** `App.GetService<T>()` produces
   `InvalidOperationException` at `App.xaml.cs:371` and `GetService` at `:374` three times each in
   many traces. `ViewModel_Shared_MainWindow.LogOutAndPromptForLoginAsync` (one call at `:81`)
   appears three times, as does `HandleErrorAsync` (one call at `:97`). `NavView_SelectionChanged`
   repeats `Border` / `BuildLabelButtonContextFlyout` / the click lambda at
   `MainWindow.xaml.cs:702-730` seven times each (one per configured label button).
2. **BCL members listed as workflow steps.** `ToString` (`MainWindow.xaml.cs:936`, from
   `item.Tag?.ToString()`), `Clear`, `OrderBy`, `Where`, `TryParse`, `ToList`. One trace
   (`NavView_SelectionChanged`) carries 54 such steps.

Rate: **58 of the 133 sampled sequences (43.6%)** contain at least one duplicated step group or at
least one BCL member presented as a step.

## Profile additions

The remaining false rows that are deliberate rather than defects can now be recorded in
`csharp-xaml-graph.profile.json` through `findings.exemptions` (the key set the profile format
names). That is the only addition proposed; it covers the two `PaneDisplayMode` deviations, the
Win32 constant name, and the 44 `mvvm.thin-codebehind` view-mechanics rows. The 6 genuine
`mvvm.thin-codebehind` rows and the 2 genuine constants are deliberately left unexempted.
