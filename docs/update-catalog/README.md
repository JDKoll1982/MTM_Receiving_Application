# MTM Receiving Application — Version 7.0.0 update catalog

**Reviewed draft · December 22, 2026**

This is the completed catalog's editable documentation directory, not the temporary installation kit. The PDF is designed for Receiving operators, material handlers, supervisors and office staff. Publication remains subject to release-owner approval.

## Read or review

- [Update catalog PDF](MTM_Receiving_Update_Catalog.pdf) — 25 US Letter pages, selectable text, linked overview and 32 bookmarks.
- [Markdown companion](MTM_Receiving_Update_Catalog.md) — equivalent text and 13 cropped, annotated application captures with descriptive alternative text.
- [Page contact sheet](renders/contact-sheet.png) and individual `renders/page-001.png` through `renders/page-025.png` — visual review at 144 dpi.
- [Editorial review](internal/editorial-review.md) and [current QA report](internal/qa-report.md) — internal only.

The 28 draft entries comprise 11 New, 15 Updated and 2 Removed. Twenty-seven entries cite audited commits; NEW-008 (version-status indicator) was documented from the working tree by the original agent and requires release confirmation. NEW-005 was updated on 2026-12-22 to remove Batch Edit after it was removed from Receiving Edit Mode; its Batch Edit capture was withdrawn. The 13 visuals are cropped, annotated captures from the running 6.0.0 and 7.0.0 applications, including before/after comparisons where applicable. On-screen example data is shown as captured; rollout confirmation and additional Git audit are not claimed by this editorial review.

## Install the reviewed replacement

The ZIP contains one root, `update-catalog/`, corresponding to the existing repository's `docs/update-catalog/`. Extract to a temporary directory outside the repo or inspect the archive in place, then compare it against the installed directory.

1. Verify the repository root with `git rev-parse --show-toplevel`, check Git status and read applicable AGENTS.md/Copilot instructions. Confirm that existing local edits will not be overwritten.
2. Merge the reviewed folder's contents into `docs/update-catalog/` (respect actual repository casing). Preserve unrelated user changes. The source, generator, generated outputs and QA records are a coordinated replacement.
3. Remove only obsolete catalog page renders (`page-018.png` through `page-025.png`) if they are from the original draft and still present. The builder also regenerates its own page PNG set. Do not delete unrelated files.
4. Run the rebuild and validation below; check Git diff and visual outputs. The original installed prompt under `.github/prompts/` is outside this exported folder and does not need to be replaced.
5. After verifying the permanent paths and successful QA, discard only your temporary extraction directory. The earlier `MTM_Receiving_Update_Catalog_Kit` staging folder was already reported removed by the original agent. Do **not** remove the permanent `docs/update-catalog/` folder. If staging still exists, follow the verified cleanup steps in [the original installation instructions](internal/original-kit-readme.md), not a wildcard deletion.

Do not deploy, write to live databases, send production prints/emails, commit or push as part of this documentation review.

## Rebuild from source

Python 3.10+ recommended. From the catalog directory (inside the repo or a standalone extracted archive):

```powershell
python -m pip install reportlab pymupdf pillow
python scripts/build_catalog.py
python scripts/validate_catalog.py
python -m unittest discover -s tests -v
```

For full pinned Git-range verification from repository root:

```powershell
python docs/update-catalog/scripts/validate_catalog.py --repo .
```

The latter requires the full pinned history; it compares the exact Git reachability range with the archived ledger. Standalone validation checks archived history and citations, not live Git. The build preserves the application capture PNGs and regenerates the PDF, Markdown, individual page PNGs and contact sheet. No Poppler or live application is needed for the catalog build.

Edit `data/catalog.json` for language, feature metadata, captions and alt text. Replace files under `images/` to update a capture; `kind: "diagram"` selects the optional schematic generator in `scripts/catalog_visuals.py`, while `kind: "capture"` preserves the supplied image. Edit `scripts/build_catalog.py` for the layout and pagination; included Lato fonts are under `mockup/fonts/`. Keep the evidence index consistent with IDs and titles. Do not change commit citations without rechecking the pinned source. Do not edit generated documents independently of the editable source.

## Pinned audit supplied by the original agent

- Branch: `024-database-full-snapshot-clone`
- Baseline: `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` — original 6.0.0 version bump, excluded from the post-release range.
- Target tip: `b4346af2aaae364ddbecc2d1535d888d3821a4c5`
- Archived inventory: 279 commits; one disposition for each commit.
- NEW-008: source/test record from working tree, not a commit-backed claim at the pinned tip.

The original agent's build/test reports and Git audit were preserved for provenance; this editorial pass checks consistency of the archived evidence and does not repeat those source, runtime or application tests. The sample mockup and original kit design references remain separate historical resources. The PDF is selectable and bookmarked but has not been certified as PDF/UA. All visuals are cropped, annotated captures from the running applications, not full-window screenshots.

## Directory structure

```text
update-catalog/
  data/catalog.json
  scripts/                       # builder, optional diagram source, validation, history and mockup
  images/                        # 13 cropped, annotated application captures
  renders/                       # 25 pages + contact sheet
  internal/                      # evidence, original records, current QA and review
  mockup/                        # original visual reference and font files/license
  references/
  templates/
  tests/
  MTM_Receiving_Update_Catalog.pdf
  MTM_Receiving_Update_Catalog.md
```

## Before publishing

Review the draft with workflow owners, confirm NEW-008 against the approved release (capture commit and test evidence as appropriate), confirm the pinned release cutoff, verify labels and paths on the approved test environment, and obtain publication approval. Keep the historical audit and user-facing document separate. 
