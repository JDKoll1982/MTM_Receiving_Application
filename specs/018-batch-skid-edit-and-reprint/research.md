# Phase 0 Research: Batch Skid Edit and Batch Reprint

The spec settles most of this feature. What stayed open were mechanics: where the batch writes,
where the session handoff lives, how Reprint finds rows that have no history yet, how the report
reaches paper, and which existing services do the lookups. Each entry below records the choice, why
it was made, and what was set aside.

## R1. The batch apply writes into the rows already on screen

**Decision**: `ViewModel_Receiving_BatchEdit` applies a field change by mutating the selected
`Model_ReceivingLoad` instances that Edit Mode already holds. Nothing new is persisted and no service
is called during Apply.

**Rationale**: `SaveAsync` at `ViewModel_Receiving_EditMode.cs:2110` already persists whatever the
in-memory rows hold, per source mode. FR-038, FR-039 and SC-005 all reduce to "do not call storage",
which is what mutating objects gives for free. It also keeps FR-041's promise that a batch save is the
same save as a single-skid save.

**Alternatives considered**: a new `IService_ReceivingBatchEdit` that owns the row set and writes
through `UpdateReceivingLoadsAsync`. Rejected because it duplicates the selection the view model
already owns and puts a second definition of "save" next to the first.

## R2. The handoff lives in Module_Core

**Decision**: `Model_ReprintBatchHandoff` goes in `Module_Core/Models/Reprint/` beside
`Model_ReprintHistoryRow`, and `IService_ReprintBatchHandoff` goes in
`Module_Core/Contracts/Services/` with `Service_ReprintBatchHandoff` registered as a singleton.

**Rationale**: `Module_Reprint` already references `Module_Receiving` (see
`ViewModel_Reprint_Receiving.cs:41` and its `using Module_Receiving.Contracts`), so a handoff owned by
either side creates an inverted or circular dependency. `Module_Core` already holds the shared reprint
row models, so the batch reference belongs with them. A singleton gives the session lifetime FR-045
asks for and is lost on restart with no storage involved.

**Alternatives considered**: a static property on the Reprint view model. Rejected because Edit Mode
would reach into another module's view model, and because a static field cannot raise
`HandoffChanged`.

## R3. Reprint matches on history id, then falls back to recency

**Decision**: on activation with a handoff, Reprint matches returned rows on
`Model_ReprintHistoryRow.HistoryId` against `AffectedHistoryIds`. When the loaded page holds none of
them, the view model switches to the 24-hour recency filter, keeps the batch banner, and says plainly
that no history row exists yet. The handoff also carries the affected load identifiers so a later
change can match on them, but nothing reads them yet.

**Rationale**: `sp_Receiving_LabelData_ClearToHistory` is what writes `receiving_history`, so a batch
saved minutes ago can legitimately have nothing to match. FR-047 wants the rows ticked with no search,
and FR-049 plus the spec's edge case want the batch filter to explain itself rather than show a silent
empty grid. Matching on identifiers already in the row model needs no procedure change.

**Alternatives considered**: a new `p_load_ids` filter on the history procedure. Rejected for now
because OD-002 approval covers one procedure change for Location, recency and queue owner, and adding
a load-id parameter would widen an approval gate that was deliberately kept narrow. The fallback path
satisfies the spec's own wording.

## R4. Part resolution reuses the Infor Visual read and the quality hold checker

**Decision**: exact part lookup uses `IService_InforVisual.GetPartByIDAsync`
(`Module_Core/Contracts/Services/IService_InforVisual.cs:37`), approximate matching uses
`FuzzySearchPartsAsync` on the same interface, and the restricted part check uses
`IService_QualityHoldWarning.IsRestrictedPart`
(`Module_Receiving/Contracts/IService_QualityHoldWarning.cs:26`), called once per batch for the new
value.

**Rationale**: FR-030 needs description, unit of measure, part type and quality hold re-derived per
skid, which is exactly the part record those queries return. The interface is read-only by contract,
so the Infor Visual rule holds. Checking once per batch honours the safeguards document's explicit
"N+1 is forbidden" rule.

**Alternatives considered**: a dedicated `IService_ReceivingBatchPartResolver`. Rejected as an
interface with one implementation that only forwards three existing calls.

## R5. The batch report prints through the existing HTML wrapper, and PDF is WebView2's own export

**Decision**: `Service_ReceivingBatchReport` builds a `Model_FormattedReportDocument`, and
`Dialog_Receiving_BatchReport` shows it in a WebView2 preview the same way
`Dialog_DunnageBookPreview` does. Print writes a temporary HTML page and opens it for printing; Save
as PDF calls the hosted `CoreWebView2.PrintToPdfAsync`.

**Rationale**: FR-059 needs a new set of sections, and `Model_FormattedReportDocument` is the shape the
app already prints from. `IService_ReportingPdf` cannot be reused because it accepts
`Model_ReportingPreviewModuleCard` lists, which is a different model. One HTML rendering serves both
print and PDF, so the report cannot drift between the two. No package is added, which satisfies the
change-level rule and principle VII.

**Alternatives considered**: rendering the report a second time with QuestPDF, which the reporting
module already uses. Rejected because two renderings of the same document double the surface that can
disagree, and QuestPDF cannot consume the HTML the preview needs.

## R6. The HTML wrapper moves to Module_Core

**Decision**: `Helper_PrintDocumentHtml` moves from `Module_ShipRec_Tools/Helpers/` to
`Module_Core/Helpers/` and its five existing call sites are re-pointed.

**Rationale**: the helper depends only on `Model_FormattedReportDocument`, which is a Module_Core type.
Leaving it in ShipRec Tools and calling it from Receiving would make one module depend on another for
generic rendering, which principle IV forbids.

**Alternatives considered**: copying the helper into Receiving. Rejected because two copies of page
CSS and print script will diverge.

## R7. The tolerance is a receiving setting with a default of 25

**Decision**: add `ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance` and a matching entry in
`ReceivingSettingsDefaults.StringDefaults` with the value `25`, read through
`IService_ReceivingSettings.GetIntAsync`. The comparison is on the absolute variance in the row's
weight or quantity unit.

**Rationale**: FR-021 forbids a code constant, and this is the mechanism the module already uses for
every other configurable value. `Service_ReceivingSettings` already falls back to the defaults
dictionary, so an unset key still yields the approved default. OD-003's unit question is answered by
the row's own unit of measure, which is pounds for this workflow.

**Alternatives considered**: a new settings category in Settings Core. Rejected because it would put a
receiving operating parameter on a settings page the receiving owner does not own, and because
`IService_ReceivingSettings` already exists for exactly this.

## R8. Selection is the row checkbox, and the grid accepts an extended selection

**Decision**: `Model_ReceivingLoad.IsSelected` stays the single source of truth. The grid changes to
`SelectionMode="Extended"` at `View_Receiving_EditMode.xaml:398`, and shift-click, ctrl-click and the
row checkbox all end up writing `IsSelected` through one routine that recomputes the summary from the
full load collection.

**Rationale**: the spec pins both `IsSelected` and `SelectionMode="Extended"` as verbatim constraints,
and the existing `Load_PropertyChanged` hook at `ViewModel_Receiving_EditMode.cs:1243` already reports
row-level changes. Reading the summary from the full collection, not from `Loads`, is what makes
off-page selections count (FR-002).

**Alternatives considered**: keeping grid selection as the truth and mapping it onto rows. Rejected
because the grid only knows the visible page, so paging would drop selections, and because it would
put two selection states beside each other.

## R9. Batch ids are minted by a small pure helper

**Decision**: `Helper_ReceivingBatchId` formats `B-YYYYMMDD-NNN` from a local date and a sequence, and
holds a session-wide daily counter that resets when the date changes.

**Rationale**: the pattern is fixed by the spec and nothing needs it in storage (FR-045, FR-046). A pure
formatter is unit testable, and a process-wide counter keeps the id unique even if the Edit Mode view is
recreated, which a per-view counter would not.

**Alternatives considered**: a dedicated service interface. Rejected as a one-implementation interface
over string formatting, which the concise rule forbids.

## R10. Findings are computed in the view model, not by a validator pipeline

**Decision**: `ViewModel_Receiving_BatchEdit` runs cheap checks synchronously, runs lookups through
`Control_Shared_TypedLookupTextBox` with its existing debounce and `IsValidationInProgress`, discards
results whose input changed, and reduces findings to the Block, Confirm, Warn and Info severities from
`Proposed_Validation_Safeguards.md`.

**Rationale**: FR-062, FR-063 and FR-036 describe row-set findings with stale-result handling, which is
what the shared control already implements. FluentValidation validates command input, and this path
deliberately has no command.

**Alternatives considered**: one FluentValidation validator per field invoked from the view model.
Rejected because the debounce, cancellation and per-row naming would have to be rebuilt around it.

## R11. One procedure change, and exactly what it changes

**Decision**: `sp_Receiving_History_GetForReprint` gains four things and nothing else: `initial_location`
projected as `location` plus a `p_search_by = 'location'` branch that mirrors the existing
`p_search_by = 'part'` branch at line 44, `receiving_history.created_at` projected and filtered for the
24-hour and 7-day presets, and the queue row's `receiving_label_data.user_id` and `created_at` projected
so an already-queued row can name who queued it and when. No column, index or table is added.

**Rationale**: the procedure already returns `rh.heat AS heat` at line 26, so Heat/Lot needs only a
model property. `receiving_history.initial_location`, `receiving_history.created_at`,
`receiving_label_data.created_at` and `receiving_label_data.user_id` all exist today, which is why OD-002
holds that one procedure change covers the whole reprint side with no schema change.

**Alternatives considered**: a second procedure for recency. Rejected because it splits one grid across
two queries for no benefit and doubles what an approval must cover.

## R12. Already-queued rows are counted, not silently dropped

**Decision**: `Model_ReprintSelectableRow.CanSelect` keeps refusing already-queued rows, so the ordinary
grid behaviour does not change. A batch handoff reports those rows through the confirmation and the
summary, and the batch path offers one explicit "queue anyway" action that sends just those rows.

**Rationale**: FR-054 wants three separate counts, FR-055 wants failed rows kept and retried, and the
spec's edge case wants the operator offered a way forward when every row was already queued.
`Model_ReprintBatchResult` already buckets the three outcomes, and `ReprintAsync` already continues past
a failure. Changing `CanSelect` would alter ordinary reprint behaviour, which the change-level rules
forbid.

**Alternatives considered**: allowing already-queued rows to be ticked. Rejected because it changes what
a tick means on every reprint page, not just the batch one.

## R13. Reprint reload keeps the batch selection

**Decision**: a batch-driven load marks the affected rows selected as it materialises them, and the
reload path skips its usual selection reset only for the batch filter. Ordinary loads keep resetting
selection, and a manual reload of the batch filter keeps the handoff.

**Rationale**: FR-047 wants ticks with no search, FR-055 wants failed rows to stay ticked after a run,
and today's reload clears selection. Scoping the exception to the batch filter keeps every other flow
exactly as it behaves now.

**Alternatives considered**: removing the selection reset entirely. Rejected because it would keep stale
ticks across ordinary searches, which is a documented current behaviour.

## Open items carried into implementation

- OD-002 approval for the procedure change must be recorded before that file is edited.
- OD-003's default of 25 awaits the receiving owner's confirmation before release.
- `CoreWebView2.PrintToPdfAsync` availability is verified at the first build of
  `Dialog_Receiving_BatchReport`; the print page's own Save as PDF covers the case where it is missing.
- Nothing in this plan adds schema, a stored procedure, a package, or a write to Infor Visual.
