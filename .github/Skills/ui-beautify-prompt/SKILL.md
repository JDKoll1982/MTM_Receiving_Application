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
- Description: Turns a pasted screenshot of an MTM page into a copy-ready Google Gemini (Nano Banana) image-editing brief that hands the styling decision to the model and requires a region-by-region change table, saved under docs/prompts/.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 34-49: # UI Beautify Prompt
  - Line 51-60: ## Inputs
  - Line 62-71: ## Step 1 - Inventory the screenshot
  - Line 73-95: ## Step 2 - Ground the target in the repo
  - Line 97-106: ## Step 3 - Choose model and settings
  - Line 108-155: ## Step 4 - Write the prompt (six parts; model decides, table reports first)
  - Line 157-171: ## Step 5 - Write the docs file
  - Line 173-198: ## Step 6 - Hand back (read the change table first)
  - Line 200-220: ## Guardrails
  - Line 222-227: ## Stop conditions
  - Line 229-236: ## Resources
- Critical Notes: Documentation only - this skill never edits XAML or C#. It pins constraints and region names, never per-region styling; every UI string is copied verbatim. The change table is asked for as the reply's first output (not "after the image"), a missing table is treated as a failed turn and recovered with a "Do not change the image" follow-up, and the table itself stays in chat while the recovery prompt lives in the document.
[DOC-META-END]
-->

# UI Beautify Prompt

Last Updated: 2026-12-04

Produces one document: a paste-ready prompt for Google's image generator that returns a
refreshed version of a screen the user photographed. The prompt is written for image *editing*
(the screenshot is the input), so the layout and wording survive while the visual treatment
improves.

The division of labour is deliberate. This skill supplies the context, the pinned constraints and
the region inventory; **Gemini decides how to beautify the page** and then reports what it changed
in a `Region | What changed | App anchor` table. The skill never prescribes per-region styling -
that is the model's design work, and a developer reviews its table rather than a spec written here.

That table is what makes the picture usable: it names what moved, in which region, so each decision
can be matched back to the screen and implemented. Nothing in this skill changes application code.

## Inputs

- **Required:** a screenshot of the page to beautify (pasted into chat or given as a file path).
- **Optional:** the page or module name, the look to aim for, and anything that must stay put.

If the screenshot is missing, ask for it and stop.

If the user gave a style direction, pass it through as a preference. If they gave none, do not invent
one: the prompt delegates the look to the model. A steer is never expanded into a per-region
instruction list.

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
- The region names for this screen, normalised to the vocabulary in
  [design vocabulary](./references/mtm-fluent-design-vocabulary.md) under
  *Regions to describe by name* - for example `shell header`, `toolbar row`, `table card`, `pager`,
  `footer bar`. The prompt and the model's change table both use these exact names, which is what
  lets its reply line up with the regions in the repo.

The region names are the only shared vocabulary. Do **not** paste control types, theme resource
keys, or `x:Name` values into the prompt: they lengthen it without improving the image, and a model
told to keep `ListView` rows flat will describe XAML instead of a screen.

The repo read supplies the pinned constraints - accent, real region inventory, real strings - not a
styling plan. Deciding what each region should look like is the model's job, not this skill's.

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

Write the prompt as six parts in roughly 280-380 words total. The brief has two halves: what the page
is and must keep, and an explicit grant of design freedom. Rules and worked examples live in
[Google image prompt rules](./references/google-image-prompt-rules.md).

1. **Framing** - name the input and hand over the decision: `Using the attached screenshot of ...
   produce a refreshed version of the same screen ... You decide how to beautify it.`
2. **Context** - what the page is and who uses it, in one or two sentences: the page's job, the
   audience, and what they do on it all day. Include the region inventory and the real strings, so
   the model is designing a work surface rather than a poster.
3. **Free to change** - name the qualities the model may decide: surfaces, elevation, corner radii,
   spacing rhythm, separators, header treatments, alignment, icon weight, type scale, how much
   accent appears. This paragraph is what makes the output the model's design instead of a
   transcription of yours.
4. **Stay inside** - the pinned design-system constraints, taken from
   [design vocabulary](./references/mtm-fluent-design-vocabulary.md): Windows 11 Fluent, dark Mica
   Alt, the module accent and its highlight as the only accent, the spacing ladder, Segoe Fluent
   glyph weight, and the flat-UI exclusions (no glass, glow, gradient mesh, photography or 3D).
5. **Preserve** - the hard contract: same layout grid, region order and aspect ratio; the same
   regions; every label, number, date and unit exactly as shown; no sections added, renamed,
   reordered or removed.
6. **Change report** - close by asking for the report, which is the only record of the model's
   decisions. Use this clause verbatim, with the region names from Step 2:

```text
Reply in this order: first a markdown table headed "Region | What changed | App anchor" with one row
for each of: shell header, toolbar row, table card, pager, footer bar - every region present, saying
"unchanged" where you changed nothing; then one line naming anything you could not reproduce exactly;
then the image. Do not summarise instead of the table and do not ask me a follow-up question.
```

The order is deliberate: the report is the **first** thing you ask for and the first thing the reply
must contain. A request tacked on after "then add one line..." at the end of a five-paragraph image
brief is routinely dropped - the model returns a picture and a cheerful offer to keep refining, which
is exactly the failure this ordering prevents. Naming the forbidden substitutes ("do not summarise",
"do not ask me a follow-up question") closes the two shapes that swallowing it usually takes.

Because the model owns the styling, the table is not a courtesy - it is the diff. Without it the only
way to know what changed is to stare at two pictures. The unpreserved line keeps text drift declared
instead of quietly shipping into the image.

Keep the report clause in its own paragraph. Never fold it into the *Preserve* paragraph or into the
framing sentence: an instruction embedded mid-sentence reads as context and gets paraphrased away,
while a standalone numbered output contract survives.

Quote every UI string in the prompt. Prefer saying what to keep over listing what to avoid, and never
use keyword soup - describe the scene, then hand over the decision.

## Step 5 - Write the docs file

Create `docs/prompts/<page-slug>-visual-refresh-prompt.md` from
[the template](./templates/visual-refresh-prompt-doc.md), or scaffold it:

```powershell
pwsh .github/Skills/ui-beautify-prompt/scripts/New-VisualRefreshPromptDoc.ps1 -PageName 'End of Day Reports' -ScreenshotPath 'C:\path\shot.png'
```

Fill every placeholder. If the target file already exists, ask before overwriting.

The document must stand alone: a reader who never saw this conversation can attach the screenshot,
paste the prompt block, and get the result. That includes recovering a missing report, so the
**recover-the-report prompt is part of every document**, under follow-up edits, above the styling
follow-ups. A reader who hits the image-only reply with no recovery line has to invent one.

## Step 6 - Hand back

Reply with the file path, which model and aspect ratio to use, and the prompt block itself in a
`text` code fence so it can be copied without opening the file. Keep the chat reply short.

When the user later returns a generated image, read the change table first: it is the model's record
of the decisions it made, and it tells you which region each one belongs to. Where the table and the
pixels disagree, trust the table for intent and the pixels for styling - text in the image is the
least reliable part of it.

A reply with the picture and no table did not answer the prompt. Treat these as **no report**, not as
a partial one: a summary paragraph, an offer to apply follow-up edits ("Would you like me to..."), or
region names the page does not have. Do not reconstruct the diff from the image and do not open the
styling follow-ups yet - ask for the report first, in the same conversation, with the image already
attached:

```text
Do not change the image. Reply only with the table I asked for: columns "Region | What changed | App
anchor", one row for each of: shell header, toolbar row, table card, pager, footer bar. Include rows
that did not change and say "unchanged" for those. Then one line naming anything you could not
reproduce exactly.
```

If that second ask still returns prose, narrow it to one region (`List the changes you made to the
table card only, one line per change`) and rebuild upwards, or re-run the whole prompt on
`gemini-3-pro-image`. Never review a picture whose change table you do not have.

## Guardrails

- Never modify XAML, C#, tests, or resources in this skill - the deliverable is a Markdown prompt.
- Never invent UI text, counts, dates, or regions. Transcription comes from the screenshot only.
- Never write the per-region styling yourself. Pin the design system and the invariants, then let the
  model choose surfaces, elevation, rhythm, radii and accent usage. A prompt that dictates each
  region has stopped being a brief and become a spec the model can only transcribe.
- When a user steer arrives ("make it feel calmer"), pass it as a preference line; do not expand it
  into region-by-region instructions.
- Strip personal data from the prompt: describe a user badge as "a user pill with an avatar and
  status dot" rather than naming the employee or repeating an employee number.
- Keep the screenshot's aspect ratio. Do not ask for a marketing hero, device mockup, or perspective
  tilt - the result is a flat, straight-on screen.
- Do not let the prompt request controls or features the page does not have.
- State plainly in the document that the image is a concept reference, not an implementation spec,
  and that its author is the model rather than this repository.
- Keep the model's change table in the conversation, not in the document. The document holds the
  prompt and the settings; the table describes one generated result and goes stale on the next pass.
  Its **recovery prompt** is the exception and always belongs in the document.
- Never close the report clause with "after the image, reply with..." or any other trailing phrasing.
  The report is the first output the prompt asks for, and the first output the reply must contain.

## Stop conditions

- No screenshot supplied - ask for it, then stop.
- The screenshot is too small or blurred to read its text - say what is unreadable and ask for a
  tighter capture.
- The user wants the change implemented in code - that is a normal redesign task, not this skill.

## Resources

| Resource | Use |
| --- | --- |
| [references/google-image-prompt-rules.md](./references/google-image-prompt-rules.md) | Prompt structure including the change-report clause, editing rules, models, aspect ratios, limitations |
| [references/mtm-fluent-design-vocabulary.md](./references/mtm-fluent-design-vocabulary.md) | This app's Fluent/Mica vocabulary, module accents, phrases that help or hurt |
| [templates/visual-refresh-prompt-doc.md](./templates/visual-refresh-prompt-doc.md) | Output document scaffold with placeholders |
| [scripts/New-VisualRefreshPromptDoc.ps1](./scripts/New-VisualRefreshPromptDoc.ps1) | Creates the document and fills the metadata placeholders |
