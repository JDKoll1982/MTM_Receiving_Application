# Receiving - By Receiver - Visual Refresh Image Prompt (v2)

Last Updated: 2026-12-04

Receiving - By Receiver is an MTM desktop page. This document holds one paste-ready Google
image-generation prompt that briefs the model on the page and hands it the styling decision; the
model returns a refreshed screen plus a table of what it changed. The generated image is a concept
reference for discussion - not an implementation spec, and not a substitute for the XAML. Its design
choices are the model's, not this repository's.

## How to use

1. Open Google AI Studio (or the Gemini app) and select the model in the settings table.
2. Attach the full-window screenshot of Receiving - By Receiver named below.
3. Paste the prompt in [The prompt](#the-prompt) exactly as written.
4. Gemini replies with the image plus a `Region | What changed | App anchor` table. Keep that table
   in the conversation, not in this document - it describes one generated result.
5. Steer the result with the follow-up edits instead of rewriting the main prompt.

## Generation settings

| Setting | Value |
| --- | --- |
| Model | `gemini-3-pro-image` |
| Mode | Image editing (text plus image input) |
| Aspect ratio | `16:9` - nearest supported value to the screenshot (1289 x 769) |
| Image size | `2K` |
| Reference image | Full-window screenshot of Receiving - By Receiver, 1289 x 769 |

## The prompt

```text
Using the attached screenshot of the "Receiving - By Receiver" page, produce a refreshed version of the same screen. It is a Windows 11 WinUI 3 desktop page, and you decide how to beautify it.

Context. This is a work surface for a shop-floor receiving clerk who scans it all day to find a receiver, its purchase order line, and how much is still outstanding. It has five regions: a shell header card holding the title "Receiving - By Receiver", a six-step rail numbered 1 to 6 captioned "Receivers" "Loads" "Weight/Qty" "Heat/Lot" "Package" "Review", and a user pill with an avatar badge, a name and an employee number; a toolbar row with "Search by receiver number", a page-size selector showing "50" captioned "Rows per page", and "Refresh"; a table card with the columns "Receiver Number", "PO #", "Line #", "Part Number", "Vendor", "Location Received to", "Qty Received", "Qty Ordered" and "Qty Remaining on Line" above fifteen data rows; a pager reading "Page 1 of 20" between two chevron buttons; and a footer bar with the tabs "Guided", "By Receiver" captioned "Default", "Manual", "Edit" and "Overlay", with a trash glyph and a help glyph at its right edge. Figures have to be easy to compare down a column.

Free to change. Surfaces, elevation, corner radii, spacing rhythm, separators, header treatment, column alignment, icon weight, type scale, and how much accent appears. Choose whatever makes this table easiest to scan.

Stay inside. Windows 11 Fluent, dark theme on Mica Alt, the Receiving teal accent #0B6157 with #4DB6AC for highlights as the only accent, a 4/8/12/16/24/32 spacing ladder, Segoe Fluent style glyphs at a single weight, and hairline borders instead of heavy shadows. Keep it flat: no glass, glow, gradient mesh, photography or 3D.

Preserve. Same layout grid, region order and aspect ratio; the same five regions; every label, receiver number, PO number, part number, vendor name, location code and quantity exactly as shown; no sections added, renamed, reordered or removed.

Change report. Reply in this order: first a markdown table headed "Region | What changed | App anchor" with one row for each of: shell header, toolbar row, table card, pager, footer bar - every region present, saying "unchanged" where you changed nothing; then one line naming anything you could not reproduce exactly; then the image. Do not summarise instead of the table and do not ask me a follow-up question.
```

The model owns the treatment. This document pins only what the page cannot lose: its regions, its
real strings, the Receiving accent, and the Fluent constraints above.

## What the prompt deliberately preserves

- The layout grid, region order, and 16:9 aspect ratio of the original screen.
- Every label, receiver number, PO number, part number, vendor name, location code and quantity,
  reproduced exactly as shown.
- The nine table columns in their original order.
- Five named regions, so the model's change table maps one-to-one onto the screen.
- One accent colour, taken from the Receiving module palette.

Everything else - surfaces, elevation, radii, rhythm, separators, alignment and type scale - is the
model's decision, written down in its change table rather than dictated here.

## Follow-up edit prompts

If the first reply is only the image, recover the report before editing anything:

```text
Do not change the image. Reply only with the table I asked for: columns "Region | What changed | App anchor", one row for each of shell header, toolbar row, table card, pager, footer bar. Include rows that did not change and say "unchanged" for those. Then one line naming anything you could not reproduce exactly.
```

Otherwise, use these one at a time, after the first result, and only when the named problem appears.
Name one region per follow-up; several changes in one turn usually loses one.

1. `Keep everything else exactly the same, but right-align the three quantity columns on the same axis in the table card.`
2. `Keep everything else exactly the same, but reduce the vertical gap between the toolbar row and the table card.`
3. `Do not change the input aspect ratio. Reproduce all text exactly as it appears.`

## Known risks for this screen

- Fifteen rows of small table type is the most likely place for digits to drift, so expect the
  unpreserved line to carry a few entries and retry with a second pass on the same model.
- The step rail and the footer tabs are where an accent can run away. If one floods with teal,
  correct that region alone with a follow-up.
- The employee name and number must stay generic in any regeneration - describe the pill, do not
  transcribe the person.

## Screen inventory

Every string below is transcribed from the screenshot and appears verbatim in the prompt. Styling is
delegated to the model; only these constraints are pinned.

| Region | Current content | Pinned constraint |
| --- | --- | --- |
| Shell header | "Receiving - By Receiver"; six numbered steps captioned "Receivers", "Loads", "Weight/Qty", "Heat/Lot", "Package", "Review"; user pill with avatar badge, name and employee number | One header card holding the title, the six-step rail and the user pill, in that order |
| Toolbar row | "Search by receiver number", "50", "Rows per page", "Refresh" with a refresh glyph | All three controls on one row with those captions |
| Table card | Columns "Receiver Number", "PO #", "Line #", "Part Number", "Vendor", "Location Received to", "Qty Received", "Qty Ordered", "Qty Remaining on Line"; fifteen rows | Nine columns in this order, fifteen rows, header strip stays part of the table |
| Pager | "<", "Page 1 of 20", ">" | One pager cluster under the table |
| Footer bar | "Guided", "By Receiver" with "Default" caption, "Manual", "Edit", "Overlay", trash glyph, help glyph | The tab row stays, with two glyph buttons at the right |

## Source

- Owning view: `Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml`
- Module accent: `#0B6157` with `#4DB6AC` highlight, from `Module_Core/Themes/ModuleAccentBrushes.xaml`
- Screenshot: full-window capture of Receiving - By Receiver, 1289 x 769
