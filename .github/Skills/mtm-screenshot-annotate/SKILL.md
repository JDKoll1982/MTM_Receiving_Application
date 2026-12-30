---
name: mtm-screenshot-annotate
description: Author, validate and visually review schema 1 MTM Workflow Screenshots tutorial images from raw PNGs, capture manifest and activity log.
---

## Prepare the evidence

Locate the host output folder, workflow manifest, `<Workflow>.activity.json` and sibling library CLI. Read the installed library docs/annotation-spec.md, current renderer and the host companion skill. Confirm the project version supports each property. Work on copies or use a fresh staging output. Never alter raw PNGs, the manifest or the activity log. Use test data for recapture. Captures and activity logs can contain names, paths, IDs, internal business data, typed keys and log messages. Keep all source material private.

Read the activity log before deciding frames. It records `events` from `sessionStarted` to `sessionStopped` with `category` (`Mouse`, `Keyboard`, `App`), `action`, `timestampUtc`, `elapsedMs`, coordinates, keys/modifiers and app log fields. Confirm its `startedAtUtc`/`endedAtUtc` cover the manifest capture times and its `completion` agrees with the manifest; note a missing, empty or truncated activity log as an evidence gap and request recapture. Use its `captureSaved` events to map each raw frame to the action timeline, mouse and keyboard events to verify the click or key sequence, and app log events (`log`, `workflowStep`, `workflowTrigger`, and other app events) to understand context and expected next state. Do not infer that an action succeeded from a log event alone: verify the visible result in the pixels, and never copy raw activity text or private values into annotations or exports.

Run list and compare every manifest step with the actual pixels, in order, using the activity timeline to resolve what happened between captures. Classify as teach, result, alternate, duplicate, transient, backtrack or missing. Maintain a review table with source, decision, visible evidence, activity evidence, instruction, alt text and privacy disposition. Don't infer success from an end timestamp or a completion event. Request recapture for missing evidence. Use scaffold-spec only for a new workflow with neither named nor fallback spec. Never use --force during routine authoring. For existing work, copy the spec to staging and edit only selected entries.

## Compose a frame

1. Identify one action or one result. Start with a verb, use the exact visible control label and explain consequences before destructive choices. State the expected next state only if verified. Avoid developer names, employee names, sample values as instructions, mouse-only wording and color-only directions.
2. Inspect the full PNG at native size. Measure the left, top, right and bottom of the control and its label. If preview width is 968 and raw width 1936, multiply both axes by two for an uncropped proportional preview. For a region add its raw origin after scaling. Pad the control by 4–8 px without touching neighbors. Keep 12–32 px around the useful group and enough space for any badge. Retain the dialog question and both choices. Recheck after any recapture, DPI or theme change.
3. Use raw [x,y,width,height] everywhere. For example a field from (362,332) to (1109,364) with padding becomes [355,325,760,46]. A crop [308,238,818,157] and 76 px title place its outline at (47,163) on the output. Keep the original coordinates in JSON. Use a 76 px titleBar, short text and one-line subtitle. Keep text away from the right edge. Prefer a concise title to a caption over the app.
4. Blue #66CBFF indicates action, amber #FFCA63 a consequential choice, green #62DFAC a verified result. Test contrast against the actual background. Use a highlight for a single result or input. Use numbered callouts in reading order for related steps, normally one or two. Set badge explicitly at [boxX-38,boxY+height/2-15] when clear. Its 30 px square must stay in the crop. Move it below or right if space is tight. Reset numbering per frame and match the subtitle. Split unrelated targets into separate frames.
5. Use an arrow only to identify a small or very wide control. Start in dead space and point just beside the label. Avoid text crossings. A caption needs a genuinely empty area, a short line and a render check. Use explicit newlines. For a tiny icon try a 2× zoom with equal aspect ratio and clear target. Keep both rectangles away from masks. Prefer a tighter crop if the inset obscures context.
6. Exclude sensitive rows by cropping or use solid redactions with sufficient padding. Never zoom masked data. The renderer composes insets from an opaque sanitized intermediate, paints a final solid-mask pass, and rejects any zoom source or destination that overlaps a mask before writing output. Rasterization can soften fractional boundaries, so review visible edges, filenames, metadata and every inset at native and delivery size. Publish only reviewed derivatives with alt text alongside them.

## Run from the host root in PowerShell

Set $workflow, $cli, $skill and $spec to absolute paths. Use a new output directory on every pass. The helper accepts strict JSON, explicit badges and solid masks. These are editorial constraints beyond the CLI. It checks manifest coverage of raw files while allowing a curated subset in the spec. `validate` and `render` share the same preflight (schema, decoded bounds, unique outputs, crop/annotation geometry, zoom-mask separation and caption extents). `render` stages the entire batch and promotes outputs only after every image succeeds, so a failed last image leaves existing annotated files unchanged. Raw PNGs are never modified.

```powershell
$stage = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
dotnet run --project $cli -- list --workflow-dir $workflow
if ($LASTEXITCODE) { throw 'List failed' }
python -B "$skill/scripts/check.py" $workflow $spec
if ($LASTEXITCODE) { throw 'Resolve preflight errors' }
dotnet run --project $cli -- validate --workflow-dir $workflow --spec $spec
if ($LASTEXITCODE) { throw 'Resolve validation errors' }
dotnet run --project $cli -- render --workflow-dir $workflow --spec $spec --annotated $stage
if ($LASTEXITCODE) { throw 'Discard partial render' }
Get-ChildItem $stage -Filter *.png
```

For a single preview append --image "exact source.png" to render. For a new spec use dotnet run --project $cli -- scaffold-spec --workflow-dir $workflow only after the absence check. For tests run python -B "$skill/scripts/test_check.py".

## Acceptance

Open every output at full size and intended document width. Check filenames and count against the selected spec. Verify every label, control state, direction, title width, badge edge, consequence, caption and redaction. Look for cropped help text and ambiguous controls at half size. Ensure the instruction still works in grayscale and the adjacent text conveys the same action. Check the manifest's workflow completion evidence and the activity log's completion/timestamp coverage before claiming a full run; `inProgress` or `incomplete` means the screenshots are an excerpt. Keep editorial choices in the review sidecar (`<Workflow>.review.json`) keyed by raw source SHA-256, with alt text and blocking issues; never place private raw content, manifest data or activity events in exports. If any issue remains, adjust JSON and render again. Compare with the last approved set and promote only approved files, preserving unrelated entries. Report changed files, omissions, activity-log gaps, recapture needs and any unrun checks.
