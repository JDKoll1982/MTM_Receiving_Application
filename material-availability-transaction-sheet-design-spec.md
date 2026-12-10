# Material Availability Transaction Sheet — Design & Construction Specification

## 1. Purpose & Workflow Reality

This document specifies how the final **Material Availability Transaction Sheet** was constructed, without tying the layout to any UI toolkit, print engine, or programming language.

The sheet supports one physical workflow:

1. Material arrives into a receiving staging area (`RECV`).
2. A floor worker prints the sheet, carries it on a clipboard, moves stock to storage, and writes down where it went.
3. Someone later keys those transfers into the system.

One operational fact drives almost every decision below: **roughly 99% of the time, every skid of a part goes to one location; roughly 1% of the time, a receipt splits across multiple locations.** Optimizing for rare 8-way splits wastes space on nearly every part, while omitting split space breaks the 1% case.

---

## 2. What Changed from the Legacy Sheet (and Why)

| Legacy element | Final design | Reason |
| --- | --- | --- |
| Left-hand info block beside an 8-column grid | Full-width metadata strip above a 2-column table | Gives handwritten locations room to breathe instead of squeezing text into narrow cells |
| Eight unlabeled `Qty 1–8` columns | `Location` (65% width) + `Qty` (35% width), 6 rows | Matches how moves are actually recorded: destination first, amount second |
| Outer band (`Part Number / Description / Quantity \| Coil Transfer Entries`) | Removed | Redundant once every card labels its own fields; also drops the coil-only wording |
| `SKIDS / PKGS 0` | Autofilled count from the receipt data | `0` looked like missing data or a broken count |
| Extra workflow columns (`Post`, `# of skids`) | Removed | Added visual noise without helping putaway or data entry |
| Extra lookup hints (home location, work order) | Removed | Cluttered the card; the sheet only needs what identifies the receipt |
| Lavender tint + heavy uniform borders | Cool light-gray header band + weighted rule hierarchy | Prints cleanly in grayscale and keeps ink from competing with handwriting |

---

## 3. Page Geometry & Print Budget

Target medium: **US Letter, portrait (8.5 × 11 in)**.

| Metric | Value | Notes |
| --- | --- | --- |
| Page margins | 0.30 in all sides (0.24 in bottom on screen preview) | Printable width is **7.90 in**; printable height is **10.40 in** |
| Cards per page | 4 | Raised from 5 on the floor's request, so each write-in row is tall enough to write in comfortably |
| Gap between cards | 7 pt (~0.10 in) | Separates parts without wasting vertical space |
| Screen presentation | Sheet centered on a muted backdrop with a subtle frame | Print output strips backdrop, frame, rounding, and shadow |
| Color preservation | Explicit print color preservation enabled | Prevents print drivers from washing out subtle header shading |

### Vertical budget check

Each card contains:

- One metadata strip (~34 pt)
- One table header row (~18 pt)
- Six blank write-in rows (6 × 20 pt = 120 pt)
- One `Total` footer row (~20 pt)
- Top and bottom borders (~3 pt)

That puts one card near **195 pt** (~2.71 in) if expanded, or tighter when line-height and padding compress. On a 10.40 in printable column, **5 cards is right at the ceiling**—any taller row height, wrapped description, or larger header pushes card 5 onto the next page.

---

## 4. Document Anatomy (Top to Bottom)

### 4.1 Document header

- Centered title: **Material Availability Transaction Sheet** (15.5 pt, bold, tight letter spacing).
- Centered subtitle directly underneath (8.6 pt):
  - **Warehouse Location:** `<location>` (for example, `RECV`)
  - Separator pipe (`|`) with 8 pt horizontal breathing room on each side
  - **Receipt Date Range:** `<date or range>` (for example, `12/10/2026`)
- Bottom rule: 2 pt solid teal (`#0B6157`) with 8 pt bottom padding and 9 pt space below.

Why it matters: if a page separates from the stack, the location and receipt window stay attached to the sheet.

### 4.2 Part card container

Each receipt item is one self-contained card:

- Never split a card across a page boundary.
- Outer border: 1.25 pt solid dark slate (`#263642`).
- Left accent rail: 3.5 pt solid teal (`#0B6157`).
- Corner radius: 5 pt, with inner backgrounds clipped cleanly to the border.
- Card background: pure white (`#FFFFFF`) so write-in areas stay high-contrast.

### 4.3 Card metadata strip

Placed **above** the write-in table, divided into four columns with a 10 pt gap, bottom-aligned baselines, padding of 5.5 pt top / 9 pt sides / 6 pt bottom, light cool-tint fill (`#F2F6F6`), and a 1.25 pt bottom border (`#263642`):

| Column | Width | Alignment | Label | Value styling | Overflow rule |
| --- | --- | --- | --- | --- | --- |
| 1 | 1.38 in | Left | `PART NUMBER` | 10.8 pt, bold, monospace, deep teal (`#0B4F47`) | Fits typical SKU lengths without wrapping |
| 2 | Remaining space | Left | `DESCRIPTION` | 8.7 pt, semibold, charcoal (`#1C2A35`) | Single line; truncate with ellipsis so card height never drifts |
| 3 | 0.95 in | Right | `QUANTITY` | 10 pt, bold, tabular numerals, near-black (`#102027`) | Format with thousands separators; no unit suffix needed |
| 4 | 0.85 in | Right | `SKIDS / PKGS` | 10 pt, bold, tabular numerals, near-black (`#102027`) | Autofilled count from source data |

Field labels use the same treatment everywhere: **6.4 pt, bold, uppercase, +0.06 em tracking, muted slate (`#4F6470`)**. Small tracked labels stay legible while keeping the eye on the values.

### 4.4 Write-in table

Fixed column widths (**65% `Location`**, **35% `Qty`**) prevent column drift from card to card.

1. **Header row**
   - Labels: `LOCATION` and `QTY` (7.2 pt, bold, uppercase, +0.05 em tracking, `#3C4F5C`).
   - Background: `#F9FBFB`.
   - Bottom border: 1 pt solid `#96A7B4`.
2. **Body rows (6 rows)**
   - Row height: 20 pt each.
   - Cell padding: 2 pt vertical, 9 pt horizontal.
   - Internal borders: 1 pt solid soft slate (`#CBD5DD`).
   - Alternating row fill: white on odd rows, very faint cool tint (`#FCFDFE`) on even rows.
   - All cells start empty—no placeholder text, no dotted guides, no checkboxes.
3. **Footer row (`Total`)**
   - Top border: 1.15 pt solid `#6C7F8E` to separate the sum from the entries.
   - Left cell: right-aligned `TOTAL` (7.5 pt, bold, uppercase, +0.05 em tracking, `#354754`) on `#F6F9F9`.
   - Right cell: 20 pt tall, pure white (`#FFFFFF`), empty write-in box.

### 4.5 Page footer

- Separated from the last card by 6 pt top margin, 4 pt top padding, and a 1 pt solid `#D5DFE7` rule.
- Two items on one horizontal line (8 pt, `#526473`):
  - Left: tool/module identifier (`ShipRec Tools · Stock & Supply`)
  - Right: `Page X of Y`

---

## 5. Visual System & Grayscale Resilience

Beauty on a shop-floor form comes from **restraint**, not decoration.

### Palette

| Role | Hex | Grayscale behavior |
| --- | --- | --- |
| Primary accent | `#0B6157` | Reads as a firm dark gray rail and rule |
| Part number ink | `#0B4F47` | Nearly black; high contrast |
| Primary text | `#102027` / `#16202A` | Crisp black |
| Muted labels | `#4F6470` / `#526473` | Medium-dark gray; still readable after copying |
| Card frame | `#263642` | Strong boundary between parts |
| Internal grid | `#CBD5DD` | Recedes behind ballpoint or marker ink |
| Header tint | `#F2F6F6` | Light gray band; minimal toner load |
| Zebra tint | `#FCFDFE` | Barely perceptible rhythm; never obscures ink |

### Typography rules

- **UI sans-serif** for titles, descriptions, and labels.
- **Monospace** for part numbers so `0`/`O` and `1`/`I`/`l` separate cleanly.
- **Tabular numerals** for `QUANTITY` and `SKIDS / PKGS` so digits align cleanly down the page.
- **Rule weight hierarchy** does the heavy lifting:
  1. Title rule and card left rail (heaviest)
  2. Card border and metadata divider (medium-strong)
  3. Table header and `Total` divider (medium)
  4. Blank-row gridlines (lightest)

---

## 6. How the Sheet Is Used on the Floor

- **Single-location move (99% case):** Write the destination bin in row 1 under `Location`. Leave `Qty` blank to mean "all of it," or copy the quantity if local habit prefers explicit numbers.
- **Split move (1% case):** Write one destination bin and amount per row (up to 6 drops inside the same card), then reconcile against `QUANTITY` in the `Total` box.

---

## 7. Data Contract & Edge Cases

Each sheet needs two header values (`warehouseLocation`, `receiptDateRange`) and an ordered list of items, each with:

- `partNumber` (string)
- `description` (string)
- `quantity` (number, formatted with grouping separators)
- `skidsOrPackages` (integer, autofilled)

Handle edge cases explicitly rather than letting layout absorb them:

| Edge case | Expected behavior |
| --- | --- |
| Long description | Truncate to one line so the 5-card page fit does not break |
| Missing skid/package count | Render blank or `—`, never a fabricated `0` |
| More than 6 split drops | Spill into a second card labeled `(cont.)` rather than shrinking row height |
| Non-multiple of 5 items | Leave trailing page space empty; do not stretch cards to fill the page |
| Multiple pages | Repeat the document header on every page and update `Page X of Y` accurately |

---

## 8. Step-by-Step Build Sequence

If you recreate this layout in any renderer, build it in this order:

1. **Lock page size and margins first.** Calculate printable height before styling anything.
2. **Build the document header and footer.** Confirm `Page X of Y` and header repetition across a 6+ item dataset.
3. **Build one card's outer frame and 4-column metadata strip.** Verify single-line description truncation and right-aligned tabular numbers.
4. **Attach the fixed 65/35 write-in table.** Add header, 6 empty rows, and the `Total` footer.
5. **Apply rule weights before color.** Make sure the hierarchy works in pure black and white first.
6. **Add the accent rail, header rule, and faint fills.** Keep fills light enough to survive a cheap laser printer.
7. **Print-test with real handwriting.** Check whether 20 pt rows fit the pen or marker used on the floor; if they feel tight, raise row height and drop from 5 cards per page to 4 instead of shrinking fonts.
