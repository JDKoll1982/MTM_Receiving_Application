# Location Reconciliation Algorithm

Last Updated: 2026-12-30

This document replaced the Receiving reconciliation process note when the algorithm moved into its own module. The rules below are the algorithm; the day scope, the settings and the outcomes are the ones the Receiving Validator uses.

## What the algorithm does

- It loads one calendar day of receiving rows from the label queue and the history archive, and excludes reprint rows from the candidate set while counting them.
- It groups candidate rows by purchase order, part and receipt day. Two receipts of one purchase order and part on one day are one group; the same pair on two days is two groups; two different purchase orders of one part on one day are two groups.
- Rows without a purchase order are grouped by part, receipt day and vendor instead, and are never skipped for lacking a purchase order.
- It asks Infor Visual for the transfer movements of the group's part around the receipt day.
- Only the movements booked at or after the receipt time count. The receipt time is the earliest receipt stamp on the group's rows, so a transfer another user posted into the same location earlier in the day is not treated as transport of this material. A movement whose stamp carries no time of day is kept, because that is the date-only record Infor Visual writes when it has no create date.
- It follows chained moves forward from the group's receiving location, from the location each group receipt landed in, and from the purchase order evidence tied to the group's rows. Receipt locations seed the walk because a row can be saved to `RECV` while the material was actually received into another location and then transferred again. A movement into a location the group is already known to have reached is followed backwards only when that location holds exactly one inbound transfer, because a busy lane can collect unrelated skids from other sources and crediting those would invent a surplus. Because a row's saved location is often the destination the material already reached, that single-inbound step is what keeps an already-corrected day resolvable.
- When a transfer chain starts at a location that also received this group's material, that origin replaces the modal saved location as the receiving location for the residual check. Saved rows often sit at the destination they were already moved to, so the modal saved location can no longer be assumed to be the dock the receipt landed in.
- It collapses the movement graph into net destination buckets.
- When a single destination bucket is larger than the material this group received on its own day, the bucket is capped to the group's receipts for that day. A Visual transfer can combine material from more than one purchase order or receipt; the other groups' quantity must not be charged to these rows as surplus.
- A receipt that landed straight in a stock location other than the receiving location becomes a destination bucket of its own, carrying the receipt quantity. Such a receipt produces no transfer pair, so without it a location whose material arrived by direct receipt can never be proven and its rows report a false surplus or shortfall (LG-15).
- A receipt at a location that transferred material out is netted against those outbound transfers before it becomes a bucket. A dock that received material and forwarded all of it to the final location nets to zero and is not a destination; only any quantity still retained there stays a bucket.
- When a group resolves no transfer at all, it falls back to the day's receipts for that part: material received straight into its stock location never produces a transfer, and the receipt names the location the material reached. A row already saved against a receipt location is unchanged; a row saved elsewhere becomes a writable update to the receipt location when that location's receipt bucket exactly covers the row's quantity, and only an unmatched remainder stays `NotFound`.
- It hides a line whose saved location already matches from the grid, and does not offer that outcome in the filter, because such a line needs no review. The day summary still counts it.
- It allocates saved skids or tags deterministically. Rows are sorted by quantity descending, then load number, then load id. After saved-location binding, the allocator first searches for an exact assignment that fills every remaining destination bucket; the search tries exact fits first, then the smallest sufficient bucket, with latest transfer time and location id as tie-breakers. When a complete exact assignment exists it is used, preventing greedy packing from leaving false surplus. When none exists, the allocator falls back to the same deterministic exact-fit then best-fit greedy pass: for each row an exact fit wins, otherwise the smallest destination bucket that can still fully cover the row.
- It only proposes an update that the two-part quantity proof supports.
- It shows the transfer user from Infor Visual, never the current application session user.

## The date windows

- Movement discovery reads the receipt day plus and minus two days.
- Strict validation treats the receipt day and the receipt day plus one as inside the receipt.
- Both windows are settings. A sweep uses the same two values for every day it touches and never widens them.

## Chained move rule

- When material moves through staging, reconciliation targets the latest confirmed destination that still has net quantity after later outbound transfers are removed.
- Example: `RECV -> V-STAGE -> V-Z9-01` ends at `V-Z9-01` if the staging quantity is fully transferred onward.
- If a staging location keeps some quantity after onward transfers, that remaining net quantity stays eligible as a destination bucket.
- If the movement graph nets to zero or cannot support a full row quantity, the row stays unresolved for manual review.

## Inbound source rule

- A transfer is transport of this receipt only when it starts from a location the receipt is known to have reached.
- A destination a row is saved in is walked backwards to find its delivery, but only while that destination holds exactly one inbound transfer in the window. Once a lane has two inbound transfers, the ones that cannot be traced forward from the receiving location belong to different material and are ignored.
- Worked example, `MMC0000416` on 2026-12-04: 8,780 moved `RECV -> V-D0-09`, and another operator moved 4,660 from `V-D0-06` into `V-D0-09`. The 4,660 is not part of this receipt, so the destination bucket is 8,780 and the two rows resolve.
- Worked example, `MMC0000746` on 2026-12-04: 47,076 was received into `RECV` and split 7,888 to `V-B0-00` and 39,188 to `V-D0-05`, while a second receipt of 39,066 landed straight in `V-B0-00`. The direct receipt makes `V-B0-00` a destination of 46,954, so all eleven rows resolve with no attention needed.

## Direction rule

- Direction comes from the paired legs: the outbound leg is the source and the inbound leg is the destination. In this database the outbound leg is always the lower transaction id, and both legs point at each other, so the pair is resolved by transaction id rather than by a sign.
- Quantity is always positive. The sign is never inferred from the stored quantity, and never from transaction id ordering.

## Saved-location rule

- Before the general allocation pass, a row whose saved location is already a destination bucket with enough remaining quantity is bound there and reported unchanged.
- A row already corrected by an earlier run therefore reports as unchanged, and is never moved off a location the material genuinely reached.

## Partial move rule

- Reconciliation does not force every row into a new location.
- If the transfer evidence covers only part of the group, only the supported rows receive proposed destinations.
- Leftover rows stay unresolved and appear in the summary.

## The quantity proof

**Part one, the destination buckets.** Every bucket must be filled exactly by the rows bound to it.

- Less allocated than the bucket received means extra surplus.
- More allocated than the bucket received means not enough.
- A bucket that ran below zero inside the window fails regardless of the arithmetic.
- The exception is the group's own receiving location. Rows saved there were received into it and no movement took them out, so anything extra in that location came in on another receipt: those rows report `Unchanged` instead of `Extra Surplus`, whatever the size of the surplus.

**Part two, the source residual.** What is left in the receiving location is the group total minus what was allocated to destinations.

- It must equal the as-of balance at that location: today's on-hand minus the signed net movement at that location after the strict window.
- A disagreement leaves the rows that keep the receiving location unwritten, and is reported on the page and in the summary.
- A positive residual is legitimate stock, not a failure.

## Outcomes

- `Unchanged`: the saved location already matches where the material went, or the material stayed in the receiving location and the residual agrees.
- `Updated`: the row has a proven destination that differs from the saved location.
- `Extra Surplus`: the bucket received more than its rows account for. The raw difference is stated.
- `Not Enough`: the rows ask for more than the bucket received, or the destination ran negative, or the residual disagrees. The raw difference is stated.
- `NotFound`: no relevant Infor Visual transfer movement was found for the group. It is logged and counted, not surfaced for review.
- `Skipped`: the row was not a candidate, or the operator skipped it for this run.
- `Error`: the Visual call or the write failed.
- `Manually Set`: an operator supplied the destination by hand and the write succeeded.

There is no `Ambiguous` outcome and no `IgnoredBySettings` outcome. The surplus and shortfall pair replaces the first, and the ignored-locations list is gone.

## Worked example

For the five-skid `MMC0000650` example:

- Skids: `4500`, `5000`, `7500`, `4350`, `2000`
- Transfers from `RECV`: `12000 -> V-A0-01`, `5000 -> V-B0-01`, `6350 -> V-C0-01`
- Deterministic allocation produces: `4500 + 7500 -> V-A0-01`, `5000 -> V-B0-01`, `4350 + 2000 -> V-C0-01`

That result comes from sorting rows largest-first and finding an exact partition across the destination buckets. The same search resolves `MMC0000659` (21 rows totalling 76,668) into `3,140 + 3,480 = 6,620` for `WC` and the remaining 70,048 for `V-F0-07`; the previous greedy pass put 3,954 in `WC` and reported false surplus on both buckets.

## Reference case

`MMC0001000` is the automated reference: 50,000 received into `RECV`, transferred 5,000 to `SHIP`, 2,500 to `V-C0-01`, 500 to `R-04` and 1,000 to `R-05`. All four destination buckets are consumed to zero, 41,000 stays in `RECV` and reports unchanged, and the residual of 41,000 must equal the as-of balance there.
