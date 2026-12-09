# Physical acceptance record

One row per **printer, driver and media combination**, not one per label. A label's LABELVIEW fallback is
retired only when the row covering the combination it actually prints on is signed off here **and** the
owner has accepted that label on paper. Until then the fallback stays offered by name, which is what
`LabelCatalog` records per label.

Nothing on this page is filled in by a test or by the application. It is a paper record: print the sheet,
look at it, write the date and the initials.

## What to check on every combination

| Check | Pass looks like |
| --- | --- |
| Correct tray | The sheet comes out of the tray the setup names, not the default one. |
| No clipped edges | The outermost rule and the revision stamp are whole on all four sides. |
| Readable text | The smallest line on the sheet is legible at arm's length. |
| Scannable bar code | Every bar code on the sheet scans with the shop's own scanner, at the distance an operator holds it. |
| Copy count | The number of copies printed is the number the setup holds, no more and no fewer. |
| Cut lines | Where the media is cut, the cut falls between tags and not through one. |

## The six labels and their media

| Label | Catalogue key | Sheet | What it prints as |
| --- | --- | --- | --- |
| Receiving | `Receiving` | 279.4 x 215.9 mm (11 x 8.5 in) | `normal labels` |
| Mini receiving | `ReceivingMini` | 152.4 x 101.6 mm (6 x 4 in) | `mini labels` |
| Master | `Master` | 279.4 x 215.9 mm (11 x 8.5 in) | `normal labels` |
| Dunnage | `Dunnage` | 279.4 x 215.9 mm (11 x 8.5 in) | `normal labels` |
| Mini dunnage | `DunnageMini` | 152.4 x 101.6 mm (6 x 4 in) | `mini labels` |
| Volvo | `Volvo` | 279.4 x 215.9 mm (11 x 8.5 in) | `normal labels` |

`Receiving` has no fallback to retire: it was the parity anchor for the whole change and its LABELVIEW path
went when the tag first printed from the application.

## Combinations still unanswered (open decision 5)

The review could not list these from the repository, so they must come from the owner before any fallback is
retired. Each becomes a row below once it is named.

| # | Unknown | Why it blocks retirement |
| --- | --- | --- |
| 1 | The receiving printer's model, driver, label stock, tray name and paper size | The receiving label is the anchor the others were checked against; its combination defines "correct tray" for all of them. |
| 2 | The Zebra mini-label printer's model, driver, stock, tray name and paper size | Both mini labels print as `mini labels`; without the stock named, cut lines and scannable bar codes cannot be judged. |
| 3 | The office paper printers' models, drivers and paper sizes | The five `normal print paper` surfaces print there, and each has its own tray and media. |
| 4 | Who signs off | The record needs a name, not a role, so a later reader knows whom to ask. |

## The record

Copy the block per combination. Leave `Signed off` empty until every check above passes on that
combination.

```
Combination:      <printer model> / <driver and version> / <label or paper stock> / <tray> / <paper size>
Print type:       normal labels | mini labels | normal print paper
Labels covered:   <catalogue keys>
Correct tray:     pass / fail  (observed:                    )
No clipped edges: pass / fail  (observed:                    )
Readable text:    pass / fail  (observed:                    )
Scannable barcode:pass / fail  (observed:                    )
Copy count:       pass / fail  (observed:                    )
Cut lines:        pass / fail  (observed:                    )
Printed by:                              Date:
Signed off by:                           Date:
Notes:
```

## Retirement rule

A label's `OffersLabelViewFallback` in `LabelCatalog` is set to `false` only when both of these exist:

1. a signed row above for the combination that label prints on, and
2. the owner's acceptance of that label's own rendering against the designer's.

Neither is implied by a green test suite. The tests prove the layout is what was decoded; this page proves
it lands correctly on real media.
