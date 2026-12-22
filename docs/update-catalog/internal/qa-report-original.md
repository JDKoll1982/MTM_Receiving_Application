# QA report

Date: 2026-12-22
Catalog: `MTM_Receiving_Update_Catalog.pdf` (draft), `MTM_Receiving_Update_Catalog.md`
Pages: 25 US Letter portrait pages
Rendered pages: 25 at 144 dpi (`renders/page-001.png`–`page-025.png`) plus `renders/contact-sheet.png`

## Data checks

- [x] `data/catalog.json` schema fields present for all 28 features.
- [x] Unique feature IDs; counts computed from JSON: New 11, Updated 15, Removed 2.
- [x] Every evidence commit exists in Git and lies in the 279-commit audited range.
- [x] `commit-ledger.jsonl` has exactly 279 unique SHAs matching `history.json`; no `needs-review`.
- [x] Added-then-removed changes excluded from publication (`internal/exclusions.md`).
- [x] Both net removals verified against baseline and tip files: Scanner History tab/page and Receiving Label Overlay window/services.
- [x] No raw internal paths, credentials or production data in the reader-facing PDF or Markdown.

## PDF and layout checks

- [x] PDF opens, US Letter, embedded Lato fonts, selectable text, 31 bookmarks/outline entries.
- [x] All 28 feature IDs and titles found by text extraction.
- [x] Version and span text present: “Version 7.0.0”, “Changes since version 6.0.0”.
- [x] No unresolved placeholders or staging-folder references.
- [x] Text-bounds scan found no content beyond margins; header/footer text outside content frame is intentional.
- [x] All 25 rendered pages present at 1224 x 1584; contact sheet reviewed for clipping/overlap and key pages inspected individually (cover, feature cards, both Removed pages, illustrations).
- [x] Category colors and headings label every category (not color alone); body text is 11–13 pt.

## Content checks

- [x] Category counts in overview equal JSON counts.
- [x] Action-required items (two removed views) appear on the overview and their own pages.
- [x] Every New/Updated/Removed item shows before/now where relevant, benefit, location and action.
- [x] Unavailable runtime capture disclosed; illustrations explicitly say “Illustration, not a screenshot”.
- [x] No claim of deployment, live verification, or data deletion.

## Known limitations

- Draft for review; publication approval pending.
- No live UI screenshots; runtime verification was source/test-based because production endpoints were not used.
- Tagged PDF accessibility was not implemented; Markdown companion provides accessible text.
