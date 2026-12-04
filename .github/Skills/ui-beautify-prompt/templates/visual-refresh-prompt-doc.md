# [PAGE_NAME] - Visual Refresh Image Prompt

Last Updated: [DATE]

[PAGE_NAME] is an MTM desktop page. This document holds one paste-ready Google image-generation
prompt that briefs the model on the page and hands it the styling decision; the model returns a
refreshed screen plus a table of what it changed. The generated image is a concept reference for
discussion - not an implementation spec, and not a substitute for the XAML. Its design choices are
the model's, not this repository's.

## How to use

1. Open Google AI Studio (or the Gemini app) and select the model in the settings table.
2. Attach the screenshot named below.
3. Paste the prompt in [The prompt](#the-prompt) exactly as written.
4. Gemini replies with the image plus a `Region | What changed | App anchor` table. Keep that table
   in the conversation, not in this document - it describes one generated result.
5. Steer the result with the follow-up edits instead of rewriting the main prompt.

## Generation settings

| Setting | Value |
| --- | --- |
| Model | `[MODEL_ID]` |
| Mode | Image editing (text plus image input) |
| Aspect ratio | `[ASPECT_RATIO]` - matches the screenshot |
| Image size | `[IMAGE_SIZE]` |
| Reference image | `[SCREENSHOT_PATH]` |

## The prompt

```text
[PASTE_READY_PROMPT]
```

Close the prompt with the change-report clause, written as an output order rather than a favour:
first a markdown table headed `Region | What changed | App anchor` with one row per region (saying
"unchanged" where nothing moved), then one line naming anything that could not be reproduced exactly,
then the image. Ban the substitutes: no summary in place of the table, no follow-up question.

## What the prompt deliberately preserves

- The layout grid, region order, and aspect ratio of the original screen.
- Every label, count, date, unit, and button caption, reproduced exactly as shown.
- The number of sections and the placement of every action.
- One accent colour, taken from the module palette.

## Follow-up edit prompts

If the first reply is only the image, recover the report before editing anything. Send this in the
same conversation, with the image already attached - `Do not change the image` stops the model from
redrawing instead of answering.

```text
Do not change the image. Reply only with the table I asked for: columns "Region | What changed | App
anchor", one row for each of: [REGION_LIST]. Include rows that did not change and say "unchanged"
for those. Then one line naming anything you could not reproduce exactly.
```

Otherwise, use these one at a time, after the first result, and only when the named problem appears.
Name one region per follow-up; several changes in one turn usually loses one.

1. `Keep everything else exactly the same, but [FIRST_FOLLOW_UP].`
2. `Keep everything else exactly the same, but [SECOND_FOLLOW_UP].`
3. `Do not change the input aspect ratio. Reproduce all text exactly as it appears.`

## Known risks for this screen

- [RISK_ONE]
- [RISK_TWO]

## Screen inventory

Every string below is transcribed from the screenshot and appears verbatim in the prompt. Styling is
delegated to the model; only these constraints are pinned.

| Region | Current content | Pinned constraint |
| --- | --- | --- |
| [REGION] | [CURRENT_CONTENT] | [PINNED_CONSTRAINT] |

## Source

- Owning view: `[XAML_PATH]`
- Module accent: `[ACCENT]`
- Screenshot: `[SCREENSHOT_PATH]`
