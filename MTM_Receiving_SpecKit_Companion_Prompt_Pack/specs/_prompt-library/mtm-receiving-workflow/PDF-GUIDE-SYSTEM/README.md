# MTM How-To PDF Production System

This system turns a verified workflow guide into a repeatable, modular PDF. **All authored guide content lives in JSON.** The builder compiles each section to its own PDF, then assembles the sections into the final guide. The AI agent is responsible for content correctness and visual quality review.

## Design baseline

Follow the approved three-page sample design:

- Portrait US Letter pages.
- Navy header band with MTM brand mark and application name.
- White page body, navy headings, blue section labels, and restrained orange accents.
- Clean sans-serif typography, generous spacing, consistent cards, and quiet footer.
- Page 1: guide overview, purpose, prerequisites, and at-a-glance metadata.
- Middle pages: numbered, screenshot-led procedure steps.
- Final page(s): completion, verification, and troubleshooting.
- Do **not** add a standalone `02 / EXAMPLE VALUES` section. Put necessary values directly in the relevant step or prerequisite, and reference `Test-Run-Values` where appropriate.

The supplied builder approximates the approved sample style and keeps the content/layout separate. The future agent must extract the actual repository logo and set `brand.logo_path` to a clean PNG asset before final publication. If no approved image is available, the builder uses a visibly identified temporary MTM wordmark; a final guide build must not use that fallback.

## Files and contracts

Each guide folder contains:

```text
<workflow-folder>/
├── guide.json
├── sections/
│   ├── 01-overview.json
│   ├── 02-procedure.json
│   └── 03-completion.json
├── images/
│   └── <verified-winapp-captures>.png
├── generated-outputs/       # printed labels/docs; never used as guide screenshots
├── build/                   # temporary section PDFs, final PDF, renders
└── How-To-<Workflow>.pdf
```

- `guide.json` is the shared manifest: workflow identity, brand, page setup, status, section order, and output name.
- Each `sections/*.json` is the source of truth for one independently compilable PDF section.
- Screenshot paths are relative to the guide folder and must point to real WinApp MCP captures.
- The final combined PDF is assembled from the section PDFs. Do not hand-edit the compiled PDF as the primary source.

## Commands

From this `PDF-GUIDE-SYSTEM` directory:

```powershell
# Install the small, documented Python dependency set
python -m pip install -r requirements.txt

# Validate JSON, required content, image references, and final-build requirements
python scripts/validate_guide.py --source examples/receiving-transaction

# Build every section PDF and assemble the combined PDF
python scripts/build_guide.py --source examples/receiving-transaction --output-dir examples/receiving-transaction/build --all

# Rebuild only one section after editing its JSON
python scripts/build_guide.py --source examples/receiving-transaction --output-dir examples/receiving-transaction/build --section procedure

# Render every final PDF page to PNG and make a contact sheet for review
python scripts/render_review.py --pdf examples/receiving-transaction/build/How-To-REC-XXX.pdf --out-dir examples/receiving-transaction/build/review --dpi 180

# Run structural checks
python scripts/quality_check.py --pdf examples/receiving-transaction/build/How-To-REC-XXX.pdf --allow-review-markers

# Run tests
python -m unittest discover -s tests -v
```

On a Windows repo, copy this system into the location approved by the project prompt, then invoke scripts using the active Python environment. Paths in JSON use forward slashes for cross-platform compatibility.

## Independent section compilation

`--section overview`, `--section procedure`, or `--section completion` creates the section PDF on its own. `--all` creates all section PDFs and assembles them in `guide.json` order. The intermediate section PDFs are build artifacts; only the combined guide is the deliverable unless the maintainer explicitly asks to retain section exports.

Edit the JSON section file and rebuild when wording or content changes. Edit the builder/theme and tests when layout changes. Do not apply arbitrary PDF overlays to conceal a source-layout defect.

## Draft and final rules

A `review` or `draft` guide may show screenshot-slot placeholders and the temporary wordmark so the layout can be reviewed. A `final` guide is rejected unless:

- The official MTM logo asset exists and is used.
- Every required screenshot path resolves to a real image.
- All workflow steps and expected results were verified in the actual application.
- No draft labels, placeholder language, review notes, unresolved tokens, or invented values remain.
- The guide passes the visual review process in `QA-AND-RENDER-REVIEW.md`.

Never promote a draft to final merely by changing the status field.
