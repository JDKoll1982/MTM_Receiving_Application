# Feature Specification: Convention Cleanup 4 — `async void` in View Models

**Spec series**: 4 of 10 in the `convention-violations.json` remediation run
**Source findings**: `async.no-async-void` (16 violations; **6 true, 10 false**)
**Run order**: after [010-dead-code-removal](../010-convention-dead-code-removal/spec.md), before
[012-codebehind-thinning](../012-convention-codebehind-thinning/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A view-model initialisation cannot swallow its own exception (Priority: P1)

`ViewModel_Receiving_POEntry.InitializeAsync` is `private async void`. It calls
`_appSettings.GetUseInforVisualMockData()`, awaits `TryAutoFillPartAsync()`, and awaits a PO
lookup. If any of those throws, the exception is raised on the UI thread's
`SynchronizationContext` and **nothing awaits it**, so it reaches `App.UnhandledException` (or
crashes the process) with no caller in the stack and no `IsBusy` reset. Making it `Task` and
awaiting it from its one caller puts the failure back where the caller can show a message and
clear the busy flag.

**Why this priority**: an `async void` view-model method is not an event handler, so it has no
framework to catch for it. This is the difference between a handled error and a crash on the
receiving entry screen.

**Independent Test**: `InitializeAsync` returns `Task`, its only call site awaits it inside a
`try`, and `IsBusy` is false after a thrown exception.

**Acceptance Scenarios**:

1. **Given** `ViewModel_Receiving_POEntry.cs:907` is `async void InitializeAsync()`, **When**
   converted, **Then** the return type becomes `Task` and the name stays `InitializeAsync` — it
   already satisfies the `Async` suffix rule — and its one caller awaits it.
2. **Given** the autofill throws, **When** the caller awaits it, **Then** the caller's `catch`
   runs and `IsBusy` returns to `false`.
3. **Given** a caller cannot await (a constructor), **When** the method is invoked, **Then** the
   holder is a `RelayCommand` or an `InitializeAsync` awaited from `Loaded`, not a bare call.

---

### User Story 2 - A view-model command that mutates a collection awaits its own work (Priority: P1)

`ViewModel_Volvo_ShipmentEntry` declares `UpdatePartSuggestions`, `AddPart`, and `RemovePart` as
`async void`. Each mutates a collection bound to the UI. A failure mid-way leaves the collection
half-updated with no way for the caller to know.

**Why this priority**: these are user actions on a shipment, and a half-applied mutation is a data
problem, not just a UI problem.

**Independent Test**: all three return `Task`; each caller awaits; a forced exception leaves the
collection unchanged or fully rolled back, never half-applied.

**Acceptance Scenarios**:

1. **Given** `AddPart` is `async void` at `:533`, **When** converted to `async Task AddPartAsync`,
   **Then** its command or caller awaits it and the button's command stays disabled while it runs.
2. **Given** `RemovePart` is `async void` at `:653`, **When** converted, **Then** an exception
   during the DAO call surfaces to the caller rather than the process.

---

### Edge Cases

- **Ten of the sixteen findings are event handlers and stay `async void`.** A method registered
  with `+=` or named in XAML markup is exactly what `async void` is for. Verified handlers:
  `MainWindow.Search.cs` `NavView_SelectionChanged` (`MainWindow.xaml:211`) and
  `TitleBarSearchBox_QuerySubmitted` (`MainWindow.xaml:195`);
  `Service_SoftwareVersionMonitor.OnMonitoringTimerTick` (`Tick += …` at `:87`);
  `View_Dunnage_ChangeTypeDialog.OnPrimaryButtonClick`, `View_Dunnage_Dialog_NonPOEntry.OnConfirmClick`,
  `View_Receiving_Dialog_NonPOEntry.OnConfirmClick`, `View_Shared_SharedTerminalLoginDialog.OnPrimaryButtonClick`
  (`PrimaryButtonClick += …`), `View_Volvo_EmailPreviewDialog.OnDialogOpened` and
  `Dialog_DunnageBookPreview.OnDialogOpened` (`Opened += …`),
  `View_Reprint_ModulePage.OnReprintCompleted` (`ReprintCompleted += …`).
- A `async void` method that is a XAML `Click=` handler is also legitimate; the scan cannot tell
  a XAML `Click=` from an unwired method, so verify markup before judging.
- A `Task`-returning method already named `…Async` keeps its name; only the return type and the
  call sites change.
- A caller that is itself `async void` (an event handler) may `await` the converted method
  directly — that is the intended chain.
- A `RelayCommand`-generated command from a `private async Task Foo()` member keeps working; a
  `private async void Foo()` that is a command candidate should become `private async Task FooAsync()`.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The six true findings return `Task` instead of `void` and every call site awaits:
  `ViewModel_Receiving_POEntry.InitializeAsync`,
  `ViewModel_Tool_LotMarking.ActivateView`,
  `ViewModel_Tool_WeldedCoils.ActivateView`,
  `ViewModel_Volvo_ShipmentEntry.UpdatePartSuggestions`,
  `ViewModel_Volvo_ShipmentEntry.AddPart`,
  `ViewModel_Volvo_ShipmentEntry.RemovePart`.
- **FR-002**: The ten verified event handlers keep `async void`. Each is recorded in
  `research.md` with the line that registers it, so the next scan run can be read against a known
  list instead of re-investigating.
- **FR-003**: No converted method changes behaviour on the success path. The only difference is
  that an exception now propagates to the caller instead of the `SynchronizationContext`.
- **FR-004**: A converted method that is a `[RelayCommand]` target keeps the same observable
  command behaviour — same enable/disable state, same re-entrancy guard.
- **FR-005**: `IsBusy` (or the module's equivalent flag) returns to `false` on both the success and
  the failure path of every converted method.
- **FR-006**: The rule — `async void` is only for an event handler, which means it is registered
  with `+=`, named in XAML markup, or overrides a framework event — is written into
  `.github/instructions/languages/csharp.instructions.md` and recorded in the change log.

### Key Entities

- **Event handler**: a method attached with `+=` or named in a XAML attribute; the only
  legitimate `async void`.
- **Fire-and-forget view-model call**: a view-model method invoked without an `await`; the defect.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `async.no-async-void` violations outside the
  ten documented handlers.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and 0 new
  warnings — in particular no CS4014 ("because this call is not awaited").
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the pre-change baseline.
- **SC-004**: A forced exception inside each converted method is caught by its caller; verified
  once by hand with a temporary `throw` that is removed before the change is staged.

## Assumptions

- Each of the six converted methods has exactly one entry point; where it has more, all are
  converted in the same task.
- The ten handlers are genuinely event-driven. Every one of the ten has a verified registration
  line recorded in `research.md`.
- The receiving PO-entry screen's autofill path is exercised by the existing mock-data setting, so
  the manual check can reach it without a live Infor Visual connection.

## Verbatim Constraints

- C# permits `async void` only so an event handler can match a `void`-returning delegate. Outside
  an event handler the method has no awaiter, so an exception is raised on the captured
  `SynchronizationContext` and terminates the process if unhandled.
- The `Async` suffix rule applies to a `Task`-returning method. A method already named
  `…Async` keeps its name; a method renamed from `AddPart` to `AddPartAsync` must have every call
  site updated in the same change.
