# Implementation Plan: Unified Print Refactor

**Spec**: [spec.md](spec.md) — how print is reached and how a job is described. The printed pages themselves
are out of scope and keep their current rendering.

## Technical Context

- WinUI 3 (Windows App SDK) desktop application, .NET 10, MVVM via CommunityToolkit.Mvvm.
- One project (`MTM_Receiving_Application.csproj`) plus `MTM_Receiving_Application.Tests`; modules are folders,
  so the hub may live in `Module_Shared` and a source in its own module without a new boundary.
- The job already exists as a view model: `ViewModel_Shared_PrintControl` owns the print type, the scope, the
  actions, the retained job and the result. It is built with delegates, not resolved from the container.
- The window shell already exists: `View_Shared_PrintWindow` with `ViewModel_Shared_PrintWindow`, a rail of
  `ViewModel_Shared_PrintWindowPage` children and one page per print kind.
- The preview is `ViewModel_Shared_PrintPreview` behind `View_Shared_PrintPreviewWindow` and
  `IService_SharedPrintPreviewLauncher`.

## Design

```text
shell command / Ctrl+P ─┐
page print button ──────┴─► IService_SharedPrintHub ──► View_Shared_PrintWindow (one instance)
                                    │                          │
                                    │                          ├─ Source page (only when opened globally)
                                    │                          ├─ Labels / Mini labels / Cards / Document
                                    │                          ├─ Filters + pre-filled summary
                                    │                          ├─ Confirmation step (the preview, in-page)
                                    │                          └─ Footer: one button per print action
                                    └─ IService_PrintSource registry (one per module)
```

- `Model_PrintHubRequest` — source key and name, print type, page to open, filters, actions, and the delegate
  that runs one action. It is the only thing the hub renders.
- `Model_PrintHubFilters` — record selection, date range, printer, copies, mini or normal, label or format.
- `IService_PrintSource` — `Key`, `DisplayName`, `CreateRequestAsync()`, returning `null` with a reason when the
  module has nothing to print.
- `IService_SharedPrintHub` — `ShowAsync(Model_PrintHubRequest? preset = null)`; one window at a time, reused.
- `ViewModel_Shared_PrintControl` keeps its behaviour and gains `ToRequest()` so a surface that already hosts it
  hands over its job without a second description.

## Phases

1. **Contracts and hub service.** `Model_PrintHubRequest`, `Model_PrintHubFilters`, `IService_PrintSource`,
   `IService_SharedPrintHub`, `Service_SharedPrintHub`; registration in
   `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; `ViewModel_Shared_PrintControl.OpenWindowAsync`
   goes through the hub.
2. **Source page and preset navigation.** `ViewModel_Shared_PrintWindow` gains a source page shown only when
   opened without a preset; picking a source builds its request and selects that page.
3. **Filters and summary.** Each print page gains the filter slots it can carry, bound to
   `Model_PrintHubFilters`, with a read-only summary of what the current choices add up to.
4. **Footer of actions.** The window footer lists one button per action from the request, accent on the page's
   own, fallbacks last; the page strip keeps the result only.
5. **Confirmation step.** The preview is hosted inside the hub, replacing `View_Shared_PrintPreviewWindow` as
   the final step; `IService_SharedPrintPreviewLauncher` keeps the job mechanics but is asked by the hub.
6. **Receiving, Dunnage, Volvo sources.** Each registers `IService_PrintSource`; guided and manual modes build
   the same request; their private print buttons are removed. Receiving keeps the card page rule it has today.
7. **Reprint, Reporting and ShipRec Tools.** Reprint registers a source with a date range; the report surfaces
   register theirs with the record scope they already compute.
8. **Data audit.** For each workflow, compare what the print service reads against what the workflow passes,
   and compare the printed rows against the rows written to that module's database. Module_Reprint's part
   description is the first known case.
9. **Tests.** Request building, source registration, preset navigation, filter prefill, footer ordering; the
   existing print tests stay green.

## Risks

- **Losing the one-press finish flow.** A wrong preset leaves the operator on a page with no job. Every
  workflow needs its own end-to-end test that asserts the page, the scope and the actions.
- **Duplicating the job description.** Two descriptions (control and request) drift. The control must produce
  the request, not be paralleled by it.
- **Retiring the preview window early.** The confirmation step must reach parity before
  `View_Shared_PrintPreviewWindow` is deleted.
- **Data audit scope.** The audit may find writes that need schema or stored-procedure changes; those stop and
  ask, they are not absorbed silently.

## Validation

- `dotnet build MTM_Receiving_Application.csproj`
- `dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
- Manual: open the hub from the shell and from each surface; print one job per source; confirm the printed page
  is unchanged for receiving labels, mini labels, dunnage labels, the Volvo label, lot code cards and a table
  document.
