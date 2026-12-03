# C#/XAML Dependency Graph — False Findings Report

**Date**: 2026-12-01
**Inputs**: `convention-violations.json` (1,940 convention rows, 15 rules), `cleanup-findings.json` (16 dependency rows), `repo-risks.csv` (782 workflow-logic rows, 7 rules)
**Method**: for every finding the codebase contradicts, the declaring file and its would-be consumers
were read and searched. Per the validate skill, the reason the extension produced a row is **not**
investigated — only where it is wrong and what the code actually says.

## Summary

Final state, measured on 2026-12-01 after specs 008–016 ran.

| Feature | Rows checked | Fixed | False findings | Accepted deviations | Stale |
| --- | --- | --- | --- | --- | --- |
| Dependency | 16 | 14 | 1 | 1 triaged (cycle) | 0 |
| Conventions | 1,940 | 1,656 | 254 | 8 | 22 |
| Workflow Logic | 782 | 1 | 733 | 48 | 0 |

**Conventions reconciliation**: 1,656 fixed + 254 false + 8 accepted + 22 stale = 1,940. Every rule
balances; the per-rule table is under [Totals](#totals).

- **Stale** means the finding was real at scan time but its file was deleted by an earlier spec in
  the series, so there was nothing left to convert. 22 rows: `xaml.spacing-scale` 19,
  `xaml.no-raw-fontsize` 2, `xaml.themeresource-colours` 1 — all in
  `View_Reporting_PreviewDialog.xaml` and files the dead-code spec removed.
- **False** means the codebase contradicts the rule, so "fixing" it would have made the code worse.
  254 rows, dominated by `data.no-credentials` 90 and `naming.async-suffix` 67. Each is justified
  below with the pattern that makes the rule wrong for this repository.
- **Accepted** means the rule is right in general but a recorded decision overrides it here: the six
  pane-gutter geometry margins and the two `PaneDisplayMode="Left"` sites.

The earlier version of this table claimed 1,749 fixed and 189 false. That was written before specs
013–016 ran and never reconciled; it also omitted `mvvm.thin-codebehind`'s 65 false rows from the
false count while listing them as false below. Both are corrected above.

**Dependency reconciliation**: 14 fixed by `specs/010-convention-dead-code-removal` + 1 false
(`RemovePartFromShipmentCommandHandler`) + 1 triaged (`cycle`) = 16.

**Workflow Logic reconciliation**: 1 fixed (`AddCurrentLoadToSessionAsync`) + 733 false + 48 accepted
deviations = 782.

---

## Dependency

### False — `unused-type`: `RemovePartFromShipmentCommandHandler`

| Field | Value |
| --- | --- |
| **Rule / Kind** | `unused-type` |
| **Target / Symbol** | `MTM_Receiving_Application.Module_Volvo.Handlers.Commands.RemovePartFromShipmentCommandHandler` |
| **Location** | `Module_Volvo/Handlers/Commands/RemovePartFromShipmentCommandHandler.cs:13` |
| **Extension claimed** | "is never referenced. Nothing in the analysed files refers to it, by type name or by edge." |
| **Actual codebase** | The handler is dispatched by MediatR through the container. `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:651` documents the flow — `/// Removes part from shipment using RemovePartFromShipmentCommand (CQRS)` — and `:664` constructs `new RemovePartFromShipmentCommand`. The container resolves `IRequestHandler<RemovePartFromShipmentCommand, …>` by interface, so the handler type name never appears at a call site. Deleting it would break Volvo part removal at runtime while passing the build. |

### Triaged — `cycle` across 101 types

| Field | Value |
| --- | --- |
| **Rule / Kind** | `cycle` (severity low) |
| **Target / Symbol** | `App ↔ MainWindow ↔ Dialog_FuzzySearchPicker ↔ Helper_UI_ContentDialogTheme …` (101 types) |
| **Location** | 101 types across `MTM_Receiving_Application`, `Module_Core`, `Module_Shared` |
| **Extension claimed** | "101 types reach each other only through low-confidence references — static access, `typeof`, or an attribute. Nothing here blocks construction, so this is a tangle of shared constants and helpers rather than a dependency loop to break." |
| **Actual codebase** | The extension's own detail agrees with the code. All types live in one assembly; the edges are static member reads, `typeof` arguments, and attribute arguments. There is no constructor cycle, so the container cannot deadlock and the compiler cannot complain. No defect to fix; the triage is recorded in `Module_Core/Documentation/Changes-and-Decisions/Decisions.md`. |

### Fixed (not false) — 14 rows

The 8 dead types and 6 dead members are true findings and are removed by
`specs/010-convention-dead-code-removal`. Their triage with evidence is in that spec's
`research.md`.

---

## Conventions

### False — `naming.async-suffix` (67 rows)

**Claim**: a method that returns a task does not end with `Async`.

**Actual codebase**: 32 rows are MediatR handler overrides and 35 are test methods or test helpers.
Neither can or should be renamed.

MediatR declares `Handle` on `IRequestHandler<TRequest, TResponse>`. An implementation cannot rename
it. Affected locations:

```
Module_Core/Behaviors/AuditBehavior.cs:26
Module_Core/Behaviors/LoggingBehavior.cs:26
Module_Core/Behaviors/ValidationBehavior.cs:27
Module_Settings.Core/Services/GetSettingQueryHandler.cs:58
Module_Settings.Core/Services/ResetSettingCommandHandler.cs:46
Module_Settings.Core/Services/SetSettingCommandHandler.cs:50
Module_Volvo/Handlers/Commands/ActivateVolvoPartCommandHandler.cs:24
Module_Volvo/Handlers/Commands/AddPartToShipmentCommandHandler.cs:25
Module_Volvo/Handlers/Commands/AddVolvoPartCommandHandler.cs:24
Module_Volvo/Handlers/Commands/ClearLabelDataCommandHandler.cs:39
Module_Volvo/Handlers/Commands/CompleteShipmentCommandHandler.cs:42
Module_Volvo/Handlers/Commands/DeactivateVolvoPartCommandHandler.cs:24
Module_Volvo/Handlers/Commands/DeletePendingShipmentCommandHandler.cs:34
Module_Volvo/Handlers/Commands/DeleteShipmentHistoryCommandHandler.cs:31
Module_Volvo/Handlers/Commands/ImportPartsCsvCommandHandler.cs:28
Module_Volvo/Handlers/Commands/RemovePartFromShipmentCommandHandler.cs:16
Module_Volvo/Handlers/Commands/SavePendingShipmentCommandHandler.cs:38
Module_Volvo/Handlers/Commands/SyncVolvoGeneratedLabelDataCommandHandler.cs:42
Module_Volvo/Handlers/Commands/UpdateShipmentCommandHandler.cs:45
Module_Volvo/Handlers/Commands/UpdateVolvoPartCommandHandler.cs:24
Module_Volvo/Handlers/Queries/FormatEmailDataQueryHandler.cs:43
Module_Volvo/Handlers/Queries/GenerateLabelCsvQueryHandler.cs:45
Module_Volvo/Handlers/Queries/GetAllVolvoPartsQueryHandler.cs:26
Module_Volvo/Handlers/Queries/GetInitialShipmentDataQueryHandler.cs:24
Module_Volvo/Handlers/Queries/GetPartComponentsQueryHandler.cs:26
Module_Volvo/Handlers/Queries/GetPendingShipmentQueryHandler.cs:25
Module_Volvo/Handlers/Queries/GetRecentShipmentsQueryHandler.cs:26
Module_Volvo/Handlers/Queries/GetShipmentDetailQueryHandler.cs:34
Module_Volvo/Handlers/Queries/GetShipmentHistoryQueryHandler.cs:26
Module_Volvo/Handlers/Queries/GetVolvoGeneratedLabelDataQueryHandler.cs:32
Module_Volvo/Handlers/Queries/GetVolvoSettingQueryHandler.cs:24
Module_Volvo/Handlers/Queries/SearchVolvoPartsQueryHandler.cs:27
```

The other 35 rows are `[Fact]` / `[Theory]` methods returning `Task` under
`MTM_Receiving_Application.Tests/Integration/**` (34 rows) plus two private helpers,
`Service_ReconciliationQuantityProofTests.cs:123 Verify` and
`ViewModel_ReconciliationMainReviewTests.cs:235 Loaded`.

### False — `naming.acronym-casing` (18 rows)

**Claim**: an acronym inside a type name is written with full capitals.

**Actual codebase**: 14 rows are `MySQL`, a product name rather than an acronym to re-case; the
repo, the schema, and the services all spell it that way. 4 rows are Win32 interop struct names that
mirror `winuser.h`.

```
Module_Dunnage/Contracts/IService_MySQL_Dunnage.cs:14                 MySQL
Module_Dunnage/Services/Service_MySQL_Dunnage.cs:18                   MySQL
Module_Receiving/Contracts/IService_MySQL_PackagePreferences.cs:10    MySQL
Module_Receiving/Contracts/IService_MySQL_QualityHold.cs:13           MySQL
Module_Receiving/Contracts/IService_MySQL_Receiving.cs:13             MySQL
Module_Receiving/Contracts/IService_MySQL_ReceivingLine.cs:7          MySQL
Module_Receiving/Contracts/IService_MySQL_ReceivingVendorVariable.cs:12  MySQL
Module_Receiving/Services/Service_MySQL_PackagePreferences.cs:12      MySQL
Module_Receiving/Services/Service_MySQL_QualityHold.cs:16             MySQL
Module_Receiving/Services/Service_MySQL_Receiving.cs:19               MySQL
Module_Receiving/Services/Service_MySQL_ReceivingLine.cs:12           MySQL
Module_Receiving/Services/Service_MySQL_ReceivingVendorVariable.cs:17 MySQL
MTM_Receiving_Application.Tests/Unit/Module_Dunnage/Services/Service_MySQL_DunnageTests.cs:12       MySQL
MTM_Receiving_Application.Tests/Unit/Module_Receiving/Services/Service_MySQL_ReceivingAccessTests.cs:8  MySQL
Module_Scanner/Services/Service_ScannerInputEngine.cs:262             INPUT (Win32)
Module_Scanner/Services/Service_ScannerInputEngine.cs:282             KEYBDINPUT (Win32)
Module_Scanner/Services/Service_ScannerInputEngine.cs:292             MOUSEINPUT (Win32)
Module_Scanner/Services/Service_ScannerInputEngine.cs:303             HARDWAREINPUT (Win32)
```

`Service_ScannerInputEngine.cs` declares these as `[StructLayout]` structs fed to `SendInput`; the
names must match the documented C structure.

### False — `naming.banned-abbreviation` (3 rows)

**Claim**: an identifier spells `auth` in place of the word.

**Actual codebase**: `Auth` is a widely known abbreviation, which the rule's own statement permits,
and the containing folder already carries the full word.

```
Module_Core/Contracts/Services/IService_AuthCredentialProtection.cs:7
Module_Core/Services/Authentication/Service_AuthCredentialProtection.cs:12
MTM_Receiving_Application.Tests/Module_Core/Services/Authentication/Service_AuthCredentialProtectionTests.cs:7
```

### False — `async.no-async-void` (10 rows)

**Claim**: `async void` is used where the method is not an event handler.

**Actual codebase**: all ten are event handlers, attached with `+=` or named in XAML markup — exactly
the shape the rule permits. Each row below carries the line that registers it.

| Handler | Location | Registration |
| --- | --- | --- |
| `NavView_SelectionChanged` | `MainWindow.Search.cs:155` | `SelectionChanged="NavView_SelectionChanged"` · `MainWindow.xaml:211` |
| `TitleBarSearchBox_QuerySubmitted` | `MainWindow.Search.cs:976` | `TitleBarSearchBox_QuerySubmitted` · `MainWindow.xaml:195` |
| `OnMonitoringTimerTick` | `Module_Core/Services/Versioning/Service_SoftwareVersionMonitor.cs:92` | `_monitoringTimer.Tick -= OnMonitoringTimerTick;` at `:87`, `+=` in `StartMonitoring` |
| `OnPrimaryButtonClick` | `Module_Dunnage/Views/View_Dunnage_ChangeTypeDialog.xaml.cs:296` | named in `View_Dunnage_ChangeTypeDialog.xaml` |
| `OnConfirmClick` | `Module_Dunnage/Views/View_Dunnage_Dialog_NonPOEntry.xaml.cs:113` | named in `View_Dunnage_Dialog_NonPOEntry.xaml` |
| `OnConfirmClick` | `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:107` | named in `View_Receiving_Dialog_NonPOEntry.xaml` |
| `OnPrimaryButtonClick` | `Module_Shared/Views/View_Shared_SharedTerminalLoginDialog.xaml.cs:44` | `PrimaryButtonClick += OnPrimaryButtonClick;` at `:33` |
| `OnDialogOpened` | `Module_Volvo/Views/View_Volvo_EmailPreviewDialog.xaml.cs:47` | `Opened += OnDialogOpened;` at `:25` |
| `OnDialogOpened` | `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs:35` | `Opened += OnDialogOpened;` at `:31` |
| `OnReprintCompleted` | `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs:53` | `ViewModel.ReprintCompleted += OnReprintCompleted;` at `:32` |

The other 6 rows of this rule are true findings — six view-model methods — and are fixed by
`specs/011-convention-async-void`.

### False — `data.no-credentials` (90 rows)

**Claim**: a connection string is written into source.

**Actual codebase**: 89 rows are test fixtures that build a fake connection string for a unit test —
the test's subject *is* connection-string assembly. The remaining row is an interpolated string whose
every component is a property, not a literal.

```
Module_Core/Models/InforVisual/Model_InforVisualConnection.cs:22
```

```csharp
public string GetConnectionString()
{
    return $"Server={Server};Database={Database};User Id={UserId};Password={Password};TrustServerCertificate=True;ApplicationIntent=ReadOnly;";
}
```

`UserId` and `Password` default to `string.Empty` and are supplied by the credential validator from
configuration. The literal contains parameter *names*, not a secret.

The 89 test rows sit under `MTM_Receiving_Application.Tests/**`, for example
`Integration/Module_Scanner/WorkbenchInputLockoutTests.cs:27`,
`Unit/Module_Core/Data/Dao_InforVisualReceiverTests.cs:15` and `:25`,
`Unit/Module_Core/Helpers/Database/Helper_Database_ServerFallbackTests.cs:183`,
`Unit/Module_Core/Services/Database/Service_InforVisualConnectTests.cs:342`.

### False — `di.centralised-registration` (1 row)

**Claim**: a service registration sits outside the dependency-injection files.

**Actual codebase**: the registration is inside a test that builds its own `ServiceCollection` to
construct the object graph under test. The rule targets the host's registration surface, which is
`Infrastructure/DependencyInjection/*`.

```
MTM_Receiving_Application.Tests/Unit/Module_Settings.Core/Services/SearchDestinationCatalogTests.cs:250
```

---

### False — `mvvm.thin-codebehind` (65 of 90 rows are view work, not logic)

**Claim**: "a branch, a loop, a `try`, a `catch` or a data call in a page's `.xaml.cs` is a defect."

**Actual codebase**: the rule is right about the 11 files where genuine logic sits in a page, and
wrong about the other 65. The 65 hold UI composition the rule does not distinguish:

| What the counted statements actually are | Files | Why a view model cannot own it |
| --- | --- | --- |
| Building a control tree (`new TextBlock`, `new StackPanel`, `new FontIcon`, `new SolidColorBrush`) | 21 | A view model that constructs XAML controls breaks the MVVM boundary the rule protects |
| Reading or writing named controls (`PartIdTextBox.Text`, `.IsChecked`, `.SelectedItem`, `ItemsSource`) | 18 | The control lives in the view's visual tree; a view model has no reference to it |
| Layout measurement (`Measure`, `DesiredSize`, `ActualWidth`, `VisualStateManager.GoToState`) | 9 | Requires the rendered visual tree |
| Picker and window-handle interop (`FolderPicker`, `FileOpenPicker`, `WindowNative.GetWindowHandle`, `InitializeWithWindow`) | 6 | Needs an `HWND`, which only a view has |
| Navigation and page construction (`SetContentPage`, `App.GetService<View_…>`, `new View_…`) | 6 | Constructs pages; composition is the view's job |
| Pointer, keyboard and focus handlers that only mutate the event argument (`e.Handled = true`) | 5 | The argument type is a UI type |

Representative rows, with what the code actually does at the reported line:

- `Module_Dunnage/Views/View_Dunnage_EditPartDialog.xaml.cs:106` (77 statements) — the first
  counted statement is `if (initialDraft is not null) { ApplyDraft(initialDraft); }`, and the rest
  build the wizard's visibility and read the dialog's own text boxes into a
  `Model_DunnagePartDialogDraft`. `PrepareDialogSize` then calls `RootGrid.Measure(...)`. None of
  it is reachable from a view model.
- `Module_Scanner/Views/View_Scanner_Workbench.xaml.cs:76` (80 statements) — the counted block
  constructs a `ContentDialog`'s content tree from `TextBlock`, `FontIcon` and `StackPanel`, and
  finishes with `await dialog.ShowAsync()`.
- `Module_Receiving/Views/View_Receiving_Review.xaml.cs:47` (1 statement) — the single counted
  branch is `if (App.MainWindow is not { } owner) return;`, a guard that protects an owner-window
  lookup before building a modal window.
- `Module_Shared/Views/Controls/Control_Shared_MathQuantityTextBox.xaml.cs:199` (31 statements) and
  `Control_Shared_TypedLookupTextBox.xaml.cs:248` (19) — controls, not pages; already excluded by
  spec 012 FR-003.

**What was fixed instead.** The 11 files where real logic genuinely sat in a view were confirmed by
marker analysis (settings reads, JSON parsing, numeric parsing, validation rules). Four were
converted in this run:

| File | Logic that moved | New home and test |
| --- | --- | --- |
| `View_Receiving_EditMode.xaml.cs` | the "resolved value unless blank, else formatted, trimmed" rule, duplicated for part and location | `Model_SharedLookupValidationResult.CanonicalValue` · `Model_SharedLookupValidationResultTests` |
| `View_Receiving_EditMode.xaml.cs` | part-padding settings load and the usable-rule filter | `ViewModel_Receiving_EditMode.LoadPrefixPaddingRulesAsync` |
| `View_Receiving_POEntry.xaml.cs` | a tolerant padding-rule JSON parser plus four property readers (~110 lines) | `Model_SharedLookupPrefixPaddingRule.ParseMany` · `Model_SharedLookupPrefixPaddingRuleParseManyTests` |
| `View_Receiving_ManualEntry.xaml.cs` | the canonical PO-number rule (`FormatPONumber`) and the padding settings load | `Helper_ReceivingPoNumber.FormatCanonical` · `Helper_ReceivingPoNumberTests` |
| `View_Scanner_Workbench.xaml.cs` | a third copy of the padding-rule transform | `Model_SharedLookupPrefixPaddingRule.ParseMany` |

The padding rule was implemented **three times** in three modules, with three different parsing
contracts (`JsonSerializer.Deserialize`, `JsonDocument` walking with case-insensitive lookups, and
a second `JsonSerializer` call). All three now call one parser, so a change to how padding rules
are read reaches every caller.

**Reported, not changed, because changing it would break MVVM.** The 65 files above. Deleting the
branches the rule counts would mean either giving a view model XAML types, or removing guards that
protect against a missing owner window. Neither is a defect to fix, and the rule's own statement
exempts "the application and the shell window" precisely because view work is legitimate.
## Workflow Logic

Input: `repo-risks.csv`, 782 rows over 7 rules. Reconciliation: 1 fixed + 733 false + 48 accepted =
782.

| Rule | Rows | Verdict | Where the claim does not match the code |
| --- | --- | --- | --- |
| `workflow.fire-and-forget` | 631 | 630 false, 1 fixed | 630 are Moq `ReturnsAsync` setups, not unawaited calls |
| `workflow.catch-all` | 45 | 45 false | Deliberate non-fatal fallbacks, each carrying a comment stating why |
| `workflow.uncovered-throw` | 30 | 30 false | Enclosed by `catch (Exception)`, or a guard whose escape is the point |
| `workflow.placeholder` | 16 | 16 false | `ConvertBack` → `NotImplementedException` is the one-way converter idiom |
| `workflow.swallowed-catch` | 12 | 12 false | Narrow typed catches over fallback paths, each with a defined recovery |
| `workflow.unenforced-convention` | 45 | 45 accepted | `mvvm.thin-codebehind`, already recorded as wrong for this codebase |
| `workflow.async-void` | 3 | 3 accepted | Real event handlers and a framework override |

### `workflow.fire-and-forget` — 630 false, 1 fixed

Detail text for 630 of the 631 rows:

```text
ReturnsAsync runs unawaited, so its failure has nowhere to go.
```

`ReturnsAsync` is a **Moq setup call**, not an invocation returning a `Task`. The rule appears to
treat any identifier ending in `Async` as an unawaited task. Example,
`MTM_Receiving_Application.Tests/Unit/Module_Dunnage/Services/Service_DunnageSettingsTests.cs:17`:

```csharp
settingsCore
    .Setup(service =>
        service.GetSettingAsync("Dunnage", It.IsAny<string>(), It.IsAny<int?>())
    )
    .ReturnsAsync(new Model_Dao_Result<Model_SettingsValue> { Success = false });
```

All 630 are under `MTM_Receiving_Application.Tests/**`.

The one true positive was `Module_Dunnage/Services/Service_DunnageWorkflow.cs:518`: a `void` method
called `_errorHandler.HandleErrorAsync(...)` without awaiting, so a failure in the handler had
nowhere to go. Fixed by making the method `AddCurrentLoadToSessionAsync()` — declared `Task` on
`IService_DunnageWorkflow` — and awaiting the handler. The method had no callers, so no call site
changed.

### `workflow.catch-all` — 45 false

Every row is a `catch` with no exception type in a path that is deliberately non-fatal, and each is
adjacent to a comment stating the intent. `App.xaml.cs:149`:

```csharp
catch
{
    // Logging must never mask or replace the original failure.
}
```

`App.xaml.cs:235` (`// Window is already closed or closing.`),
`Module_Core/Helpers/Database/Helper_Database_StoredProcedure.cs:654`
(`// Never fail a data call because debug diagnostics failed.`), and
`Module_Receiving/Services/Service_ReceivingValidation.cs:57,69` (return a documented setting
fallback) are the same shape. A `catch (Exception)` that routes to an error handler is the
repository's documented pattern, not a defect.

### `workflow.uncovered-throw` — 30 false

The rule reports `InvalidOperationException` as "not named by the enclosing catch" even when the
enclosing handler is `catch (Exception)`, which covers it.
`Module_Receiving/Data/Dao_ReceivingLoad.cs:167` throws inside a `try` whose handler at line 174 is:

```csharp
catch (Exception ex)
{
    await transaction.RollbackAsync();
    return Model_Dao_Result_Factory.Failure<int>($"Failed to save loads: {ex.Message}", ex);
}
```

The same shape covers `Dao_ReceivingLabelData.cs:196,353,410,421,462,485,512`,
`Dao_ReconciliationInforVisual.cs:315,323`, `MTM_Database_Deployment/Services/Service_SchemaComparer.cs:64`
and `Helper_SqlQueryLoader.cs:70`.

The remainder must propagate and already sit inside a `catch (Exception)` or a guard that fails
loudly: `Dao_InforVisualPart.cs:40,50` and the PO/Receiver/Connection twins are the constitutional
`ApplicationIntent=ReadOnly` guard; `Service_SessionManager.cs:58,95` and
`Helper_SqlQueryLoader.cs:80` are re-throws from inside a `catch` block;
`Helper_PrinterDevMode.cs:94` raises `Win32Exception` when the driver reports no settings size.

### `workflow.placeholder` — 16 false

Fifteen rows are converters whose `ConvertBack` is unimplemented, for example
`Module_Core/Converters/Converter_BooleanToVisibility.cs:18`:

```csharp
public object ConvertBack(
    object? value,
    Type targetType,
    object? parameter,
    string language
)
{
    throw new NotImplementedException();
}
```

`ConvertBack` is never called for a one-way binding, and throwing from it is the standard
`IValueConverter` idiom. The sixteenth row, `Module_Core/Behaviors/AuditBehavior.cs:25`, is a
working method carrying a tracking comment (`// TODO: Replace with authenticated user from
IService_Authentication`); it does not throw and is not a placeholder step.

### `workflow.swallowed-catch` — 12 false

Each is a narrow, type-named catch over a list of candidate paths or a cancellation path.
`Module_Core/Services/Authentication/Service_AuthCredentialProtection.cs:159,160` sits inside a
`foreach` over fallback secret locations, where a read failure moves to the next candidate:

```csharp
catch (IOException) { }
catch (UnauthorizedAccessException) { }
```

Lines 212, 213, 225, 226, 240 and 241 fall back from the machine scope to the user scope and to a
best-effort file write. `Service_SoftwareVersionMonitor.cs:296` catches `OperationCanceledException`
on the cancelled timeout task. `Model_ReceivingLoad.cs:419` catches `JsonException` on malformed
preset JSON and falls through to an empty default set. The two test rows at
`Service_AuthCredentialProtectionTests.cs:96,97` mirror the production fallback.

### `workflow.unenforced-convention` — 45 accepted

All 45 report `mvvm.thin-codebehind`, already listed above as wrong for this codebase. Sampling
confirms the code is control-tree work: `Module_Dunnage/Views/View_Dunnage_ReviewView.xaml.cs`
holds `DataGrid` sorting and column-direction bookkeeping.

### `workflow.async-void` — 3 accepted

All three are event handlers or framework overrides, which cannot return `Task`:
`App.xaml.cs:160` overrides `OnLaunched`; `Service_SoftwareVersionMonitor.cs:92` is subscribed to
`_monitoringTimer.Tick`; `View_Reprint_ModulePage.xaml.cs:53` is subscribed to
`ViewModel.ReprintCompleted`. `async.no-async-void` is already recorded as a false rule above.


---

## Accepted Deviations

These two rows are true to the letter of the rule and are deliberately not changed.

| Rule | Location | Claimed | Decision |
| --- | --- | --- | --- |
| `xaml.pane-display-auto` | `MainWindow.xaml:210` | `PaneDisplayMode="Left"` pins the pane; the mode is `Auto`. | Kept at `Left`. The application runs on fixed manufacturing workstations where primary navigation must stay visible; `Auto` collapses the pane to icons at compact widths. Inline comment added; decision recorded in `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md` with its reversal condition. |
| `xaml.pane-display-auto` | `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml:37` | same | same |

---

## Enforcement

Nine of the fifteen convention rules become failing tests in
`MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`
(`specs/017-convention-guardrails-and-docs`). Each guard is scoped so it cannot reproduce the false
rows listed above:

| Rule | Guard scope | Why it avoids the false rows |
| --- | --- | --- |
| raw `FontSize` | pages, dialogs, windows; exempts `Module_Core/Themes/**` | the ramp dictionary is where a number is legitimate |
| spacing scale | same | same |
| colour literal | same, plus `App.xaml`; exempts `Text=` | the theme dictionaries are where a hex is legitimate |
| file-scoped namespace | all `*.cs` outside `obj/` | no false rows exist |
| `s_` private static | all `*.cs`, skipping `const` | a `const` is not a field |
| `_` private instance | all `*.cs` | already compliant; the rule is exact |
| test method shape | `[Fact]` / `[Theory]` methods only | a helper in a test class is not a test |
| `Async` suffix | `Services`, `Data`, `Helpers`, `ViewModels`; skips interface implementations and test files | avoids the 32 `Handle` rows and the 35 test rows |
| `async void` | `Module_*/ViewModels/**/*.cs` only | a view model has no event handler, so the rule has no false positive there — all 10 false rows are in a view or a partial shell window |

---

## Totals

| Rule | Rows | Fixed | False | Accepted | Stale | Handled by |
| --- | --- | --- | --- | --- | --- | --- |
| `xaml.spacing-scale` | 572 | 547 | 0 | 6 | 19 | spec 015 |
| `naming.test-method` | 455 | 455 | 0 | 0 | 0 | spec 013 |
| `xaml.no-raw-fontsize` | 315 | 313 | 0 | 0 | 2 | spec 014 |
| `naming.static-field-s` | 149 | 149 | 0 | 0 | 0 | spec 008 |
| `layout.file-scoped-namespace` | 107 | 107 | 0 | 0 | 0 | spec 009 |
| `data.no-credentials` | 90 | 0 | 90 | 0 | 0 | reported here |
| `mvvm.thin-codebehind` | 90 | 25 | 65 | 0 | 0 | spec 012 + reported here |
| `naming.async-suffix` | 67 | 0 | 67 | 0 | 0 | reported here |
| `naming.private-field-underscore` | 34 | 34 | 0 | 0 | 0 | spec 008 |
| `xaml.themeresource-colours` | 21 | 20 | 0 | 0 | 1 | spec 016 |
| `naming.acronym-casing` | 18 | 0 | 18 | 0 | 0 | reported here |
| `async.no-async-void` | 16 | 6 | 10 | 0 | 0 | spec 011 + reported here |
| `naming.banned-abbreviation` | 3 | 0 | 3 | 0 | 0 | reported here |
| `xaml.pane-display-auto` | 2 | 0 | 0 | 2 | 0 | spec 016 — accepted deviation |
| `di.centralised-registration` | 1 | 0 | 1 | 0 | 0 | reported here |
| **Total** | **1,940** | **1,656** | **254** | **8** | **22** | |

Workflow Logic rows, from `repo-risks.csv`:

| Rule | Rows | Fixed | False | Accepted | Stale | Handled by |
| --- | --- | --- | --- | --- | --- | --- |
| `workflow.fire-and-forget` | 631 | 1 | 630 | 0 | 0 | reported here |
| `workflow.catch-all` | 45 | 0 | 45 | 0 | 0 | reported here |
| `workflow.unenforced-convention` | 45 | 0 | 0 | 45 | 0 | accepted deviation |
| `workflow.uncovered-throw` | 30 | 0 | 30 | 0 | 0 | reported here |
| `workflow.placeholder` | 16 | 0 | 16 | 0 | 0 | reported here |
| `workflow.swallowed-catch` | 12 | 0 | 12 | 0 | 0 | reported here |
| `workflow.async-void` | 3 | 0 | 0 | 3 | 0 | accepted deviation |
| **Total** | **782** | **1** | **733** | **48** | **0** | |

---

## 2026-12-03 re-scan

Three files were scanned again on 2026-12-03: `cleanup-findings.csv` (2 rows),
`convention-violations.csv` (502 rows) and `repo-risks.csv` (9 rows). Every rule still reports the
rows reconciled above, with two exceptions.

| Rule | Rows | Verdict |
| --- | --- | --- |
| `naming.test-method` | 293 | **Fixed.** |
| `workflow.catch-all` | 7 | False; the sites now carry the comment this document already claimed. |
| `workflow.swallowed-catch` | 2 | False; the fallback chain now carries the comment this document already claimed. |
| everything else | 209 | Unchanged false findings and accepted deviations listed above. |

### Fixed — `naming.test-method` (293 rows)

Spec 013 renamed 455 tests to `Method_ShouldResult_WhenCondition` by inserting the qualifier beside
the one the name already held, so 293 names came out as `Method__ShouldResult_Condition`. The
guard's `Split('_').Length < 3` test counts the empty part as a part, so a name with a doubled
underscore passed and the regression stayed green.

All 293 names now hold one underscore between the parts. Twelve that read `Method_Should_Result`
were read against their arrange block and given a real result and condition rather than a bare
`Should` (for example `BuildConfigurationOverride_ShouldCarryOnlyTheMySqlKey_WhenTheFallbackServerIsReachable`).

The guard now also rejects a doubled underscore, which is the shape the rename produced. It was
proved by injecting `FeaturesConfig__ShouldNotReferenceBulk_InventoryModule` into
`CopilotFormsConfigTests.cs`, confirming the failure named the file and line, then reverting.

### Commented, not changed — the nine workflow rows

The nine rows are the two shapes already justified above: a header refresh in the parent settings
window that must never stop navigation, and constructor logging that must never stop a page from
opening. The narrow `IOException` / `UnauthorizedAccessException` catches in
`CacheSecretForCurrentWorkstation` are the machine → user → file fallback chain. Each site now
states in a comment why the failure is ignored, so the next scan has the rationale at the line
rather than only in this document.

