# [PAGE_NAME] - Visual Refresh Image Prompt

Last Updated: [DATE]

[PAGE_NAME] is an MTM desktop page. This document holds one paste-ready Google image-generation
prompt that returns a beautified version of the same screen, plus the settings and follow-ups needed
to get there. The generated image is a concept reference for discussion - not an implementation
spec, and not a substitute for the XAML.

## How to use

1. Open Google AI Studio (or the Gemini app) and select the model in the settings table.
2. Attach the screenshot named below.
3. Paste the prompt in [The prompt](#the-prompt) exactly as written.
4. Steer the result with the follow-up edits instead of rewriting the main prompt.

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

## What the prompt deliberately preserves

- The layout grid, region order, and aspect ratio of the original screen.
- Every label, count, date, unit, and button caption, reproduced exactly as shown.
- The number of sections and the placement of every action.
- One accent colour, taken from the module palette.

## Follow-up edit prompts

Use these one at a time, after the first result, and only when the named problem appears.

1. `Keep everything else exactly the same, but [FIRST_FOLLOW_UP].`
2. `Keep everything else exactly the same, but [SECOND_FOLLOW_UP].`
3. `Do not change the input aspect ratio. Reproduce all text exactly as it appears.`

## Known risks for this screen

- [RISK_ONE]
- [RISK_TWO]

## Screen inventory

Every string below is transcribed from the screenshot and appears verbatim in the prompt.

| Region | Current content | Requested change |
| --- | --- | --- |
| [REGION] | [CURRENT_CONTENT] | [REQUESTED_CHANGE] |

## Source

- Owning view: `[XAML_PATH]`
- Module accent: `[ACCENT]`
- Screenshot: `[SCREENSHOT_PATH]`
