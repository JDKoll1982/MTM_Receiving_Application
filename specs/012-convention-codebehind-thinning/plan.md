# Implementation Plan: Convention Cleanup 5 — Code-Behind Is Wiring Only

## Summary

90 page code-behinds hold 1,079 statements of logic. Each page is converted one at a time: read the
code-behind, classify every statement as wiring or logic, move the logic into the page's view
model, bind the view to the moved state, and add tests for the moved rules. Phased by module, and
within a module ordered by statement count so the small files establish the pattern before the
large ones test it.

## Project Structure

| Module | Files | Statements (reported) |
| --- | --- | --- |
| `Module_Dunnage` | 16 | 310 |
| `Module_Receiving` | 14 | 250 |
| `Module_Scanner` | 2 | 100 |
| `Module_Shared` | 5 | 81 |
| `Module_ShipRec_Tools` | 15 | 75 |
| `Module_Settings.Receiving` | 7 | 59 |
| `Module_Volvo` | 5 | 53 |
| `Module_Settings.Dunnage` | 6 | 46 |
| `Module_Settings.Core` | 6 | 23 |
| `Module_Settings.Volvo` | 4 | 22 |
| `Module_Reprint` | 3 | 18 |
| `Module_Settings.Reporting` | 1 | 18 |
| `Module_Core` | 2 | 11 |
| `Module_Reconciliation` | 2 | 8 |
| `Module_Reporting` | 2 | 5 |
| **Total** | **90** | **1,079** |

Excluded by FR-003: three `Control_*` code-behinds — `Control_Shared_MathQuantityTextBox` (31),
`Control_Shared_TypedLookupTextBox` (19), `Control_SettingsEmailRecipientsEditor` (2). They are
controls, not pages, so 52 of the 1,079 statements and 3 of the 90 files are out of scope, leaving
**87 files and 1,027 statements** in scope.

## Call paths

The shape every conversion converges on:

```csharp
// before — View_Dunnage_EditPartDialog.xaml.cs
private async void OnSaveClick(object sender, RoutedEventArgs e)
{
    if (string.IsNullOrWhiteSpace(PartNumber)) { ShowError("Part number required"); return; }
    if (!decimal.TryParse(QuantityText, out var qty) || qty <= 0) { ShowError("Quantity must be positive"); return; }
    try
    {
        await _dunnageService.SavePartAsync(PartNumber, qty);
        Hide();
    }
    catch (Exception ex) { ShowError(ex.Message); }
}

// after — code-behind is wiring
private async void OnSaveClick(object sender, RoutedEventArgs e) => await ViewModel.SavePartAsync();

// after — the rules live where they can be tested
public async Task SavePartAsync()
{
    if (!ValidatePart(out var message)) { await _errorHandler.ShowUserErrorAsync(message, "Save Part", nameof(SavePartAsync)); return; }
    var result = await _dunnageService.SavePartAsync(PartNumber, Quantity);
    if (!result.IsSuccess) { await _errorHandler.ShowUserErrorAsync(result.ErrorMessage, "Save Part", nameof(SavePartAsync)); return; }
    RequestClose();
}
```

`RequestClose` is a `Func<bool>` or an event the page subscribes to — the view model must not hold
a reference to the `ContentDialog`.

## States

| Surface | Before | After |
| --- | --- | --- |
| Logic location | `.xaml.cs` | view model |
| Testability | none | xUnit |
| Error reporting | inline `try`/`catch` in the page | `IService_ErrorHandler` from the view model |
| Validation | inline branch | view-model method returning `(bool, string)` |
| Dialog close | `Hide()` / `result = …` in the page | `RequestClose` callback the page wires |
| Layout/animation handlers | in the page | in the page (accepted exception) |

## Screens

Every converted page is re-verified by hand in its module phase. The three pages that need a
scripted pass rather than a glance:

- **Scanner — Workbench** (80 statements): scan a part, edit the list, clear it, submit.
- **Dunnage — Edit Part dialog** (77 statements) and **Quick Add Part dialog** (72 statements):
  add, validate a bad value, save, cancel.
- **Receiving — Manual Entry** (77 statements): enter a line, validate, save, navigate away.

## Constitution Check

- **MVVM flow** — this spec exists to restore it. View → ViewModel → Service → DAO is the only
  permitted path; no moved statement may land directly in a DAO call from a view model.
- **No ViewModel → DAO calls** — enforced per task: moved logic calls a service interface.
- **`x:Bind` only** — every moved state that the view needs is exposed as a bindable property; no
  `{Binding}` is introduced.
- **MySQL writes via stored procedures** — untouched; moved logic calls the existing service.
- **Infor Visual read-only** — untouched.
- **DAO result pattern** — moved logic consumes `Model_Dao_Result`, never a thrown exception.
- **ObservableCollection rebuild rule** — a moved handler that repopulates a collection replaces
  the instance rather than `Clear()` + `Add`.
- **DI registration** — FR-005; `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`
  only.
- **Documentation duty** — FR-007 plus a per-module Change-Log entry.

### Complexity Tracking

The one new concept is `RequestClose`: a view model that owns a dialog's save flow must be able to
ask the page to close without referencing the dialog. A `Func<bool>`/event pair on the view model,
wired in the page's constructor, is the smallest shape. It is introduced once in `Module_Shared`
and reused; it is not a per-page invention.

## Sequencing

1. `Module_Settings.*` (24 files, 168 statements) — smallest files, establishes the pattern,
   lowest user-facing risk.
2. `Module_Reporting`, `Module_Reconciliation`, `Module_Core` (6 files, 24 statements).
3. `Module_Reprint`, `Module_Shared`, `Module_Volvo` (11 files, 102 statements).
4. `Module_ShipRec_Tools` (15 files, 75 statements).
5. `Module_Receiving` (14 files, 250 statements).
6. `Module_Dunnage` (16 files, 310 statements) — last, largest, and the module with the most
   dialogs.
7. `Module_Scanner` (2 files, 100 statements) — the single largest file; it gets its own phase
   because it is worth a dedicated review.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A moved handler needs the visual tree (measure, focus, scroll) | Leave it; FR-003 covers it, record the reason |
| A view model gains a dependency and is not registered | Every view model used by a page is already registered in `ModuleServicesExtensions.cs`; add the new one there and build |
| A dialog close becomes impossible to wire | Use the `RequestClose` pair from `Module_Shared`; do not let the view model hold the `ContentDialog` |
| A moved rule silently changes behaviour | FR-006 test per moved rule; hand-verify the page |
| 90 files in one commit | Commit per module phase; never `git add -A` |
