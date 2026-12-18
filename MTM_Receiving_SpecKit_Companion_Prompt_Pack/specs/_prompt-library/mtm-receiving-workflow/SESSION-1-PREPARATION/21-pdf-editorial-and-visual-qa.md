# Feature input: MTM How-To writing standards and mandatory rendered-page review

Read `../00-SHARED-CONTEXT.md`, `../PDF-GUIDE-SYSTEM/STYLE-GUIDE.md`, `DESIGN-SPEC.md`, `QA-AND-RENDER-REVIEW.md`, and `PRODUCTION-RUNBOOK.md`.

## Outcome

Implement consistent user-facing How-To language and a documented, repeatable visual QA workflow. The actual content for future guides must be reviewed against verified workflow evidence; this feature establishes the standard and tooling only.

## Requirements

1. Add the writing standard to the repository documentation/skill location selected for the PDF system. Do not duplicate a conflicting generic writing guide; link to the canonical standard.
2. Require direct imperative instructions, exact UI labels, consistent verbs, sentence case, short active sentences, precise observable outcomes, and safe troubleshooting.
3. Explicitly prohibit a standalone `02 / EXAMPLE VALUES` section. Include only required verified values inline within prerequisites or relevant procedure steps, and avoid exposing sensitive production-derived data.
4. Separate user-facing instructions from technical references. Keep SQL, classes, source paths, MCP tool names, debug details, credentials, and test infrastructure out of How-To PDFs.
5. Document screenshot caption conventions and exact requirements for authentic WinApp MCP captures.
6. Require every compiled PDF to be rendered to PNGs and inspected page by page. A contact sheet alone is insufficient.
7. Define how the AI agent must manually correct sloppy/incorrect output at the JSON, asset, or layout-code layer, rebuild, and rerender. Do not use arbitrary direct PDF overlays to hide defects.
8. Add a review record template and explicit final release gate.

## Acceptance

- One canonical style guide is referenced by all PDF production workflows.
- The AI agent has a repeatable render -> inspect -> correct -> rebuild -> rerender loop.
- Final guides cannot be approved with unverified content, placeholders, missing screenshots, broken layout, or sensitive information.
- The approved sample design remains the baseline.
