# About This Module

Last Updated: 2026-12-28

Prints the company's labels from inside the application, so a tag no longer depends on LABELVIEW being
installed, configured and licensed on the machine that is printing.

## What it is for

Today a workflow hands a `.lbl` file to LABELVIEW and lets that program print. This module draws the
same label itself: the sheet, the frames, the text, the rules, the logos and the bar codes are built in
code from the geometry and rules that were decoded out of the label file. The label file is not read at
run time — the module *is* the label.

## How it is organised

Every label is its own sub-module under `Labels\`, so one label can be corrected without touching
another:

| Sub-module | Label | Status |
| --- | --- | --- |
| `Labels\Receiving` | Expo - Receiving Label App ver 1.1 (11 x 8.5 landscape) | Printing |
| `Labels\RackLabel` | MTM Rack Label Ver. 1.1 (6 x 4 landscape) | Printing from the Print Labels page |
| `Labels\HomeLocation` | MTM Home Location Label (6 x 4 landscape) | Printing from the Print Labels page |
| `Labels\DieLocation` | MTM Die Location Label (6 x 4 landscape, single-die and multi-die layouts) | Printing from the Home Location Label page's Die Location tab |
| `Labels\Message` | MTM Message Label (6 x 4 landscape, redesigned from Misc - 6 x 9 Message ver. 1.0) | Printing from the Print Labels page's Utilities panel |
| `Labels\Raffle` | MTM Raffle Label (6 x 4 landscape, for dunnage loads whose type is Raffle) | Printing from the Non-Inventoried workflow's Mini Dunnage print |

The shared pieces are one drawing routine (`Helper_LabelPageRenderer`), bar-code encoders
(`Helper_Code128` and `Helper_Code39`), one print control and preview window
(`Control_Shared_PrintControl` and `View_Shared_PrintPreviewWindow`, both from `Module_Shared`) and one
facade (`IService_LabelPrinting`). A workflow calls the facade; it never builds a label or picks a
printer.

The Print Labels page (`View_LabelPrinting_OtherLabels`, route tag `OtherLabelsPage`) is the directory
for printable labels and documents. It shows five always-visible groups of graphical cards: Location
Labels, Saved & Reprint, and Reporting in the left column, and Analysis and Utilities in the right
column. At narrower page widths the same cards stack into one column in catalog order. Each card opens
one label, window, dialog, or document modal. Cards that depend on a queued label are disabled with a
tooltip naming why, matching the workflow gates. The group and card order is provided by two
presentation-only projections of the catalog panels so the original panel and item instances are
shared by the gated buttons and the dashboard.

The label buttons open the Reprint page through the main window's route navigation and open the shared
Saved Labels window fresh per use. The location buttons host the rack label page and the home/die
location page (with the requested tab selected) inside the Print Labels page, returning to the panels
through the header back action (`Back to Print Labels`).

The Reporting and ShipRec Tools buttons open simple modal dialogs with each tool's print inputs. On
Print, the dialog validates its inputs, loads the same data through the existing services and helpers,
and opens the shared print preview with the normal print paper type. The End of Day Report modal uses
the user's saved Reporting preview settings (row display mode and per-module columns and sort) instead
of adding preview controls. The MTM Rack Label validates every location against Infor Visual and prints
one label per number in a start-to-stop range, and the MTM Home Location Label prints one part number
and its home location per label. The home location page
resolves each part across the non-inventoried parts list and Infor Visual, validates its home location
with the rack label's own check, and saves a non-inventoried part's changed home location back to the
database. Its Show by Range boxes search the receiving app's saved home locations across a start-to-stop
rack range and add every match to the list. The same page's Die Location tab works strictly from Infor Visual: a part's `USER_1` field
names its die (`FGT#`), the die row's `USER_2` field is its location, and entries sharing a die location
are grouped onto one 6 x 4 label of up to four dies (single-die layout for one die, multi-die grid for
two to four). All three labels share the `mini-labels` print type with the other 6 x 4 inch labels, so
they use the same configured printer and print setup. The Utilities panel's Message Label
button opens a modal for Line 1, an optional Line 2, a bottom label choice (Attention or
PO Number) with its value, How Many, and a Box Count checkbox with a box name, plus a live
label preview like the location label pages. Send To (Vits Drive) and Send To (Expo Drive)
checkboxes fill Line 1 with `Send To` and Line 2 with the drive name, lock both lines and
the bottom label to Attention, and leave the attention text box available for entering who
it is for; the two options are mutually exclusive, and unchecking restores the previous
values. Line 1 containing `CO-` or `WO-` prints
`CO Number` or `Work Order Number` as its caption with the full number on Line 2; a single
line prints at full height. The tag header reads `MATERIAL TAG`. The box-count line prints
`{BoxName}: {n} of {total}` on each label. An Attention bottom line prints
`Attention: {text}`; a PO Number bottom line validates the PO against Infor Visual, prints
`PO Number: {PO}`, and adds `Vendor: {vendor}` when the PO exists.

A dunnage load whose type is `Raffle` prints the MTM Raffle Label instead of the miniature dunnage
tag, through the same Non-Inventoried Mini Dunnage workflow and `mini-labels` printer setup. The
raffle tag shows the item, quantity, PO number, who received it, the date and a footer stating no
inventory is required; it does not print the dunnage UDC lines. Its gift box graphic is
`Assets\RaffleGift.png`, the Apache-2.0 Android Emoji wrapped-gift image (Copyright © 2012 Google,
see `Assets\RaffleGift.LICENSE.txt`).

## How a label is printed

A print run opens a preview of the real pages, and the operator prints from there. The print dialog that
the preview opens is the printer's own, so the printer, the tray, the media, the duplex and the quality
can all be changed without leaving the screen, and the copy count is chosen in the same place.

Whatever was printed with is kept for that operator and that label, so the receiving tag and the mini
receiving tag each remember their own printer and tray, and a colleague's choices never appear on this
screen. The values are applied to the job only; the printer's stored defaults are never written.

Every page is fitted into the area the printer can actually mark. A tag whose frames reach the paper's
edge is shrunk just enough to fit and centred, so the last columns are not clipped by the driver's
unprintable margin. The label is never enlarged.

## How a label is described

A label is a page size in millimetres plus a list of elements. Each element carries its own frame in
millimetres from the sheet's top-left corner, which is exactly how the label file stores it, so a value
can be checked against the design without converting anything. Text carries a cap height rather than a
point size because the cap height is what the design was measured in.

## The lot marking

A tag whose part calls for a lot symbol carries it as one of its own elements, drawn in the blank gutter
the tag's artwork leaves: a filled circle ringed in black, the lot's shape inside it, the colour and
shape named underneath and an underlined "Lot Code" heading above. The mark is data, not a rule — the
caller supplies the shape, the fill colour and the caption — so this module never needs to know which
parts are marked or what the palette contains.

That replaced the separate overlay pass, which existed only because LABELVIEW could not print the symbol
itself. A tag now comes off the printer finished, and the overlay screen's cut-out card sheet is all
that is left of that feature.

## The marked layout

The label has two layouts for the ID block, and this module follows both. A tag that carries a lot
marking uses the design's narrow controls: its caption, part number and quantity block start to the
right of the marking gutter, so the circle never lands on the part number. Every other tag uses the wide
controls, which run the full width. The caption follows the same split — "Coil ID" for a marked coil,
"Standard ID" otherwise.

The scrap line comes from the part's `USER_8` field in Infor Visual, which the caller fills in before
printing; the label module only prints what it is given.

## What it does not do

- It does not read `.lbl` files. The layouts are code, written from the decoded label.
- It does not decide which parts need a lot marking, or what shape and colour a lot gets. The caller
  supplies the marking; the module only draws it.
- It does not print the RequiresLotMark alternate layout of the receiving label; the standard layout is
  what prints. The narrow twins are labelled in the receiving sub-module for the day they are needed.
- It does not write a printer's own defaults. Every choice made in the print dialog belongs to one job.
