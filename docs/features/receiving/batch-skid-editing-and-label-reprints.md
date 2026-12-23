# Receiving Batch Selection and Label Reprints

Last Updated: 2026-12-22

This describes behaviour that is now in the app, written for receiving operators, warehouse staff, and
anyone who retags skids. The Batch Edit window was removed from Edit Mode on 2026-12-22, so rows are
still changed individually in the grid; the selection summary, reconciliation strip, batch report and
Reprint handoff remain available.

## Status

| Part of the feature | State |
| --- | --- |
| Select many skids, read the selection summary | Shipped |
| Reconciliation against the paperwork, with tolerance and acknowledgement | Shipped |
| Save and Finish, then Reprint filtered and ticked on the new batch | Shipped |
| Batch report with print and Save as PDF | Shipped |
| Heat / Lot as a reprint column and a search option | Shipped |
| Location as a reprint column and a search option | Shipped |
| 24-hour and 7-day recency filters | Shipped |
| Who queued an already-queued row, and when | Shipped |

## Why This Exists

The receiving app changes one skid at a time in the Edit Mode grid. The selection bar still brings
the selected rows together, so the operator can see the combined weight, compare it with the
paperwork, print a batch report, and hand the saved rows to Reprint without searching again.

Here is the request that prompted this work:

- Purchasing asked for 154,540 lb of `MMC000659` to be moved to `MMC000767`.
- The receipts behind it had been booked under the wrong material, across four deliveries on two days.
- The warehouse locations report for `MMC000659` listed seven locations.
- The instruction was to change the labels on three of those locations, in person, by hand.
- The person doing the work wrote on the sheet: *"There is supposed to be 154,540 lbs. I can only
  find 136,500 lbs. Feel free to check my math."*

That last line is the problem. The operator was changing permanent material identities while holding
an unresolved arithmetic problem in their head, with nothing in the app to help them check it.

## What Changes For You

| Today | After this change |
| --- | --- |
| No running total for a selection | A bar shows how many skids you picked and what they weigh |
| Nothing compares your selection to the paperwork | You enter the expected weight and the app tells you if it balances |
| Reprinting means searching again the next day | The batch you just saved is waiting for you, already filtered |
| No record of the saved batch | A printable report of the whole batch |

## Operator Flow

```text
Open Edit Mode
   |
   +-- Load Current Labels or History
   +-- Filter or search for the skids you need
   +-- Tick the skids in the batch
   +-- The selection bar shows the count and the total weight
   |
   +-- Have the paperwork handy?
   |      yes -> type the expected total and read the difference
   |      no  -> carry on
   |
   +-- Change the rows you need in the grid
   +-- Save and Finish writes the changes
   |
   +-- Print a report of the saved batch
   +-- Reprint just this batch: Print Batch queues the labels and opens them
```

## Selecting Several Skids At Once

- Tick the checkbox at the left of each row you want, or hold `Shift` and click to take a run of rows.
- Hold `Ctrl` and click to add or remove one row at a time.
- The checkbox in the column heading selects or clears the whole page.
- If you have filtered the list down, you are offered a second, explicit action to select every
  matching row, not just the ones on screen. The app never quietly selects rows you cannot see.
- Your selection survives paging to the next page and back.
- Rows belonging to another user stay hidden, exactly as they do today.

## Seeing What You Have Selected

As soon as you tick something, a bar appears above the list showing:

- How many skids you have selected.
- The combined weight or quantity.
- Which part numbers and locations are involved, so you can spot a stray row before you change it.
- The actions available for the selection.

A skid you have ticked is lightly shaded.

## Checking That The Weights Balance

This is the part that answers "feel free to check my math".

- Type the expected total from the transfer request into the selection bar.
- The app shows your selected total, the expected total, and the difference, with the sign.
- A small tolerance can be configured, so trivial rounding does not raise a warning.
- If the difference is larger than the tolerance, you get a plain warning and a required
  acknowledgement before the batch can be saved.

The app will never quietly adjust your expected figure to match what you found. If a batch does not
balance, it stays visibly out of balance, and that imbalance is carried onto the report.

## Changing The Selected Skids

Batch Edit was removed from Edit Mode on 2026-12-22. Change each row directly in the Edit Mode grid,
then press Save and Finish once for the batch.

## What The App Will Refuse To Do

- It will not guess or silently correct your expected total.
- It will not report labels as printed when they have only been queued.
- It will not quietly apply part of a batch. If some rows fail to save, you are told how many.

## Printing A Report Of The Batch

Once a batch is saved you can print a report containing:

- The batch reference, the date and time, and the operator.
- The saved part number for the batch.
- Every skid in the batch, with its location, heat or lot number, quantity, and part number.
- A reconciliation section showing the selected total, the expected total, the difference, and an
  explicit statement when it does not balance.
- A signature line for whoever physically re-labels and verifies the skids.

That signature line is deliberate. The original note said *"I will fix the system when completed"*,
which means a person is reconciling afterwards. They should have something to sign.

## Reprinting The Labels For One Batch

Reprinting already exists, and this work extends it rather than replacing it.

- After you save a batch, the Reprint Labels module already knows which skids you just changed, and
  opens on them, already selected. You do not go looking for them again.
- A batch filter narrows the page to the current batch, and `Clear batch filter` puts it back to
  ordinary date search.
- Heat / Lot and Location are available as columns and as search options. Location is shown, and
  Heat / Lot starts hidden until you add it from the column chooser.
- `Recently modified · 24h` and `Recently modified · 7d` narrow the grid to rows written in the last
  day or week, which is how you find a batch after the app has restarted.
- One button, **Print Batch**, does the whole run: it confirms what is about to be printed, queues
  the labels, and opens them. If some were already queued or some fail, you are told which, and can
  retry just those. An already-queued row names who queued it and when, and says whether that was
  this batch or an earlier run.

## Worked Example

What the attached transfer request turns into:

1. Edit Mode is filtered to the part number on the paperwork.
2. The three skids named on the locations report are ticked.
3. `154540` is typed as the expected total. The app immediately shows how the selection compares, and
   keeps showing the difference if it does not match.
4. Each skid's Part ID is changed from `MMC000659` to `MMC000767` in the grid.
5. Save and Finish writes the changes once.
6. A batch report is printed for the transfer paperwork.
7. Print Batch re-queues those three labels and opens them.

## What Is Not Included

- No change to how labels are actually printed. The label file and the printing station stay as they
  are.
- No automatic printing on save. Someone still has to press the button.
- No change to who can edit what. Skids created by another user remain hidden and untouchable.
- No change to Infor Visual. That system stays read-only.

## For More Detail

- `docs/specs/BatchReprint_Automation_Spec.md` — the handoff to Reprint Labels and the print flow.
- `Module_Receiving/Documentation/Changes-and-Decisions/Change-Log.md` — dated implementation notes.
