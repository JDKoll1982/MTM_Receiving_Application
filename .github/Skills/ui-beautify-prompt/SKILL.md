---
name: ui-beautify-prompt
description: >
  Writes a copy-ready Google Gemini (Nano Banana) image-editing prompt that beautifies a pasted
  screenshot of an MTM page, then saves it as a Markdown document under docs/prompts/. Use when
  asked to beautify, restyle, modernize, polish, or "make prettier" a screen from a screenshot,
  or to write an AI image prompt, design mockup, or visual refresh concept for a page.
  Keywords: beautify page, restyle screen, screenshot to prompt, Google image generator, Gemini,
  Nano Banana, UI mockup, visual refresh, design concept, docs/prompts.
license: MIT
---

<!--
[DOC-META-START]
- File Name: SKILL.md
- Description: Turns a pasted screenshot of an MTM page into a copy-ready Google Gemini (Nano Banana) image-editing prompt saved under docs/prompts/.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 34-41: # UI Beautify Prompt
  - Line 43-49: ## Inputs
  - Line 51-61: ## Step 1 - Inventory the screenshot
  - Line 62-73: ## Step 2 - Ground the target in the repo
  - Line 74-84: ## Step 3 - Choose model and settings
  - Line 85-101: ## Step 4 - Write the prompt
  - Line 102-115: ## Step 5 - Write the docs file
  - Line 116-120: ## Step 6 - Hand back
  - Line 121-131: ## Guardrails
  - Line 132-138: ## Stop conditions
  - Line 139-146: ## Resources
- Critical Notes: Documentation only - this skill never edits XAML or C#. Every UI string in the prompt is copied verbatim from the screenshot.
[DOC-META-END]
-->

# UI Beautify Prompt

Last Updated: 2026-12-04

Produces one document: a paste-ready prompt for Google's image generator that returns a
beautified version of a screen the user photographed. The prompt is written for image *editing*
(the screenshot is the input), so the output keeps the original layout and wording while the visual
treatment improves. Nothing in this skill changes application code.

## Inputs

- **Required:** a screenshot of the page to beautify (pasted into chat or given as a file path).
- **Optional:** the page or module name, the look to aim for, and anything that must stay put.

If the screenshot is missing, ask for it and stop. If the user gave no style direction, choose the
direction from [design vocabulary](./references/mtm-fluent-design-vocabulary.md) instead of asking.

## Step 1 - Inventory the screenshot

Read the image and list, before writing any prompt:

- The page title and the module it belongs to.
- Each region top to bottom (header, toolbar, cards, tables, footers, dialogs).
- Every visible UI string **verbatim**, including counts, dates, and button labels.

Do not paraphrase, translate, or invent strings. If a string is unreadable, write
`(unreadable - leave unchanged)` in its place rather than guessing.

## Step 2 - Ground the target in the repo

If the page exists in this repo, find its XAML before writing (Serena `search_for_pattern`, or
`grep` under `Module_*/Views/` and `Module_Shared/`, which is usually faster for one known name).
Record from that file:

- The owning view path, and the DevWinUI controls already in use.
- The module accent brush from `Module_Core/Themes/ModuleAccentBrushes.xaml`.

Stop as soon as the owning view is identified. This skill reads code to describe the screen
accurately; it never refactors it.

## Step 3 - Choose model and settings

- **Model:** `gemini-nano-banana-2.1` by default. Use `gemini-3-pro-image` when the screenshot carries
  dense small text that must survive (tables, long station names), and `gemini-3.1-flash-image` for
  quick low-cost passes.
- **Aspect ratio:** snap the screenshot's ratio to the nearest supported value - `1:1`, `2:3`, `3:2`,
  `3:4`, `4:3`, `4:5`, `5:4`, `9:16`, `16:9`, `21:9`, `1:4`, `4:1`, `1:8`, `8:1`.
- **Image size:** `2K` normally, `4K` when the screenshot is a large desktop capture.

Record all three in the document's settings table.

## Step 4 - Write the prompt

Write five short paragraphs, roughly 200-300 words total. Rules and worked examples live in
[Google image prompt rules](./references/google-image-prompt-rules.md).

1. **Framing** - name the input: `Using the attached screenshot of ...`.
2. **Intent** - one sentence on what the image is for (a design reference for a WinUI 3 desktop page).
3. **Region by region** - for each region name what changes: surface, elevation, spacing rhythm,
   corner radius, accent usage, icon treatment, table styling.
4. **Preservation** - the hard constraints: same layout grid, same aspect ratio, every label and
   number reproduced exactly, no sections added or removed, no decorative imagery.
5. **Technique** - Windows 11 Fluent, dark Mica Alt, 12 px card corners, 1 px hairline borders,
   one accent colour per screen, clear type hierarchy.

Quote every UI string in the prompt. Prefer saying what to keep over listing what to avoid, and
never use keyword soup - describe the scene.

## Step 5 - Write the docs file

Create `docs/prompts/<page-slug>-visual-refresh-prompt.md` from
[the template](./templates/visual-refresh-prompt-doc.md), or scaffold it:

```powershell
pwsh .github/Skills/ui-beautify-prompt/scripts/New-VisualRefreshPromptDoc.ps1 -PageName 'End of Day Reports' -ScreenshotPath 'C:\path\shot.png'
```

Fill every placeholder. If the target file already exists, ask before overwriting.

The document must stand alone: a reader who never saw this conversation can attach the screenshot,
paste the prompt block, and get the result.

## Step 6 - Hand back

Reply with the file path, which model and aspect ratio to use, and the prompt block itself in a
`text` code fence so it can be copied without opening the file. Keep the chat reply short.

## Guardrails

- Never modify XAML, C#, tests, or resources in this skill - the deliverable is a Markdown prompt.
- Never invent UI text, counts, dates, or regions. Transcription comes from the screenshot only.
- Strip personal data from the prompt: describe a user badge as "a user pill with an avatar and
  status dot" rather than naming the employee or repeating an employee number.
- Keep the screenshot's aspect ratio. Do not ask for a marketing hero, device mockup, or perspective
  tilt - the result is a flat, straight-on screen.
- Do not let the prompt request controls or features the page does not have.
- State plainly in the document that the image is a concept reference, not an implementation spec.

## Stop conditions

- No screenshot supplied - ask for it, then stop.
- The screenshot is too small or blurred to read its text - say what is unreadable and ask for a
  tighter capture.
- The user wants the change implemented in code - that is a normal redesign task, not this skill.

## Resources

| Resource | Use |
| --- | --- |
| [references/google-image-prompt-rules.md](./references/google-image-prompt-rules.md) | Prompt structure, editing rules, models, aspect ratios, limitations |
| [references/mtm-fluent-design-vocabulary.md](./references/mtm-fluent-design-vocabulary.md) | This app's Fluent/Mica vocabulary, module accents, phrases that help or hurt |
| [templates/visual-refresh-prompt-doc.md](./templates/visual-refresh-prompt-doc.md) | Output document scaffold with placeholders |
| [scripts/New-VisualRefreshPromptDoc.ps1](./scripts/New-VisualRefreshPromptDoc.ps1) | Creates the document and fills the metadata placeholders |
