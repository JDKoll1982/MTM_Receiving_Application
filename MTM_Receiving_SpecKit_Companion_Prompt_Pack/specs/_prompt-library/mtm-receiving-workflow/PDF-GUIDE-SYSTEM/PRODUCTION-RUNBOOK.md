# Session 2 PDF Production Runbook

This runbook is mandatory for every workflow How-To PDF.

## Per-workflow source folder

Use the location established by the workflow inventory, normally:

```text
docs/user-guides/workflows/<module>/<workflow-slug>/
├── Workflow.md
├── guide.json
├── sections/
│   ├── 01-overview.json
│   ├── 02-procedure.json
│   └── 03-completion.json
├── images/
├── generated-outputs/
├── build/
│   ├── sections/
│   └── review/
├── How-To-<Workflow-Name>.pdf
└── PDF-Review-Record.md
```

The workflow `Workflow.md` remains the technical execution contract. The JSON is the PDF source content. Keep the two consistent.

## Populate content only from verified sources

- Derive prerequisites and exact user actions from `Workflow.md` and source trace.
- Use actual execution evidence for UI labels, messages, expected results, and screenshots.
- Use the central test-value inventory. Never make up values.
- Use only non-sensitive data in the PDF. If a value is sensitive, tell the reader which designated reference to consult without exposing it.
- Include enough detail for the intended employee to finish the task without requiring an AI agent.
- Do not include source-code paths, database schema details, SQL, MCP tool names, test suite internals, or debugging logs in the user-facing PDF.

## Build commands

Run from the repository root. The default canonical PDF system path is `docs/user-guides/pdf-system/`; use the exact location recorded by Session 1 if the repository already has an equivalent system:

```powershell
$pdfSystem = "docs/user-guides/pdf-system"
$workflow = "docs/user-guides/workflows/<module>/<workflow-slug>"

python -m pip install -r "$pdfSystem/requirements.txt"
python "$pdfSystem/scripts/validate_guide.py" --source $workflow
python "$pdfSystem/scripts/build_guide.py" --source $workflow --output-dir "$workflow/build" --all
python "$pdfSystem/scripts/quality_check.py" --pdf "$workflow/build/How-To-<ID>.pdf"
python "$pdfSystem/scripts/render_review.py" --pdf "$workflow/build/How-To-<ID>.pdf" --out-dir "$workflow/build/review" --dpi 180
```

Copy the accepted combined PDF to the required final filename in the workflow folder. Do not copy intermediate section PDFs into the published user-guide location unless explicitly required.

## AI review and correction

Inspect every rendered page. Edit JSON for content and builder code for layout. Rebuild and rerender after any change. Repeat until the PDF passes `QA-AND-RENDER-REVIEW.md`.

Create `PDF-Review-Record.md` with:

- Workflow ID and guide filename.
- Source JSON files and revision.
- Screenshot filenames reviewed.
- Build and validation commands/results.
- Render DPI and page count.
- Visual review findings.
- Corrections made.
- Final disposition (`Approved` or `Blocked`).
- Any unresolved issues.

Never mark `Approved` if an unresolved factual, privacy, layout, or screenshot issue remains.
