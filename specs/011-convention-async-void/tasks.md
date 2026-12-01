# Tasks: Convention Cleanup 4 — `async void` in View Models

**Feature**: `011-convention-async-void` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: normal

## How the files are owned

Six conversions across five files. Two files carry three conversions each, so those two are not
splittable. Spec 010 already removed a method from `ViewModel_Volvo_ShipmentEntry.cs` and a method
from `ViewModel_Receiving_EditMode.cs`, so locate every member by name here, not by the line number
in `convention-violations.json`.

## Phase 1: Setup

- [x] **T000** Record the baseline build, test pass count, and confirm the ten false findings by
  spot-checking three of the registration lines in `research.md` (one XAML `SelectionChanged`,
  one `+=` on `Opened`, one `Tick -=`).
- [x] **T001** For each of the six true methods, run `rg -n "<MethodName>"` across the module and
  list every call site in a scratch note. A method with more than one call site is converted and
  all call sites updated in the same task.

## Phase 2: Foundational — nothing

No new type, no new file, no DI change. The conversions are local to five files.

## Phase 3: User Story 1 — the receiving initialisation

- [x] **T002** Change `private async void InitializeAsync()` to `private async Task InitializeAsync()`
  · `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs` (was `:907` before spec 010).
  Keep the existing `try`/`finally`. If the body has no `catch`, add one that routes to
  `_errorHandler.HandleException(ex, Enum_ErrorSeverity.Error, nameof(InitializeAsync),
  nameof(ViewModel_Receiving_POEntry))` — the class already holds an error handler.
- [x] **T003** Await the call at its site · `Module_Receiving/Views/View_Receiving_POEntry.xaml.cs`.
  If the site is a constructor, move the call into the existing `Loaded` handler and make that
  handler `async void` (it is an event handler, so that is correct).

## Phase 4: User Story 2 — the Volvo shipment mutations (three in one file)

- [x] **T004** Convert `private async void UpdatePartSuggestions(...)` to
  `private async Task UpdatePartSuggestionsAsync(...)` and update every call site (including any
  property-changed handler that invokes it; an `async void` handler may `await` it directly)
  · `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`
- [x] **T005** Convert `private async void AddPart(...)` to `private async Task AddPartAsync(...)`
  and update its command wiring. If the method is a `[RelayCommand]` target, keep the attribute and
  let the generator produce `AddPartCommand`; the generated name must not change
  · `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`
- [x] **T006** Convert `private async void RemovePart(...)` to `private async Task RemovePartAsync(...)`
  and update its command wiring the same way · `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`
- [x] **T007** Confirm the paired view still compiles and binds: `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml`
  and `VolvoShipmentEditDialog.xaml.cs` reference these members; update any direct call to await
  the new `Task`.

## Phase 5: User Story 2 — the two tool activations

- [x] **T008** [P] Convert `private async void ActivateView(...)` to
  `private async Task ActivateViewAsync(...)` and update the host call
  · `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_LotMarking.cs`.
  `Module_ShipRec_Tools/Views/View_ShipRecTools_Main.xaml.cs` holds the host that calls every
  tool's activation — update it and the sibling `ViewModel_ShipRecTools_ToolSelection.cs` if it
  participates.
- [x] **T009** [P] Convert `private async void ActivateView(...)` to
  `private async Task ActivateViewAsync(...)` · `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_WeldedCoils.cs`,
  updating the same host.

  Build the solution after T009.

## Phase 6: Documentation — so a new handler is judged correctly

- [x] **T010** Add the rule to `.github/instructions/languages/csharp.instructions.md`:
  `async void` is correct only for a method that is an event handler — attached with `+=`, named
  in XAML markup, or overriding a framework event. Every other asynchronous method returns `Task`
  and ends with `Async`. Note that a framework event handler may legitimately `await` a
  `Task`-returning method.
- [x] **T011** Append change notes to
  `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md`,
  `Module_ShipRec_Tools/Documentation/Changes-and-Decisions/Change-Log.md`, and
  `Module_Volvo/Documentation/Changes-and-Decisions/Change-Log.md`, naming each converted member
  and the reason (an exception in `async void` has no awaiter).
- [x] **T012** Append a `Decisions.md` entry in `Module_Volvo` recording that the three shipment
  mutations are awaited now, so a future reader does not "simplify" them back.
- [x] **T013** Refresh `Last Updated:` in every documentation file touched by T011/T012 and in
  `.github/instructions/languages/csharp.instructions.md` (including its `DOC-META-START` block
  and Quick TOC).

## Validation

- Re-run the convention scan: `async.no-async-void` reports only the ten documented handlers.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors, and no CS4014 anywhere.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — same pass
  count as T000.
- Forced-failure check, done once per converted method and then reverted: add `throw new
  InvalidOperationException("probe");` as the first statement, run the screen, confirm the caller's
  handler reports it and the busy flag clears, then remove the probe.
- Manual screens: Receiving PO Entry autofill, Lot Marking activation, Welded Coils activation,
  Volvo add/remove part.

## Guardrails

- Do not convert any of the ten handlers in `research.md`. If the build says a delegate type no
  longer matches, the conversion was wrong.
- Do not change a method's name unless the `Async` suffix rule requires it — a rename is a
  different change and is only justified where the member did not already end in `Async`.
- Do not wrap a converted method in `Task.Run` to make the signature work. The call is already
  asynchronous; it needs an awaiter, not a thread.
- Do not add `.ConfigureAwait(false)` to UI-touching code; these methods mutate bound state.
- Do not start spec 012 until this spec's validation block passes.

## Completion Criteria

- Six view-model methods return `Task`; every call site awaits; the busy flag clears on failure.
- The ten event handlers are unchanged and documented in `research.md`.
- Build clean with no CS4014; tests green against the T000 baseline; four screens verified by hand
  including a forced-failure probe.
- The rule lives in `.github/instructions/languages/csharp.instructions.md`, and three module
  Change-Logs plus one `Decisions.md` record the change.
