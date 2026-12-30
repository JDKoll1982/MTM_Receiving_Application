# Decisions

Last Updated: 2026-12-30

## D-01 — The module boundary is a namespace rule, not a project reference

The repository compiles every module into one assembly, so there is no project reference to remove. The boundary is enforced by the module folder and namespace: no `using` of Receiving, no shared model, enum, constant, data access class, procedure name or settings key. It is verified by building with each module's folder excluded.

## D-02 — The residual is compared against an as-of balance

`CR_PART_LOCATION` is a live snapshot. Comparing a historical day's residual against today's on-hand would fail every day of a backlog sweep. The balance is therefore reconstructed as today's on-hand minus the signed net movement at that location after the strict window. For a same-day run the post-window movement is empty and the figure is exactly the live on-hand.

## D-03 — Saved locations are bound before general allocation

A row whose saved location is already a destination bucket with enough quantity left is bound there first and reported unchanged. Without this, today's allocate-then-compare order can move a row off a location the material genuinely reached.

## D-04 — Movement direction comes from the paired legs

The outbound leg is `TYPE='O'` and the inbound leg is `TYPE='I'`. The lower-id-is-source heuristic inverted source and destination whenever the out leg carried the higher id, which would have certified a wrong residual.

Revised during live validation, in two ways.

First, the two readings agree on this database: every transfer pair is an `O` row at the lower transaction id and an `I` row at the higher, both positive, both pointing at the other leg through `TRANSFER_TRANS_ID`. Direction is taken from the paired legs and the pair is resolved by transaction id, so it holds whichever leg carries the pointer; the id ordering is confirmed rather than assumed.

Second, and separately, the reachability test that admits movements only matched a movement's **source**. A row's saved location is frequently the destination the material already reached, and Visual transfer rows usually carry no purchase order, so that test admitted nothing and reported a part as not found while six transfers existed for it. The walk now matches either end and expands with both, so following the evidence backwards from a saved destination reaches the origin. Intermediate locations that forward everything net to zero and drop out of the buckets, so the widening does not create spurious destinations.

## D-05 — The proof reads the integer quantity

`quantity` is the field the proof compares; `weight_quantity` is carried for display only. The two are projected separately on the module's own row model, which is why switching the field is a behaviour change rather than a rename.

## D-06 — The grouping key carries the purchase order

The old part-and-date key merged two purchase orders of one part on one day, which would corrupt every bucket in the group. The key is purchase order, part and transaction date; receipts without a purchase order use part, date and vendor.

## D-07 — One navigation entry that opens a launcher page

The module appears once, in the Reporting group. That entry opens a launcher page built in the established mode-select style, which opens the working page. The launcher is where future modes appear without restructuring navigation.

## D-08 — The module ships `Documentation/`, not `docs/`

The documentation rule is binding and calls the folder a deliverable. Older modules keep their legacy `docs/` folders; this module starts from the required shape.

## D-09 — Any authenticated user may correct any row

No supervisor gate is applied. The review flow is unaffected either way, and the single write procedure is the one place a later role gate would be enforced, so nothing is designed out. The working default is recorded in the procedure's header.

## D-10 — The module owns its Visual data access

No data access class is shared between modules. The module's Visual DAO takes the connection string by constructor injection, repeats the read-only guard, and loads its own query files through the core query loader, which is a helper rather than a data access class.

## D-11 — One write procedure covers both row sources

Rows come from the label queue and the history archive. One procedure takes the row source, the row id, the destination and the operator, and reports the affected row count. A discriminant column keeps it one procedure rather than two.

## D-12 — The outcome type is `Enum_ReconciliationOutcome`

The spec calls the values outcomes and pins their display names, so the type noun follows the spec and the members follow the pinned names.

## Open measurement — the quantity field

The non-writable rate on one live day has not been measured. If weight-based parts diverge noticeably more than unit-count parts, reopening D-05 with the measured figure is the trigger to consider the decimal weight quantity instead of the integer.

## D-13 — A direct receipt is evidence, and a matching line is not shown

A part received straight into its stock location produces no transfer pair, so the movement queries cannot speak for it and a group would report that Infor Visual holds no evidence. Verified against `MTMFG`: part `MMF0008050` on 2026-11-12 has one unpaired receipt, `TYPE='I'`, `CLASS='R'`, into `S-00` for 3,063, and no transfer at all. The receipt is therefore read as its own evidence source, and only when a group resolves no transfer, so parts that moved keep their transfer-based verdict. The business logic lives in a service; the read goes through the module's own DAO and query (`18d`), as `R-DATA-04` requires.

`CLASS = 'R'` identifies a receipt. Transfer legs carry `CLASS = 'A'` and issue-to-work-centre rows carry `TYPE = 'O'` with `CLASS = 'I'`, so the class filter and the null transfer id together select receipts and nothing else.

A row whose saved location already matches where the material went is not listed in the grid, because it carries no decision for the reviewer and hiding it is what makes the reported `S-00` case read correctly. It is not made unreachable by that rule: the outcome filter offers `Unchanged` like every other named outcome, so the matching lines are one selection away, and the day summary counts them whether or not the filter is asking for them. Decided with the operator on 2026-11-13: matching lines are for checking, not for working, so they stay out of the default view and stay reachable through the filter.

## D-15 - Backwards movement walking requires an unambiguous delivery

A saved destination is a seed, not proof: the same lane can receive several skids, and only one of them came on this receipt. Backwards admission therefore requires the destination to hold exactly one inbound transfer in the window; everything else must be reachable forwards from the receiving location. This keeps an already-corrected day resolvable without letting a neighbouring move inflate the bucket.

## D-16 - A direct receipt is a destination

A receipt into a location other than the receiving location produces no transfer pair, so the movement graph cannot see it. The receipt itself carries the quantity and the location, and it is added as a destination bucket for the group's own purchase order only. Without this the rows that arrived that way reported a surplus at the lane and a shortfall at the receiving location.

## D-17 - The backlog sweep is removed

The module works one day at a time and the backlog sweep is no longer part of the working page. The single-day path already covers a day at a time, and the sweep added a second way to run the module without changing what a day sees. Removed the sweep partial, its controls, the completed-day marker and the sweep-only settings dependency. (2026-12-30)
