# PDF Build, Render, and AI Visual-Review Protocol

A guide is not complete when the PDF file is generated. It is complete only after content verification, rendering, page-by-page visual inspection, correction, and a clean final rebuild.

## Required production loop

1. Confirm the workflow was executed and verified in the actual application against the test database.
2. Populate `guide.json` and each section JSON from verified evidence.
3. Validate all JSON and file references.
4. Compile each section independently and assemble the combined guide.
5. Run structural PDF checks.
6. Convert every page of the combined PDF to a full-resolution PNG.
7. Inspect the contact sheet for overall consistency, then inspect **every page image individually** at readable scale.
8. Compare every instruction, control label, input, screenshot, and expected result against the workflow record and execution evidence.
9. Correct content in the relevant JSON. Correct layout defects in the builder/theme code and add or update tests.
10. Rebuild the affected section(s), reassemble the PDF, rerender every page, and repeat inspection.
11. Run the final quality check and save a review report.
12. Publish only after every acceptance item passes.

## What the AI agent must inspect on every page

### Content accuracy

- Every action is supported by the workflow's source trace and actual test run.
- UI labels match the running application exactly.
- Step order matches the actual workflow.
- Input instructions use the approved test-value inventory and expose no sensitive data.
- Screenshots show the correct state and correspond to their captions.
- Expected results and success messages are exact and observable.
- Troubleshooting advice is safe and does not cause duplicate or destructive retries.
- No unverified claims, inferred controls, invented values, or stale instructions remain.

### Visual quality

- No clipped, overlapped, hidden, or off-page text.
- No text collides with screenshots, cards, rules, headers, or footers.
- No awkward line breaks, widows/orphans, orphaned headings, or broken table rows.
- No empty screenshot frames in a final guide.
- Screenshots are legible and preserve aspect ratio.
- Captions sit with the correct screenshot.
- Font sizes and line spacing are readable at normal screen zoom and when printed.
- Colors and contrast match the approved design.
- Margins, alignment, card spacing, heading hierarchy, and footers are consistent.
- No missing glyphs, black squares, raster artifacts, or unexpected blank pages.
- Page density is balanced without unnecessary empty space or overcrowding.

## Manual correction rules

The agent must make judgment-based corrections after viewing the rendered PNGs. It must not rely only on PDF text extraction or automated geometry checks.

- Wording defect: edit the applicable JSON content.
- Incorrect step or expected result: reconcile against the verified workflow; correct the workflow source or block publication if the evidence is insufficient.
- Wrong or sloppy screenshot: recapture it with WinApp MCP; do not fabricate or paint over UI content.
- Screenshot crop/scale issue: fix image placement rules or source crop settings, preserving the image's meaning.
- Layout defect: fix the ReportLab builder/theme and add a regression test where practical.
- Missing or incorrect logo: obtain the exact repository asset and update `guide.json`; do not redraw a substitute and call it the official logo.
- Never edit the final PDF with ad hoc stamps/overlays just to hide a source defect. Make the change at the JSON, asset, or layout-code layer, then rebuild.

## Automated checks are necessary but not sufficient

The scripts can catch missing fields, invalid JSON, broken paths, missing screenshots, empty pages, and obvious text extraction failures. They cannot decide whether the guide is true, professional, easy to follow, or visually balanced. Human-like AI visual review remains mandatory.

## Final release gate

A final guide is publishable only when:

- The `guide.json` status is `final`.
- The official logo is present.
- All required screenshots are real application captures.
- No draft labels, placeholders, unresolved tokens, or review notes remain.
- All content is verified.
- Every page has been rendered and visually reviewed after the last edit.
- Automated validation passes.
- The review record identifies the PDF, source JSON files, render folder, reviewer, and disposition.

If any criterion fails, keep the document in draft/review status and report the blocker.
