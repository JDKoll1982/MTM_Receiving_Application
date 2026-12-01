<!--
[DOC-META-START]
- File Name: Decisions.md
- Description: Dated record of decisions taken in Module_Volvo that a later reader would otherwise relitigate.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-18: ## 2026-12-01 - Shipment mutations are awaited, not fire-and-forget
[DOC-META-END]
-->

# Decisions

## 2026-12-01 - Shipment mutations are awaited, not fire-and-forget

**Decision**: `UpdatePartSuggestionsAsync`, `AddPartAsync` and `RemovePartAsync` on
`ViewModel_Volvo_ShipmentEntry` return `Task`. The suggestion refresh is discarded from the
generated `partial void` change handler, which is the only caller that cannot await; the two
commands are awaited by the generated command infrastructure.

**Why**: an `async void` view-model method has no awaiter, so a failure surfaced on the
synchronization context with no caller in the stack and no way to clear `IsBusy`.

**Rejected**: leaving them `async void` and relying on the process-level handler.

**Do not simplify back**: a future change that makes one of these `async void` again reinstates a
crash path on the shipment screen.

**Recorded by**: spec `011-convention-async-void`.
