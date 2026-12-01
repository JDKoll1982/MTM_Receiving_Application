# Feature Specification: Convention Cleanup 5 — Code-Behind Is Wiring Only

**Spec series**: 5 of 10 in the `convention-violations.json` remediation run
**Source findings**: `mvvm.thin-codebehind` (90 violations across 90 `.xaml.cs` files, 1,079 statements of logic; 87 files and 1,027 statements in scope after the three-control exclusion)
**Run order**: after [011-async-void](../011-convention-async-void/spec.md), before
[013-test-method-names](../013-convention-test-method-names/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A page's logic can be tested without a UI thread (Priority: P1)

`Module_Scanner/Views/View_Scanner_Workbench.xaml.cs` holds 80 statements of logic starting at line
76. None of it can be unit tested, because constructing the page needs a `XamlRoot`, a dispatcher,
and a live window. Moving that logic into the page's view model means the same behaviour becomes an
xUnit test that runs on a build agent.

**Why this priority**: every statement in a code-behind is a statement the test project cannot
reach. 1,079 of them is the single largest testability debt in the scan, and the architecture rules
in this repo already forbid it.

**Independent Test**: `rg -c "\bif\b|\bforeach\b|\bwhile\b|\btry\b" <Page>.xaml.cs` returns only
lifecycle-shaped uses, and the moved behaviour has a test in
`MTM_Receiving_Application.Tests/Unit/<Module>/ViewModels/`.

**Acceptance Scenarios**:

1. **Given** `View_Dunnage_EditPartDialog.xaml.cs` holds 77 statements starting at `:106`,
   **When** the logic moves to its view model, **Then** the dialog's code-behind keeps only the
   constructor, `InitializeComponent`, the dialog open/close, and result plumbing, and the moved
   rules are covered by tests.
2. **Given** a code-behind branch decides which button is enabled, **When** it moves to the view
   model, **Then** the button binds to a generated `[RelayCommand]` `CanExecute` and the branch is
   a `bool` the view model owns.
3. **Given** a code-behind `try`/`catch` shows an error dialog, **When** it moves, **Then** the
   view model routes through `IService_ErrorHandler` and the code-behind has no `catch`.

---

### User Story 2 - The remaining code-behind has one shape (Priority: P2)

After this work every page code-behind looks the same: fields for the view model and any
`XamlRoot` capture, a constructor that resolves the view model from `App.GetService<T>()`, and
lifecycle or event-forwarding members that do nothing but call one view-model method.

**Why this priority**: consistency is what keeps the rule enforceable. A reviewer should be able to
reject a new code-behind method by pattern, not by judgement.

**Independent Test**: open five random `.xaml.cs` files from three modules; each has the same
member shapes.

**Acceptance Scenarios**:

1. **Given** a converted page, **When** a developer adds a branch to its code-behind, **Then** the
   pattern is visibly wrong next to the rest of the file.

---

### Edge Cases

- **Animation and layout measurement stay.** A `SizeChanged` handler that measures a panel cannot
  move to a view model; it is UI lifecycle. Record it as an accepted exception with the reason.
- **A control's own behaviour stays.** `Control_Shared_MathQuantityTextBox` (31 statements at
  `:199`) and `Control_Shared_TypedLookupTextBox` (19 at `:248`) are controls, not pages — a
  control implementing input handling in its code-behind is normal. These two are removed from
  scope and recorded.
- **`ContentDialog` result plumbing stays.** Reading `args.Result` and setting `args.Cancel` is the
  dialog contract; it is not business logic.
- **Focus and keyboard handling stays** where it needs the visual tree.
- **The application and the shell window are the composition root** — `App.xaml.cs` and
  `MainWindow.*.cs` are explicitly out of scope, which is why neither appears in the 90.
- **A handler that only converts an event argument** (`e.Handled = true`, `e.AcceptedOperation = …`)
  stays in the code-behind; moving it would make the view model depend on a UI event type.
- **A `View_xaml.cs` with a single statement** (e.g. `View_Shared_ImageLightbox` at `:32`) is a
  one-line forward; convert it or record it, but do not leave a lone branch.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every page code-behind in the 90-file list holds no branch, no loop, no `try`/`catch`,
  and no data call, except for the exclusions enumerated in FR-003.
- **FR-002**: Logic moved out of a code-behind lands in the page's existing view model — never in a
  new service unless the logic is genuinely shared by two pages. A new service is justified only
  when two or more pages need the same rule.
- **FR-003**: These are out of scope and are recorded in `research.md` with a reason each — 3 files,
  52 statements:
  `Module_Shared/Views/Controls/Control_Shared_MathQuantityTextBox.xaml.cs` (31),
  `Module_Shared/Views/Controls/Control_Shared_TypedLookupTextBox.xaml.cs` (19),
  `Module_Settings.Core/Views/Controls/Control_SettingsEmailRecipientsEditor.xaml.cs` (2) —
  plus any handler whose body only manipulates a `RoutedEventArgs`, `SizeChangedEventArgs`, or
  `ContentDialogButtonClickEventArgs`.
- **FR-004**: Behaviour is preserved. Every converted page is exercised by hand through the same
  steps the finding implies, and the existing test suite passes unchanged.
- **FR-005**: A page whose view model did not exist gets one; it is registered in
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, which is the only place a
  service is registered.
- **FR-006**: Moved logic that can be expressed as a rule gets a unit test in the module's existing
  test folder, named `MethodName_ShouldResult_WhenCondition`.
- **FR-007**: The rule and the exclusion list are written into
  `.github/instructions/architecture/mvvm-pattern.instructions.md` and into each touched module's
  `Documentation/AI-Handoff/Guardrails.md`, so the next page does not reintroduce it.

### Key Entities

- **Code-behind**: the `.xaml.cs` file paired with a `.xaml`; holds lifecycle wiring only.
- **Wiring**: a member whose whole body is one forward to a view-model method, or one UI-framework
  argument mutation.
- **Moved logic**: a branch, loop, `try`/`catch`, or data call that relocation makes testable.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `mvvm.thin-codebehind` violations outside
  the recorded exclusions.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and 0 new
  warnings.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes, with a **higher** count than the baseline because of the new FR-006 tests.
- **SC-004**: The total statement count reported across the 87 in-scope files falls by at least 80%.
- **SC-005**: Every converted page opens and performs its primary action, verified per module phase.

## Assumptions

- Each of the 90 pages already has a view model, except where a code-behind holds dialog plumbing
  only; `View_Dunnage_QuickAddPartDialog`, `View_Dunnage_QuickAddTypeDialog`, and the
  `Module_Settings.*` hub pages are the likely exceptions and are checked per task.
- Moving logic into an existing view model does not change the constructor shape in a way that
  breaks `App.GetService<T>()` resolution — a view model that gains a dependency is registered in
  the DI file, which already resolves every view model used by a page.
- The three largest code-behinds (77, 77, 80 statements) are genuinely page logic and not control
  behaviour; each is read in full before it is scheduled.

## Verbatim Constraints

- This repo's rule is already written: "Keep business logic out of `.xaml.cs`" and "Views call view
  models; view models never touch a DAO." Any move that puts a `Dao_*` call in a view model is
  wrong — the call belongs in a service.
- A `ContentDialog`'s `XamlRoot` must be set before `ShowAsync`; the assignment is lifecycle
  plumbing and stays in the code-behind.
- `x:Bind` resolves against the page, not the view model, unless the path starts with the view
  model property; a moved member must be reachable through the view model property the page
  already exposes.
