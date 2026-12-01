# Implementation Plan: Convention Cleanup 4 — `async void` in View Models

## Summary

Six view-model methods change return type from `void` to `Task`, and their call sites gain an
`await`. Ten event handlers stay exactly as they are and are documented instead. No screen changes;
the only behavioural difference is that a failure in one of the six now reaches a caller that can
report it.

## Project Structure

| File | Change |
| --- | --- |
| `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs` | `InitializeAsync`: `async void` → `async Task`; await at the call site |
| `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_LotMarking.cs` | `ActivateView`: same |
| `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_WeldedCoils.cs` | `ActivateView`: same |
| `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs` | `UpdatePartSuggestions`, `AddPart`, `RemovePart`: same |
| `Module_ShipRec_Tools/Views/View_ShipRecTools_Main.xaml.cs` | await the tool-host `ActivateView` calls |
| `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml.cs` | await the part add/remove commands |
| `Module_Receiving/Views/View_Receiving_POEntry.xaml.cs` | await `InitializeAsync` |
| `.github/instructions/languages/csharp.instructions.md` | the rule |

## Call paths

Before, the failure had no caller:

```csharp
// ViewModel_Receiving_POEntry.cs
private async void InitializeAsync()   // no awaiter anywhere
{
    try
    {
        var useMockData = _appSettings.GetUseInforVisualMockData();
        if (useMockData) { await TryAutoFillPartAsync(); return; }
        …
    }
    finally { IsBusy = false; }
}
```

After, the caller owns the failure:

```csharp
// ViewModel_Receiving_POEntry.cs
private async Task InitializeAsync()
{
    try
    {
        …
    }
    catch (Exception ex)
    {
        _errorHandler.HandleException(ex, Enum_ErrorSeverity.Error, nameof(InitializeAsync), nameof(ViewModel_Receiving_POEntry));
    }
    finally { IsBusy = false; }
}

// View_Receiving_POEntry.xaml.cs
private async void OnLoaded(object sender, RoutedEventArgs e) => await ViewModel.InitializeAsync();
```

The `await` lands in an event handler, which is the one place `async void` is correct.

## States

| Surface | Before | After |
| --- | --- | --- |
| Return type of six methods | `void` | `Task` |
| Exception destination | `SynchronizationContext` → process | calling method |
| `IsBusy` after a throw | reset only by the `finally` that may never run | reset by the `finally`, observed by the caller |
| Command enable state | unchanged | unchanged |
| Event handlers | `async void` | `async void` (unchanged) |

## Screens

No layout change. Four screens are re-verified by hand because their behaviour on failure changes:

- **Receiving — PO Entry**: with the mock-data setting on, the autofill still populates the PO
  field; with a forced throw, the screen shows an error and `IsBusy` clears.
- **ShipRec Tools — Lot Marking** and **Welded Coils**: opening the tool still runs the same
  activation path.
- **Volvo — Shipment Entry**: adding and removing a part still updates the line list, and the
  button stays disabled while the call is in flight.

## Constitution Check

- **MVVM flow** — preserved; the `await` sits in the view's code-behind for the initial-load case,
  which is lifecycle wiring, not business logic.
- **No ViewModel → DAO calls** — no new call is introduced.
- **`x:Bind` only** — untouched.
- **`Async` suffix** — the three Volvo members rename to `AddPartAsync`, `RemovePartAsync`,
  `UpdatePartSuggestionsAsync`; `InitializeAsync` and both `ActivateView` members keep their
  names only where they already end in `Async`. `ActivateView` renames to `ActivateViewAsync`.
- **MySQL writes via stored procedures** — untouched.
- **DAO result pattern** — untouched.
- **Documentation duty** — FR-006.

### Complexity Tracking

The one place complexity rises is `InitializeAsync`: a caller must now await it. If its only
caller is a constructor, the constructor cannot await, so the await moves to `Loaded`. That is a
call-site move, not a new abstraction.

## Risk register

| Risk | Mitigation |
| --- | --- |
| Converting a genuine event handler forces a delegate type change | The ten handlers are listed in `research.md` with their registration line; do not convert them |
| A converted method is itself awaited by an `async void` handler, and the throw now crashes there instead | That handler wraps its own `try`/`catch`, which is the point of the change — the failure is now visible |
| CS4014 appears where a caller was not updated | The build fails on the warning-as-error setting, or the reviewer greps for the method name |
| Line numbers drift because spec 010 edited the same files first | Re-locate every member by name, never by the finding's line number |
