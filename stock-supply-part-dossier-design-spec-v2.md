# Stock & Supply Report (Part Dossier) — Design & Construction Specification (v2)

## 1. Purpose & Workflow Reality

This document specifies how the finalized **Stock & Supply Report (Part Dossier)** mockup is constructed, without tying the layout to any UI toolkit, print engine, or programming language.

The **Material Availability Transaction Sheet** is a write-on putaway form for staging moves out of `RECV`. The **Part Dossier** is its read-only counterpart for a search run on the Stock & Supply (Material Availability) board. Each part gets one card answering four questions in order:

1. **Position:** What is on hand, inbound, committed to runs, and net?
2. **Locations on hand:** Which warehouse, bin, and lot/tag hold stock right now?
3. **Inbound supply:** Which PO lines are open, from whom, and when are they due?
4. **Associated runs:** Which work orders or runs pull from this part, and when?

One operational fact shapes the page: **printed pages travel without the app.** A planner, buyer, or clerk hands a page to someone else, so search scope, active filters, units, and net-coverage math must stand on their own.

---

## 2. What Improved Over a Raw Board Dump (and Why)

| Raw board dump behavior | Final Part Dossier design | Reason |
| --- | --- | --- |
| Search filters omitted from printout | Query, warehouse scope, and visibility filter in the top header | Explains why parts appear and why zero-quantity bins are absent |
| Totals mixed into prose or repeated headers | 4-cell rollup strip (`ON HAND`, `INBOUND`, `ASSOCIATED RUNS`, `NET`) | Separates summary math from line-item detail |
| Unstated `Net` formula | Explicit label: `NET (OH + IN − RUNS)` | Removes doubt about whether open POs count toward coverage |
| Full-width stacking for short child lists | Side-by-side `Locations on hand` and `Inbound supply`; full-width `Associated runs` below | Keeps short lists compact while giving run rows wider breathing room |
| Color-only shortage callouts | Bold weight + double underline on negative net | Survives black-and-white laser printing and copying |
| Keeping a whole part glued together | Keep headers with content and rows intact, never whole multi-table cards | Avoids half-blank pages when one part has 25+ bins |

---

## 3. Page Geometry & Print Budget

Target medium: **US Letter, portrait (8.5 × 11 in)**.

| Metric | Value | Notes |
| --- | --- | --- |
| Page margins | 0.35 in on all four sides | Printable width is **7.80 in**; printable height is **10.30 in** |
| Parts per page | Content-driven (typically 2–3) | Determined by row counts rather than fixed card slots |
| Gap between part cards | 14 pt | Separates parts clearly without inflating page count |
| Middle split | Two equal columns (50% / 50%) with a 10 pt center gutter | Each table gets ~3.75 in after card padding |
| Gap above `Associated runs` | 8 pt | Separates the paired tables from the full-width lower table |
| Screen presentation | Sheet centered on a muted backdrop (`#E9EEF2`) with border, 6 pt radius, and shadow | Print output strips backdrop, outer frame, radius, and shadow |
| Color preservation | Explicit print color preservation enabled | Stops print drivers from stripping light band fills |

### Variable-height pacing rule

Never force a fixed part count per page. Keep a card header with its rollup strip, keep each subheading with its table header and first row, and keep individual rows intact. When a long table crosses a page break, repeat the part identifier as `<PART NUMBER> (cont.)` at the top of the next page.

---

## 4. Document Anatomy (Top to Bottom)

### 4.1 Document header

Two-zone horizontal bar aligned to the bottom baseline, with a 12 pt gap between zones, 7 pt bottom padding, 11 pt margin below, and a **2 pt solid teal bottom rule (`#0B6157`)**:

- **Left zone**
  - Title: **Stock & Supply Report** (15 pt, bold, `-0.015 em` tracking, `#102027`).
  - Search line (8.4 pt, `#425464`, `3 pt` top margin):
    - **Search:** monospace query token
    - Pipe separator (`|`) with `7 pt` horizontal margin on each side (`#9AAAB8`)
    - **Scope:** warehouse filter
    - Pipe separator (`|`)
    - **Filter:** active visibility rule (for example, `Hide 0-qty bins`)
- **Right zone** (right-aligned, non-wrapping, 8.2 pt, `#4F6470`, tabular numerals)
  - Line 1: print timestamp (`YYYY-MM-DD HH:MM`)
  - Line 2: item count (`1 part` or `N parts`)

Repeat a compact header (title, search token, timestamp) on continuation pages so detached sheets keep their scope.

### 4.2 Part card frame

Each part is one framed container matching the transaction sheet family:

- Border: `1.25 pt` solid dark slate (`#263642`).
- Left accent rail: `3.5 pt` solid teal (`#0B6157`).
- Corner radius: `5 pt`, with inner band fills clipped cleanly to the frame.
- Background: pure white (`#FFFFFF`).
- Do not lock the entire card onto one page.

### 4.3 Part identity band

Full-width top band inside the card: `6 pt` vertical / `9 pt` horizontal padding, `#F2F6F6` fill, `1.25 pt` bottom rule (`#263642`), bottom-aligned baseline with a `12 pt` gap:

- **Left:** monospace part number (`11 pt`, bold, `-0.01 em` tracking, `#0B4F47`) followed `8 pt` to the right by the description (`8.8 pt`, semibold, `#1C2A35`). Allow long descriptions to wrap rather than clipping dimensions or alloy specs.
- **Right:** non-wrapping metadata (`8 pt`, `#4F6470`, tabular numerals): `UOM: <unit>`, centered dot separator (`5 pt` margin each side), and `1 location` or `N locations`.

### 4.4 Four-cell rollup strip

Directly below the identity band: four equal columns separated by `1 pt` vertical rules (`#CBD5DD`), closed at the bottom by a `1 pt` rule (`#96A7B4`), on `#FFFFFF`. Each cell has `5.5 pt` vertical and `9 pt` horizontal padding:

| Cell | Uppercase label | Value format | Negative-value emphasis |
| --- | --- | --- | --- |
| 1 | `ON HAND` | Grouping separators | None |
| 2 | `INBOUND` | Grouping separators | None |
| 3 | `ASSOCIATED RUNS` | Grouping separators | None |
| 4 | `NET (OH + IN − RUNS)` | Explicit `+`, `0`, or true minus (`−`, U+2212) | Bold + double underline when `< 0` |

- Labels: `6.4 pt`, bold, uppercase, `+0.06 em` tracking, `#4F6470`.
- Values: `10.8 pt`, bold, left-aligned inside each cell, tabular numerals, `#102027`, `1 pt` top margin.
- Compute all four values once when freezing the snapshot. Never re-sum inside the layout layer.

### 4.5 Card body and shared table grammar

Wrap the three tables in a `9 pt` padded interior. All three tables share one grammar (`8.3 pt` body text, fixed column widths):

- **Section subheading:** `7.2 pt`, bold, uppercase, `+0.06 em` tracking, `#4F6470`, `4 pt` bottom margin, kept attached to its table.
- **Header row:** `7 pt`, bold, uppercase, `+0.05 em` tracking, `#3C4F5C`, `#F9FBFB` fill, `3 pt` vertical / `6 pt` horizontal padding, `1 pt` bottom rule (`#96A7B4`).
- **Data rows:** `3.5 pt` vertical / `6 pt` horizontal padding, top-aligned cells, `1 pt` bottom rule (`#DCE4EA`), kept intact across page breaks.
- **Footer total row:** `1.15 pt` top rule (`#6C7F8E`), no bottom rule, `#F6F9F9` fill, `3.5 pt` vertical / `6 pt` horizontal padding. Label cell is right-aligned (`7.3 pt`, bold, uppercase, `+0.04 em` tracking, `#354754`); total value is bold `#102027`, right-aligned, tabular numerals.
- **Empty state:** one italic muted row (`#526473`) spanning all columns, with the footer total omitted.

### 4.6 Paired middle tables

Placed in two equal columns with a `10 pt` gutter:

#### Locations on hand

| Column | Width | Alignment | Format |
| --- | --- | --- | --- |
| `Whse` | 18% | Left | Short warehouse code |
| `Location` | 32% | Left | Monospace bin code |
| `Lot / Tag` | 28% | Left | Monospace lot/tag, or `—` |
| `Qty` | 22% | Right | Tabular numerals with grouping separators |

- Footer label: `Total on hand` (columns 1–3 merged).
- Sort order: warehouse, then location code, then lot/tag.
- Empty state text: `No on-hand locations.`

#### Inbound supply

| Column | Width | Alignment | Format |
| --- | --- | --- | --- |
| `Due` | 17% | Left | Monospace `MM-DD` (add year if outside current year) |
| `Document` | 33% | Left | Monospace PO and line (`PO-10482 / 1`) |
| `Vendor` | 30% | Left | Single-line truncated vendor name |
| `Open` | 20% | Right | Tabular numerals with grouping separators |

- Footer label: `Total inbound` (columns 1–3 merged).
- Sort order: earliest due date first, then document/line.
- Empty state text: `No open inbound supply.`

### 4.7 Full-width lower table (`Associated runs`)

Placed `8 pt` below the paired tables:

| Column | Width | Alignment | Format |
| --- | --- | --- | --- |
| `Run / WO` | 18% | Left | Monospace work order or run ID |
| `Parent part` | 20% | Left | Monospace parent SKU |
| `Status` | 16% | Left | Plain text (`Released`, `Firmed`, etc.) |
| `Need date` | 16% | Left | Monospace `MM-DD` |
| `Balance` | 30% | Right | Tabular numerals with grouping separators |

- Footer label: `Total run demand` (columns 1–4 merged).
- Sort order: earliest need date first, then run ID.
- Empty state text: `No associated runs.`
- Optional extra work-order fields: do not add columns past 5. Stack optional details in the first cell directly beneath `Run / WO` in UI sans-serif, `7.6 pt`, `#526473`, `1 pt` top margin (for example, `Op 20 · Press 4`).

### 4.8 Page footer

Separated from the last card by `6 pt` top margin, `4 pt` top padding, and a `1 pt` solid `#D5DFE7` rule (`8 pt`, `#526473`):

- Left: `ShipRec Tools · Stock & Supply`
- Right: `Page X of Y`

---

## 5. Visual System & Grayscale Resilience

Both printouts share one token set so the board feels cohesive on screen and on paper.

### Palette

| Role | Hex | Grayscale behavior |
| --- | --- | --- |
| Primary accent | `#0B6157` | Firm dark gray header rule and card rail |
| Part number ink | `#0B4F47` | Near-black; high contrast |
| Primary text | `#102027` / `#16202A` | Crisp black |
| Secondary header text | `#425464` | Dark slate; legible after copying |
| Muted labels & footers | `#4F6470` / `#526473` | Medium-dark gray |
| Card frame & identity divider | `#263642` | Strong boundary between parts |
| Table header & total dividers | `#6C7F8E` / `#96A7B4` | Stronger than data rows |
| Rollup dividers | `#CBD5DD` | Clean cell separation |
| Data row dividers | `#DCE4EA` | Light rhythm without clutter |
| Identity band fill | `#F2F6F6` | Light gray band; low toner cost |
| Table header & total fill | `#F9FBFB` / `#F6F9F9` | Subtle structural anchoring |

### Typography & rule hierarchy

- **UI sans-serif** (`9.2 pt / 1.3`) for titles, descriptions, vendors, statuses, secondary run details, and labels.
- **Monospace** for part numbers, bins, lots/tags, PO documents, run IDs, parent parts, and short dates so `0`/`O` and `1`/`I`/`l` stay distinct.
- **Tabular numerals** in every quantity cell, rollup value, and metadata count.
- **Rule weights carry structure before color:**
  1. Document header rule and card left rail (heaviest)
  2. Card frame and identity-band divider (medium-strong)
  3. Table header, rollup bottom, and footer total dividers (medium)
  4. Data-row dividers (lightest)

---

## 6. Data Contract & Snapshot Isolation

Freeze an immutable snapshot when print preview opens so background board refreshes cannot change totals or child rows mid-render.

### Document fields

- `searchQuery` (string)
- `warehouseScope` (string)
- `activeFilters` (list of strings)
- `printedAt` (timestamp)

### Per-part fields

- `partNumber` (string)
- `description` (string)
- `unitOfMeasure` (string)
- `rollup`: `onHand`, `inbound`, `associatedRuns`, `net`
- `locations`: list of `{ warehouse, location, lotOrTag, quantity }`
- `inboundSupply`: list of `{ dueDate, documentRef, vendorName, openQuantity }`
- `associatedRuns`: list of `{ runId, parentPart, status, needDate, balanceQuantity, extraDetail }`

---

## 7. Edge Cases

| Edge case | Expected behavior |
| --- | --- |
| Zero open POs or zero runs | Show one italic muted row; suppress that table's footer total |
| Zero on-hand bins | Show `No on-hand locations.`, `0 locations` in the identity band, and `0` in `ON HAND` |
| Long vendor name | Truncate to one line with ellipsis so `Due`, `Document`, and `Open` keep their widths |
| 25+ locations on one part | Break between rows; repeat `<PART NUMBER> (cont.)` at the top of the next page |
| Optional work-order fields enabled | Place them on the `7.6 pt` secondary line under `Run / WO` instead of adding narrow columns |
| Mixed units of measure across parts | Never convert silently; print each part's own `UOM` in its identity band |
| Hidden zero-qty bins on screen | Echo that filter in the header and exclude those rows from the snapshot |
| Large search result (7+ parts) | Offer a landscape triage view first, or warn before printing a tall dossier stack |

---

## 8. Step-by-Step Build Sequence

If you recreate this layout in any renderer, build it in this order:

1. **Freeze the snapshot first.** Copy search metadata, rollup totals, and sorted child lists before measuring pages.
2. **Lock page geometry and continuation behavior.** Test a 30-row location list first so `(cont.)` breaks work before polishing.
3. **Build the two-zone header and footer.** Confirm scope, filters, timestamp, count, and `Page X of Y`.
4. **Build the identity band and 4-cell rollup strip.** Verify `UOM`, bin count pluralization, explicit `+`/`−` signs, and double-underlined negative net.
5. **Build the three tables from one shared style grammar.** Place `Locations on hand` and `Inbound supply` side by side with a `10 pt` gutter; place `Associated runs` full width `8 pt` below.
6. **Wire empty states, footer suppression, and `extraDetail`.** Verify cards with missing POs or missing runs stay tight without shrinking numeric columns.
7. **Print-test in grayscale.** Confirm shortage emphasis, section boundaries, and muted labels stay legible on plain office paper.
