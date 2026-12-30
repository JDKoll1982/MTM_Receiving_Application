# Change Log

Last Updated: 2026-12-30

## 2026-12-30 — Backlog sweep removed

**What changed**

- Removed the `Sweep a backlog` expander and its start/end date pickers from the working page.
- Removed `ViewModel_ReconciliationMain.Sweep.cs` (sweep dates, start/stop commands, per-day progress, completed-day markers) and the `IsSelectedDayCompleted` day-complete badge.
- `ViewModel_ReconciliationMain` no longer depends on `IService_ReconciliationSettings`; the sweep was its only consumer.
- Removed the unused `Model_ReconciliationRun.IsSweepChild` property.
- Removed the sweep tests and the sweep date-offset test.

**Why**

- The operator asked for the sweep feature to be removed from the reconciliation module. The module still works one day at a time through the day bar.

**Files**

- `ViewModels/ViewModel_ReconciliationMain.Sweep.cs` (deleted)
- `ViewModels/ViewModel_ReconciliationMain.cs`
- `Views/View_ReconciliationMain.xaml`
- `Views/View_ReconciliationMain.xaml.cs`
- `Models/Model_ReconciliationRun.cs`

**Tests**

- `ViewModel_ReconciliationMainSweepTests.cs` (deleted)
- `ViewModel_ReconciliationMainTests.cs`

## 2026-12-30 — Exact bucket partition prevents false surplus; Accept All and detail reset

**What changed**

- `Service_ReconciliationAllocator` now searches for an exact assignment of the remaining rows to every remaining destination bucket after the saved-location pass. If one exists, all buckets are filled exactly; if no full exact partition exists, it keeps the existing deterministic exact-fit/best-fit fallback.
- `Model_ReconciliationFinding` exposes `MovementCountText` and `EvidenceLocationsText`, and resets movement evidence when the bucket is removed, so the detail pane cannot keep the previous line's `Moves` and `From` values when a bucket is absent.
- `ViewModel_ReconciliationMain` clears the selected finding when it is no longer in the filtered grid or the grid selection is cleared.
- Added an `Accept All` command and a full-width button under the detail card that accepts every writable finding using its proposed destination.

**Why**

- Reported against `MMC0000659` on 2026-12-30: 21 receiving rows totalled 76,668 and Visual moved exactly 70,048 to `V-F0-07` and 6,620 to `WC`. Greedy allocation assigned the 3,954 row to `WC`, leaving 2,666 unfilled there and 474 unfilled in `V-F0-07`, producing false `Extra Surplus` findings. An exact partition exists (`3,140 + 3,480 = 6,620` for `WC`, all remaining rows for `V-F0-07`).
- Detail bindings directly under a null bucket retained the previous row's values because compiled bindings do not overwrite a target through a missing path. The new wrapper properties always return empty text when no bucket exists.

**Files**

- `Services/Service_ReconciliationAllocator.cs`
- `Models/Model_ReconciliationFinding.cs`
- `ViewModels/ViewModel_ReconciliationMain.cs`
- `ViewModels/ViewModel_ReconciliationMain.Review.cs`
- `Views/View_ReconciliationMain.xaml`

**Tests**

- `Allocate_ShouldFillEveryBucketExactly_WhenASubsetPartitionExists`
- `Finding_ShouldClearBucketEvidence_WhenTheBucketIsRemoved`
- `AcceptAll_ShouldWriteEveryWritableLineUsingItsProposal_WhenSeveralAreWritable`
- `AcceptAll_ShouldStopAndKeepTheFailedLineSelected_WhenAWriteFails`

## 2026-12-16 — Prior-day receipts and pre-receipt outbound moves no longer poison a group's bucket

**What changed**

- `Service_ReconciliationPreviewOrchestrator.ReadReceiptsAsync` now keeps only receipts from the preview day before matching purchase-order keys. Receipts from another day belong to that day's group and are no longer merged into today's destination quantity.
- `Service_ReconciliationMovementSelector.Select` now seeds forward reachability from receipt locations and tracks the time each location was reached. An outbound movement from a saved location is only admitted when it was booked after the group's material actually reached that location. The saved location remains available as a backward destination for corrections.

**Why**

- Reported against `MMC0000366`, PO `070993`, on 2026-12-16: 12 rows saved to `V-F0-03` showed a false `Not Enough` error even though the day's `22,389` receipt had transferred into `V-F0-03` later that afternoon.
- The selector admitted an earlier `1,799` outbound from `V-F0-03` at 14:09 because the saved location was seeded as already reached. That made the `V-F0-03` bucket dip negative, so the allocator excluded it. The bucket also merged a prior-day `23,682` receipt on the same purchase order, producing a misleading `44,272` largest-destination figure.

**Files**

- `Services/Service_ReconciliationMovementSelector.cs`
- `Services/Service_ReconciliationPreviewOrchestrator.cs`

**Tests**

- `Select_ShouldNotAdmitEarlierOutbound_WhenTheSavedLocationWasReachedLaterByTheGroupsReceipt`
- `PreviewDayAsync_ShouldLeaveRowsUnchanged_WhenTheSavedDestinationReceivesTheTransferAfterAnEarlierOutbound`

## 2026-12-14 — A shared transfer is capped to the group's own receipts

- **A transfer that combines material from multiple groups no longer creates a false surplus.** When the movement graph resolves to one destination bucket and its net quantity exceeds the total receipts this group landed on its own day, `Service_ReconciliationPreviewOrchestrator` caps that bucket to the group's daily receipt quantity. The rest of the transfer belongs to other groups or earlier material.
- Files: `Services/Service_ReconciliationPreviewOrchestrator.cs`.
- Tests: `PreviewDayAsync_ShouldCapASharedTransferToTheGroupsOwnReceipts_WhenOneTransferCoversTwoPurchaseOrders` reproduces `MMC0000980` on 2026-12-14: two purchase orders (`072267` for 2,280 and `073528` for 11,400) shared one `RECV → V-D0-08` transfer of 13,680, with a prior-day 4,550 receipt on the same purchase order ignored for the cap.

## 2026-12-14 — Group construction has one implementation

- **Purchase-order and non-purchase-order groups no longer duplicate the source-location and residual-anchor rules.** Both resolvers now call `Helper_ReconciliationGroupFactory.Create`, so the row ordering, canonical source-location set and modal saved-location anchor stay identical in one place.
- Files: `Services/Helper_ReconciliationGroupFactory.cs`, `Services/Service_ReconciliationGroupResolver.cs`, `Services/Service_ReconciliationNonPurchaseOrderResolver.cs`.
- Behaviour unchanged; existing resolver and orchestrator tests cover both paths.

## 2026-12-14 — Direct receipts reconcile, and a receipt location seeds the transfer walk

**What changed**

- `Service_ReconciliationMovementSelector.Select` now accepts the group's receipts and seeds reachability with each receipt location. A row saved to `RECV` whose material was actually received into `WC` and then transferred to `RECV DESK` now follows that chain instead of falling through to `NotFound`.
- `Service_ReconciliationPreviewOrchestrator.ResolveDirectReceipt` now builds destination buckets from the group's receipts and allocates rows against them. A row already at a receipt location stays `Unchanged`; a row saved elsewhere becomes a writable `Updated` finding for the receipt location when its bucket exactly covers the row quantity, carrying the proof context needed by accept-time re-proof.

**Why**

- Reported against `MMC0001159` on 2026-12-14: the label was saved `RECV`, but Infor Visual received all 1,270 straight into `V-E0-05`. The receipt fallback reported `NotFound` with no proposed location instead of offering `V-E0-05` to reconcile.
- Reported against `SS-M5-2ZI` on 2026-12-14: the 2,000 receipt landed in `WC`, then was corrected in Infor Visual with a transfer `WC → RECV DESK`. The row saved `RECV` could not reach that transfer because `WC` was not a selector seed, so the page still reported the original receipt in `WC` as unconfirmable.

**Verification**

- Reconciliation and convention tests: 149 passing, 0 failed. New coverage: `PreviewDayAsync_ShouldProposeTheReceiptLocation_WhenTheLabelWasSavedToRecvForMmc0001159` and `PreviewDayAsync_ShouldFollowTheTransferOutOfTheReceiptLocation_WhenTheLabelWasSavedToRecvForSsM52ZI`; `PreviewDayAsync_ShouldProposeTheReceiptLocation_WhenTheSavedLocationIsNotWhereTheMaterialLanded` now pins the writable receipt destination.

## 2026-12-14 — A receipt forwarded through RECV is not a false RECV destination

**What changed**

- `Service_ReconciliationBucketBuilder.MergeReceiptEvidence` now computes each receipt location's net quantity from the selected movements at that location before adding a bucket. A receipt whose full quantity left on a transfer nets to zero and is dropped; a partial transfer leaves only the retained remainder.
- `Service_ReconciliationPreviewOrchestrator` now resolves the receiving location from the transfer chain's origin when that origin is also one of the group's receipt locations. Once operators have corrected the rows to the destination, the modal saved location is no longer a reliable anchor for the residual check.

**Why**

Reported against `MMC0000366` on 2026-12-14. Two receipts for PO `071626` landed that day: 41,008 into `RECV`, fully transferred to `V-F0-03`, and 40,384 directly into `V-F0-03` (10 label rows totalling 81,392, all saved `V-F0-03`). The `RECV` receipt was being added as a destination bucket even though its entire quantity had left RECV, while the direct receipt at `V-F0-03` was skipped because `V-F0-03` was the modal saved location. The split produced five false `Extra Surplus` lines on `RECV` (41,008 received against 39,204 accounted for, leaving 1,804) and one unallocated line.

**Verification**

- Reconciliation and convention tests: 147 passing, 0 failed. `PreviewDayAsync_ShouldLeaveRowsUnchanged_WhenADirectReceiptAndTransferBothLandedAtTheirSavedLocation` reproduces the reported 81,392 split exactly; `Build_ShouldNetAReceiptAgainstTheOutboundTransfer_WhenTheLocationForwardedIt` and `Build_ShouldKeepTheReceiptRemainder_WhenOnlyPartWasTransferredOut` cover the bucket netting directly.

## 2026-11-20 — Each part-and-date group folds shut, and its header states its own row count

**What changed**

- A group header is now a button: the chevron folds that part's lines away and back, and the header stays in place with its `Rows:` count, so a busy day can be narrowed to the parts still being worked without a filter.
- The grid no longer uses a grouped source. `ViewModel_ReconciliationMain` lists a group's header followed by its lines in one flat `GridRows` collection, and leaves the lines out while the group is folded. `GroupedFindings` still holds every group with all of its lines, so the count and the existing grouping behaviour are unchanged.
- The header is now one row of four columns — chevron, part-and-date, divider, then a right-aligned `Rows:` and the count — instead of the two TextBlocks that shared a single cell and drew the count over the date on a long part number.
- Selecting a header puts the selection back on the line it was on, because a header is not something the detail pane can show.

**Why**

A day with one part per group and nine lines each is mostly headers once the operator is working through a single part. Collapsing is the plainest way to get from a wall of lines to the group being worked, and the header had to stop overlapping its own count before it could carry a control.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — 0 warnings, 0 errors.
- Full suite: 1,439 passing, 264 skipped, 0 failed (was 1,437 passing).
- Reconciliation unit tests: 107 passing (was 105). `AGroupShouldKeepItsRowsListedUntilItsHeaderIsClickedShut` pins the fold, the preserved row count and the unfold; `SelectingAGroupHeaderShouldLeaveTheSelectedLineAlone` pins the selection bridge.

**Not verified**

The header and row templates are compiled but no test renders the page, so the fold is covered only by the view-model tests, the build, and a visual check.

## 2026-11-20 — A group header states its row count without covering its date

**What changed**

- The grid's group header is now one row of three columns instead of two overlapping TextBlocks: the part-and-date key in an auto column, a 1px divider in the next auto column, and the remainder taken by a right-aligned `Rows:` label and the group's count. The count previously shared the key's single cell, so on a wide key such as `900073 008100 · 11/20/2026` it drew over the date and read as a stray pair of digits.

**Why**

The header's whole job is to say which part and day the group belongs to and how many lines it holds. Drawing both in one cell made the count unreadable exactly when the group mattered most — a long part number — and left the operator reading a number behind the date.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — 0 warnings, 0 errors.
- Full suite: 1,437 passing, 264 skipped, 0 failed.

**Not verified**

The header is a compiled template with no rendering test, so the layout itself is covered only by the build and a visual check on the page.

## 2026-11-17 — The page states the day, the run id, the session tally, and a skipped or disagreeing day

**What changed**

- `ViewModel_ReconciliationMain` now shows the day reconciled and the run id in the summary strip, with a **Copy** action bound to the new `CopyRunIdentifierCommand` that puts the run id on the clipboard. `HasRunIdentifier` hides the strip when there is no run, so a failed day offers no copy action for an empty string. `RunProvenanceText` no longer documents the run id as "deliberately not shown".
- `CyclePositionText` carries the session tally: "Line 3 of 12   ·   2 accepted, 1 skipped". `AcceptedCount` and `SkippedCount` now raise change notifications for it and for `RunProvenanceText`, so the line moves on every accept and every skip instead of waiting for the next reload.
- `UpdateEmptyState` no longer folds `Skipped` into the all-matching sentence. A day whose every line the operator skipped now says so and points at reloading; a day whose lines all match keeps the outcome-filter sentence; a day the preview set aside for failing candidacy stays silent rather than claiming either, because those rows are still in the grid.
- `ResidualDisagreementText` and `HasResidualDisagreement` surface `Summary.ResidualDisagreement` in the page-level states row, so a residual that disagrees with live on-hand is stated on the page rather than only inside a surviving line's reason.

**Why**

Phase 14 of `tasks.md` (T114, T115, T116) found three promises only the page could keep. FR-049 requires the day reconciled and a copyable run id; `DayHeaderText` and `RunIdentifier` were computed on every load and bound nowhere, and the module had no clipboard call at all. FR-044 requires the cycle to state "line N of M together with accepted and skipped counts"; `AcceptedCount` and `SkippedCount` were incremented and bound by no view. FR-048 names "all lines already match" and "all lines skipped" as separate page-level states, and FR-024 requires a residual disagreement on the page — a skipped line was being described as one that "already matches", which is false, and the disagreement was rendered nowhere.

**Review correction**

The first cut of the all-skipped state keyed on `Outcome is Skipped`, which is set in two places: `Skip()` sets it with `State = SkippedForRun`, and the preview sets it for rows that fail candidacy with `State = Proposed`. A day whose every row could not be assessed therefore told the operator they had skipped it and sent them to reload, which would mark the same rows the same way again. The branch now keys on `SkippedForRun`, the only state `Skip()` writes, and such a day stays silent because those rows are visible in the grid. `ADayOfCandidacySkipsShouldNotClaimTheOperatorSkippedIt` pins it.

The tally test also asserted only the getters, so it passed with the change notifications removed; it now subscribes to `PropertyChanged` and asserts the cycle phrase is re-raised on both an accept and a skip.

A second review caught two defects in the XAML: the day label and its value carried the same `AutomationProperties.Name`, which both announced the same phrase twice and suppressed the date a screen reader would otherwise read from the TextBlock, and the residual-disagreement TextBlock had no `Visibility` binding, so an empty value still measured a full line and left a permanent gap on every page where the residual agrees. The value TextBlock now takes its name from its text, and the disagreement row collapses on `HasResidualDisagreement`.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — 0 warnings, 0 errors.
- Full suite: 1,351 passing, 264 skipped, 0 failed (was 1,344 passing).
- Reconciliation unit tests: 105 passing. `TheDaySummaryShouldCarryTheDayReconciledAndItsRunId` and `AFailedDayShouldClearTheDayAndTheRunIdTheStripShows` pin FR-049 for a loaded day and a failed one; `TheCycleShouldStateItsPositionTogetherWithTheAcceptedAndSkippedCounts` pins FR-044 by asserting the cycle phrase is re-raised on an accept and on a skip; `AnAllSkippedDayShouldSayItWasSkippedRatherThanThatItMatches` and `ADayOfCandidacySkipsShouldNotClaimTheOperatorSkippedIt` pin the two FR-048 states apart; `ADisagreeingResidualShouldBeStatedOnThePageNotOnlyInALineReason` and `AnAgreeingResidualShouldSayNothingOnThePage` pin FR-024. All seven assert behaviour the previous code did not have: the two state tests fail against the old `UpdateEmptyState`, and the rest need the properties this change introduces in order to compile.

**Not verified**

The three `x:Bind` additions are compiled but no test renders the page, so the bindings themselves are covered only by the build. The live Infor Visual validation (T100) and the shop-floor timing measurement remain the module's two documented manual residuals.

## 2026-11-13 — An accepted line leaves the grid, and its group leaves with it

**What changed**

- `ViewModel_ReconciliationMain.ApplyFilters` now drops every finding whose state is `Written` before it applies the outcome and text filters, so the grid only ever shows lines that are still open.
- No group bookkeeping was needed: `RebuildGroups` derives the headers from `VisibleFindings`, so a header disappears as soon as its last row is accepted or manually set.
- `UpdateEmptyState` gained the matching sentence for a finished day — "Every line saved for {date} is done." — and both `Accept` and `Skip` now refresh it, so an empty grid says why it is empty instead of looking like a failed load.

**Why**

Reported against 2026-11-13: after pressing **Accept** the row stayed on the page in its old amber/green state, so a reviewer could not tell at a glance which lines were still waiting. A line that has been written is done; the summary strip already counts it, and the pane clears because the selection moves to the next writable line.

**Verification**

- Reconciliation unit tests: 98 passing, up from 95. `AcceptShouldRemoveTheRowFromTheGrid`, `AcceptShouldRemoveTheGroup_WhenItsLastRowIsAccepted` and `AcceptShouldKeepTheGroup_WhenItsOtherRowsAreStillOpen` pin the three cases; all three fail against the previous code, which left the accepted row visible.

## 2026-11-13 — Extra material in the receiving location is not this group's surplus

**What changed**

- `Service_ReconciliationPreviewOrchestrator.DeriveRowFinding` now checks the saved-location-and-surplus case before it reports a failed bucket. When the row's saved location is the group's receiving location and the failing bucket is that same location with a positive remainder, the row reports `Unchanged` with the sentence "The material was received into {location} and no movement took it out, so the row stays where it is."
- Nothing else about the proof moved: a bucket that ran below zero still fails, and a bucket that received less than its rows still reports `Not Enough`.

**Why**

Reported against 2026-11-13. Part `MMC0000652`, PO 071776, three rows saved `S-00` totalling 37,990, was reported `Extra Surplus` because the `S-00` destination bucket counted 121,950 — all of it material `JKOLL` transferred into `S-00` from `V-B0-00 → V-B0-30 → V-F0-07` at 13:25, none of it this receipt. The rows were received into `S-00` and never left it, so the saved location already matches where the material is. The surplus belonged to another receipt and asked a person to review three lines that were already right.

**Verification**

- Reconciliation unit tests: 95 passing, up from 94. `PreviewDayAsync_ShouldLeaveTheRowsUnchanged_WhenMoreMaterialArrivedAtTheReceivingLocation` reproduces the reported shape — three `S-00` rows against a 121,950 movement into `S-00` — and fails against the previous code, which reported all three as `Extra Surplus`.

## 2026-11-13 — Every evidenced line names its move

**What changed**

- `Model_ReconciliationFinding`'s constructor now copies `LatestMovementAt` and `TransactionUserId` off the evidence bucket it is given, so **Moved by** and **Moved at** are filled for every line that has evidence.
- `Service_ReconciliationPreviewOrchestrator.CreateWritableFinding` no longer sets those two fields itself, because the constructor now does it for all outcomes.

**Why**

Reported against 2026-11-13 from the `MMC0000667` pane: **Moves 1** and the `RECV → V-C0-01` trail were there, but **Moved by** and **Moved at** were blank. Only `Updated` lines went through `CreateWritableFinding`, which was the single place those two fields were assigned, so a surplus or shortfall line — which carries the same bucket — showed no move at all.

**Verification**

- Reconciliation unit tests: 94 passing, up from 92. `FindingShouldNameTheMoveFromItsBucketEvenWhenTheLineIsNotWritable` fails against the previous code; `MovementTimeTextShouldBeEmptyWhenTheBucketCarriesNoTime` pins the no-time case so a blank stays blank instead of becoming `0001-01-01`.

## 2026-11-13 — Only transfers booked after the receipt count as evidence

**What changed**

- `Service_ReconciliationMovementSelector.Select` now drops any movement booked before the group's own receipt time before it runs the reachability walk. The receipt time is the earliest `ReceivedAt` stamp across the group's rows, so a group received at 13:20 cannot be credited with a transfer booked at 09:05.
- A movement whose posting stamp carries no time of day is never excluded on time alone: that stamp is the date-only fallback used when Infor Visual has no `CREATE_DATE`, and dropping it would lose evidence for the wrong reason.
- A group whose only movements are pre-receipt now resolves through the existing direct-receipt fallback, so material that stayed where it was received reports `Unchanged` instead of `NotFound`.
- The detail pane's scroll viewer disables horizontal scrolling rather than only hiding it, so the reason sentence wraps inside the pane. `Source` moved to its own full-width row, because "Derived from Infor Visual" does not fit a half-width cell.

**Why**

Reported against 2026-11-13. Part `MMC0000089` was reported `Extra Surplus`: the destination `WC` bucket counted 12,020 received against 5,970 of rows. The bucket was fed by transfers `MLAURIN` booked into `WC` earlier that day, before this material was received in, so the extra 6,050 was somebody else's move counted against these rows. A transfer that was already posted before the material arrived cannot be the transport of that material, so it is not evidence.

**Verification**

- `dotnet build MTM_Receiving_Application.csproj` succeeded with 0 warnings and 0 errors.
- Reconciliation selector tests: three added — a pre-receipt movement is rejected, a post-receipt movement is admitted, and a date-only movement survives the filter.

## 2026-11-13 — Matching lines are reachable through the outcome filter

**What changed**

- The outcome filter offers `Unchanged` like every other named outcome, so the lines the grid hides are one selection away. `Model_ReconciliationOutcomeFilterChoice.All` now builds its choices from all eight members of `Enum_ReconciliationOutcome` instead of excluding `Unchanged`.
- `ApplyFilters` keeps the working view as the reviewer needs it: with no outcome selected the grid shows every outcome except `Unchanged`, and with an outcome selected it shows exactly that outcome, `Unchanged` included. The text filter narrows either view as before.
- The all-match empty state now says how to see the lines it is describing: "Choose the Unchanged outcome to see them." The view model keeps the day it is showing so the sentence is recomputed when the outcome filter changes, and it is withdrawn once those lines are actually on screen.

**Why**

Decided with the operator on 2026-11-13: matching lines are for checking, not for working, so they must not appear in the default grid — but they must be reachable, and until now they were not. The selector's choices were built by excluding `Unchanged`, so a day whose receipts all matched rendered an empty grid with no way to ask why, and one of the eight outcomes FR-032 names could not be filtered at all (FR-043). Decision `D-13` is amended to record the rule as it now stands rather than the exclusion it used to state.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` succeeded with 0 warnings and 0 errors.
- Reconciliation unit tests: 89 passing, including the rewritten `OutcomeChoicesShouldOfferEveryNamedOutcomeFromThePinnedText`, `AGridShouldHideMatchingLinesUntilTheUnchangedFilterAsksForThem`, which asserts both halves of the rule — hidden with no filter, shown when `Unchanged` is chosen, hidden again when the filter clears — and `AnAllMatchingDayShouldPointAtTheFilterUntilTheFilterIsChosen`.

## 2026-11-12 — Grid hides matching lines; direct receipts adjudicate groups with no transfer

**What changed**

- The grid no longer shows a row whose saved location already matches where Infor Visual put the material. `ApplyFilters` drops `Unchanged` findings from the visible source, and `Model_ReconciliationOutcomeFilterChoice.All` no longer offers `Unchanged` as a filter, so the dropdown cannot select a line class the grid never renders.
- New query `18d_GetReceivingReceipts.sql` and `Dao_ReconciliationInforVisual.GetReceivingReceiptsAsync` read the receipts for a part that landed straight in a warehouse location. `ResolveDirectReceiptAsync` runs only when a group resolves no transfer, and replaces the flat `NotFound` with a receipt-based verdict.
- Four tests added: the receipt-matches-saved case, the receipt-elsewhere case, the no-evidence case, and the grid hiding a matching line.

**Why**

Reported against 2026-11-12. Part `MMF0008050`, PO 072689, saved `S-00`, was reported as `NotFound` with "No Infor Visual transfer was found", while Infor Visual held 3,499 in `S-00`. Verified against `MTMFG`: the part has **no transfer pair at all** on that day — it was received straight into `S-00` (`TRANSACTION_ID` 3,870,899, `TYPE='I'`, `CLASS='R'`, unpaired, PO-072689, 3,063 at 07:24:40). The pair queries can only speak for material that moved, so a direct receipt looked like no evidence. The receipt names the location the material reached, which is exactly what the group needs.

Hiding the matching lines is the same requirement seen from the other side: once a direct receipt resolves to `Unchanged`, the row still carried a verdict the reviewer did not need to read. The day summary still counts unchanged lines, so the check stays visible even though the row does not.

**Verification**

- Live `SELECT`-only checks against `MTMFG`: `18d` returns the `S-00` receipt for `MMF0008050`; the same day's receipts for `MMC0000659`, `MMC0000850` and `MMC0000871` all landed in `RECV`, and those parts do have transfer pairs, so the fallback does not fire for them.
- `dotnet build MTM_Receiving_Application.slnx` succeeded with 0 warnings and 0 errors.
- Reconciliation unit tests: 88 passing, up from 84. Full suite: 1,157 passing with the same 8 pre-existing `Module_ShipRec_Tools` failures that fail at a clean checkout of the commit before this work.
- Four existing view-model assertions were updated rather than dropped, because the hidden-line rule changes what they legitimately expect: the visible count, the filtered count, the group count, and the outcome-choice count.

## 2026-11-12 — Live Visual validation: reachability walk made bidirectional

**What changed**

- `Service_ReconciliationMovementSelector` now admits a movement when **either** its source or its destination location has already been reached. Previously only the source counted.
- Three selector tests added: the saved location is the destination, the chain is traced backwards from a saved destination to the origin, and a movement touching no known location is still rejected.

**Why**

A live run against Infor Visual reported part `23-12161-005` on 2026-11-12 as `NotFound` with the message "No Infor Visual transfer was found", while the part had in fact been transferred to six locations. Verified against `MTMFG` directly:

- `INVENTORY_TRANS` holds six reciprocal transfer pairs for the part on that day — `RECV` out to `V-B1-14` 12,000, `V-B3-22` 24,000, `V-B3-23` 24,000, `V-B3-25` 24,000, `V-B3-18` 23,754 and `RECV DESK` 246. They total 108,000, exactly the receipt `3871295`.
- Those transfer rows carry **no** purchase order, so the purchase-order branch of the reachability test could never admit them.
- The rows' saved locations were already the **destinations** the material reached, not the origin. Seeding the walk with destinations while only matching on the source rejected the very movements that delivered the material, so the group resolved zero movements and reported `NotFound`.

Tracing in either direction fixes this without loosening the filter: `RECV` enters the graph as the source, the bucket builder nets it to `-108,000` and drops it, and the six destinations remain — an exact fit for the group's six rows.

Two earlier hypotheses were investigated and disproved with live data, and no query was changed as a result:

- The pairing query's `src.TYPE = 'O' AND dst.TYPE = 'I'` filter is correct. On this database every transfer pair is recorded as an `O` row at the lower transaction id and an `I` row at the higher, both with positive quantity and both carrying `TRANSFER_TRANS_ID` back to the other leg. The filter returns all eight pairs for the part.
- `18a_GetTransferCandidatePairs.sql` was deleted during the investigation on the mistaken belief that the type filter was at fault. It was restored unchanged from `HEAD` once the live data disproved that.

**Verification**

- Live `SELECT`-only checks against `MTMFG` (read-only): transfer rows, purchase-order presence, pair count under the query's own filter, and `PART_LOCATION` balances. `PART_LOCATION` for the part reads `RECV DESK` 246, `V-B1-14` 12,000, `V-B3-18` 23,754, `V-B3-22` 24,000, `V-B3-23` 24,000, `V-B3-24` 24,000, `V-B3-25` 24,000, `V-N3-09` 14,500 and `WC` 25,737, matching the reported screen.
- `dotnet build MTM_Receiving_Application.slnx` succeeded with 0 warnings and 0 errors.
- Reconciliation unit tests: 84 passing, up from 81. With the destination branch reverted, the two new adjudicating tests both fail; the third passes either way, because it guards against over-inclusion rather than the defect.

## 2026-11-12 — Convergence close-out: failed-day reset, mixed-unit warning, header provider

**What changed**

- A day that fails to load now clears the whole page: the grouped grid source, the selected line, the destination field, the empty-state message, the line counters and the unresolved count go with the findings, the summary and the run identity. The reset runs through `ApplyFilters`, the same path a loaded day uses, so the flat and the grouped sources cannot drift apart. Before this, a failed day rendered the earlier day's rows under the new day's header, `AcceptCommand` could still write that stale line, and Needs Attention stayed enabled over a list the cleared findings reported as empty.
- The orchestrator logs FR-028's mixed-unit warning. A group holding more than one unit of measure writes one warning carrying the run id, the part, the day and the group identity. The unit still gates nothing and the group is previewed in full, so no verdict moves.
- The module's header title comes through `ReconciliationHeaderTitleProvider`. The launcher's view model is the provider the shell resolves from the page's `DataContext`, and the launcher heading binds to that provider instead of to its own literal. The working page's view model no longer carries a title literal of its own, so neither page writes the title itself.

**Why**

The failed-day branch cleared three of the page's eleven values, which left a screen describing one day while the header named another. The mixed unit was documented as a warning the module never issued. And the title provider existed but nothing could reach it, so the header came from a route-table string.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` succeeded with no warnings, and so did the test project build.
- Reconciliation unit tests: 76 passing. This entry corrects the convergence entry below, which recorded 72 where the suite already stood at 73. This pass adds three tests, the launcher's resolved header provider, the mixed-unit warning with and without a mixed group, and the empty-state reset after a failed day, and it extends the failed-day regression test to assert the grid source, the selection and the unresolved count as well as the run identity. With the reset reverted, the extended test fails on each of the three in turn.

## 2026-11-12 — Convergence pass: attribution, filters, binding modes and run identity

**What changed**

- The orchestrator attributes each run to the day's distinct non-empty Infor Visual users, so `Model_ReconciliationRun.VisualUserId` carries the summary attribution FR-049 names instead of staying empty. The working page shows it in the summary strip, fed through the view model.
- The page now binds the text and outcome filters the view model already honoured: a part-or-purchase-order box and an outcome selector whose choices take their text from `Converter_ReconciliationOutcomeText`, with an "All outcomes" line that clears the filter.
- Every `x:Bind` in the module's views carries an explicit mode, including the nine that omitted one.
- The orchestrator's retry lines and its failure reasons name the run id, the part, the day and the group rather than the run alone, so one failing group can be told apart from the rest of the day.
- `SC-004` and the live Visual validation are recorded in `Support-and-Fixes/Checks-and-Health.md` as outstanding manual checks that need the shop floor terminal and a live database.

**Why**

Each was a promise the spec makes that only the code could see: the attribution was never assigned, neither filter was reachable from the page, nine bindings were compiled without a stated mode, and a run with several groups could not say which one failed. An operator reads the page, not the view model.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — succeeded, no warnings.
- Reconciliation unit tests — 72 passing. This entry also corrects the extraction entry below, which recorded 63: the suite already stood at 68 when the previous convergence pass closed, and this pass added four tests (the filter choices, the filter round trip, the run's attribution, and the view model's display of it).

## 2026-11-12 — Receiving Validator extracted from Receiving

**What changed**

- Added `Module_Reconciliation` with its own models, data access, services, view models, views, converter, settings keys, navigation title provider and accent triple.
- Added `Module_Settings.Reconciliation` with the module's settings page.
- Added three stored procedures: `sp_Reconciliation_ReceivingRows_GetDay`, `sp_Reconciliation_DayActivity_GetRange` and `sp_Reconciliation_ReceivingLocation_Update`. The third is the single write surface between the two modules.
- Added `18c_GetLocationMovementAfterWindow.sql` and moved `18a` and `18b` under `Database/InforVisualScripts/Queries/Reconciliation/`, replacing the transaction-id direction heuristic with direction from `TYPE`.
- Split `Service_ReceivingLocationReconciliation` in Receiving: the entry-time recommendation stays with query 16, and every reconcile method is gone.
- Removed the Receiving reconciliation step, mode-selection card, review view model, review dialog, two models, the workflow host, the ignored-locations settings view, the help entries, and the two old settings keys.
- Deleted query 17 and its plumbing, and the superseded combined query 18.

**Why**

Location reconciliation belongs to its own module, writes only when the material is fully accounted for, and must not share code with Receiving.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — succeeded, no warnings.
- Reconciliation unit tests — 68 passing, including the `MMC0001000` reference case. (This line recorded 63; the count was wrong and is corrected here. See the convergence entry above for the current total.)
- Module boundary: no `Module_Reconciliation` file names `Module_Receiving`, and no Receiving or Receiving-settings file names `Module_Reconciliation`.
- Full suite: 1132 passing, 8 failing in `ViewModel_Tool_ReceivingAnalyticsAppTests`. Those failures are in the ShipRec Tools analytics feature, which this change does not touch, and they are not related to it.

## Boundary check result

Both source-level checks pass: no file under `Module_Reconciliation/` names `Module_Receiving`, and no file under `Module_Receiving/` or `Module_Settings.Receiving/` names `Module_Reconciliation`.

The whole-solution exclusion build the plan proposed cannot succeed, and that is a property of the repository rather than a defect in this change. Every module compiles into one assembly, so `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs` and `MainWindow.xaml.cs` reference both modules by design, which FR-061 and R-DI-01 require. Building with `Module_Reconciliation/**` excluded therefore fails only inside that shared wiring, and building with `Module_Receiving/**` excluded fails throughout the shell. The attempt was run and reverted; the tree builds clean afterwards.

**Outstanding**

- The live Infor Visual validation of `18a`, `18b` and `18c` against `MMC0001000` and `MMC0000650` has not been run; it needs a live connection.
- The non-writable rate on one live day has not been measured. That measurement decides whether the proof keeps the integer quantity or moves to the decimal weight quantity.

## 2026-11-12 — Review cycle admits only writable lines (FR-046)

**What changed**

- `ViewModel_ReconciliationMain.ReviewableFindings` now selects `Writable` lines only. It previously also admitted `Unresolved`, so a surplus or shortfall line with no proposal entered the review cycle, which FR-046 forbids: such a line cannot be pre-filled and belongs behind the Needs Attention action.
- The write service still accepts `Unresolved` lines with a `NotEnough` or `ExtraSurplus` outcome, because the Needs Attention window writes a hand-set location through that same path. Only the cycle's membership changed; the manual-resolution capability is untouched.

**Why**

An unresolved line carried an empty proposal, so the reviewer was advanced onto a line the module had already declined to answer, and the accept path for it skipped the re-proof that a writable line is subjected to. The Needs Attention window is the intended surface for those lines and is enabled whenever such a line exists, so nothing became unreachable.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — succeeded, 0 warnings, 0 errors.
- Reconciliation unit tests — 77 passing, 0 failing.
- `UnresolvedLinesShouldNotEnterTheCycleButShouldStayReachableAsNeedsAttention` fails against the previous predicate and passes against the current one, so the change is pinned by a test rather than by assertion.
- Three existing review tests encoded the old behaviour (`AcceptShouldWriteOnceAndAdvanceToTheNextUnresolvedLine`, the selection assertion in `SkipShouldCountWithoutWritingAnything`, and `CountsShouldSurviveAReload`, which needed a second writable line to exercise accept-then-skip) and were updated to the requirement.

## 2026-11-12 — Working page made readable

**What changed**

- The three date pickers that looked identical are now labelled: `Working day` on the day bar, and `From` / `To` inside a collapsed `Sweep a backlog` expander. The sweep is a once-a-week action and no longer competes with the day.
- The summary is a named sentence instead of a bare number strip: "39 lines · 30 updated · 0 already correct · 0 need attention · 9 not found · 0 skipped · 0 errors". All seven counts FR-049 requires stay visible; they are labelled rather than positional.
- Run provenance moved to one quiet line beneath it: cycle position, run id, Infor Visual user, duration.
- The grid gained Part / PO # / Qty column captions aligned over the rows, and each group header now carries its line count on the right.
- The detail pane was an unlabelled vertical dump of seventeen values. It is now a card of labelled fields in three groups: the part and its move (`Saved` -> `Visual says`), an outcome badge beside the one-sentence reason, then `PO / line`, `Load`, `Unit`, `Difference`, and an `EVIDENCE` block (moved by, moved at, moves, from, source). The action sits last: the destination field, an accent `Accept`, `Skip`, and the `Enter accepts · Escape skips` hint.
- A placeholder ("Select a line to see why it is here.") shows when nothing is selected, instead of a pane of empty values.
- Added `HasSelectedFinding`, `HasNoSelectedFinding`, `CyclePositionText` and `SummaryLineText` to the view model so the page needs no converters for state and no invented captions.

**Why**

The screenshot showed the page as a wall of unlabelled values: three indistinguishable date pickers, a fifteen-number strip, an unheadered grid, and a detail pane whose every line was a bare value. Nothing on it said what any number meant. The requirement content did not change; only its presentation.

**Verification**

- `dotnet build MTM_Receiving_Application.csproj` — 0 warnings, 0 errors.
- Reconciliation unit tests — 77 passing, 0 failing.
- Every binding remains a compiled binding with an explicit mode and every new control carries an accessible name (FR-051). The three apparent misses from a naive regex are nested `{StaticResource ...}` braces and all carry `Mode=OneWay`.

## 2026-11-12 — Fix day picker drifting backwards and a fabricated 00:00

**What changed**

- `SelectedDateOffset`, `SweepStartDateOffset` and `SweepEndDateOffset` now build their `DateTimeOffset` with the machine's local offset. They previously used `TimeSpan.Zero`, so a midnight date landed on the previous calendar day anywhere west of Greenwich: the picker showed the wrong day, and each `Date` push re-entered `DateChanged` and walked the day back another one until the page crashed. Proven by `SelectedDateOffsetShouldRoundTripToTheSameDayInLocalTime`, which fails against the old construction.
- `OnWorkingDayChanged` now ignores a `DateChanged` whose date already equals `SelectedDate`, so a programmatic push cannot re-enter the load. The sweep handlers got the same equality guard.
- The evidence pane's `Moved at` reads the real posting timestamp from `INVENTORY_TRANS.CREATE_DATE` (query `18b` now returns `MovementDateTime`), because `TRANSACTION_DATE` holds no time of day in this database. `TRANSACTION_DATE` still drives all date-window arithmetic, so no outcome changed.
- `MovementTimeText` shows only the date when Visual recorded no time of day, rather than inventing `00:00`.
- `RunDurationText` is suppressed below one second instead of printing `0:00`.
- The run identifier is no longer displayed; it remains in the log. The quiet line now reads cycle position, who moved the material in Infor Visual, and duration, and omits empty parts so no separator dangles.

**Why**

A date picker that silently changes the working day is a correctness problem, not a cosmetic one: every navigation moved backwards. The two time defects both showed a clock reading Visual never recorded.

**Verification**

- `dotnet build MTM_Receiving_Application.slnx` — 0 warnings, 0 errors.
- Reconciliation unit tests — 81 passing, 0 failing (4 added).
- The round-trip and both `MovementTimeText` cases fail against the previous code.

## 2026-12-01 - Private field naming

- Renamed 1 private field to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015)

- `xaml.spacing-scale`: 24 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `mvvm.thin-codebehind`: 2 finding(s) resolved.
- `naming.static-field-s`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.

## 2026-12-04 - False surplus and shortfall on direct-receipt groups

- Service_ReconciliationMovementSelector: a movement whose destination a row is saved in is now
  walked backwards only when that destination holds exactly one inbound transfer. A lane that
  collected a second skid from another source no longer credits the group with material it never
  received (MMC0000416: 4,660 from V-D0-06 into V-D0-09).
- Service_ReconciliationBucketBuilder: a receipt that landed straight in a stock location other
  than the receiving location now becomes a destination bucket carrying the receipt quantity, so a
  group whose material arrived by direct receipt can be proven (MMC0000746: 39,066 into
  V-B0-00). The orchestrator reads the group's receipts once per group and keeps only those on
  the group's own purchase order.
- View_ReconciliationMain / View_ReconciliationNeedsAttentionWindow: the attention window opens
  with the application window as its Win32 owner instead of OverlappedPresenter.IsModal, and the
  click handler reports a failure rather than letting it terminate the process.
- See Overview/Location-Reconciliation-Algorithm.md for the inbound source rule.