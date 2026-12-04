# Google Image Prompt Rules

Last Updated: 2026-12-04

Distilled from Google's own guidance for Gemini image generation and editing. Use it when writing
the prompt for a page beautification pass; it is the reference behind Step 4 of the skill.

## How the model reads a prompt

- **Describe the scene, do not list keywords.** A paragraph of intent outperforms a comma-separated
  pile of adjectives.
- **Be hyper-specific.** "Fluent dark desktop page with a 12 px radius card, hairline border, and a
  single teal accent" beats "modern beautiful UI".
- **Give context and intent.** Say what the image is for - here, a design reference for a WinUI 3
  desktop page - because the purpose steers composition and density.
- **Use semantic negatives.** Instead of "no clutter", describe the desired state: "evenly spaced
  regions with generous empty margin and no decorative imagery".

## The six-part editing prompt

Every prompt for a screenshot refresh has these parts, in this order.

1. **Framing.** `Using the attached screenshot of <page>, produce a refreshed version of the same
   screen ... You decide how to beautify it.` Name the input, then hand over the design decision in
   the same breath.
2. **Context.** What the page is, who uses it, and what they do on it. Include the region inventory
   and the real strings, so the model designs a work surface rather than a poster.
3. **Free to change.** Name the qualities the model owns: surfaces, elevation, corner radii, spacing
   rhythm, separators, header treatments, alignment, icon weight, type scale, accent quantity. This
   paragraph is the grant of authority; without it the model will copy the screenshot back.
4. **Stay inside.** The pinned design-system constraints: Fluent, dark Mica Alt, the module accent as
   the only accent, the spacing ladder, glyph weight, and the flat-UI exclusions.
5. **Preserve.** The contract with the original: same layout grid and region order, same aspect
   ratio, every label, number, date, and unit reproduced exactly as shown, no sections added,
   renamed, reordered, or removed.
6. **Change report.** Ask for a written table as the reply's **first** output - `Reply in this
   order: first a markdown table headed "Region | What changed | App anchor" with one row per
   region, "unchanged" where nothing moved; then one line naming anything you could not reproduce
   exactly; then the image` - and ban the substitutes (a summary, a follow-up question).

Keep parts 1-5 around 200-300 words; the change-report clause adds roughly 80 and earns them.

## Delegating the design

The model should decide the beautification. Two reasons: it has seen far more interface screens than
can be described in 300 words, and a prompt that specifies each region gets transcribed rather than
designed - you receive your own taste back, with none of its judgement.

- **Delegate taste:** surfaces, elevation, radii, spacing rhythm, separators, header treatments,
  alignment, icon weight, type scale, and how much accent to spend.
- **Pin identity and compliance:** the text, the layout grid, the region inventory, the module accent,
  the product's Fluent vocabulary, the flat-UI exclusions, and the aspect ratio. These are not style
  choices; getting them wrong makes the image useless as a reference.
- **Never pin a per-region look.** "Card, 12 px, hairline border" belongs in the design system line
  once, not repeated as an instruction for each region.

Review the returned table rather than the picture first. It should cover every region, distinguish
"unchanged" from silence, and introduce no region the page does not have. If one region reads badly,
fix that region in a single follow-up and leave the rest alone.

## Asking for a written change report

Gemini image models return text together with the image, so the reply can carry a change list at no
extra cost. Ask for it in the same prompt, in a fixed shape, or every result comes back with prose
you have to interpret.

- **Ask for the report first, and say the order out loud.** `Reply in this order: first the table,
  then the unpreserved line, then the image.` A clause appended after the styling brief ("After the
  image, reply with a table...") is dropped often enough that it should not be written that way: the
  common failure is a picture plus an offer to run follow-up edits, with no table at all.
- Name the exact columns: `Region | What changed | App anchor`. A named table beats "describe your
  changes", which produces a paragraph of narration.
- Fix the region vocabulary and repeat it in the clause, so each row maps to a stable place on the
  page instead of a model-invented label.
- Ask for one row per region, including regions that did not change, with an explicit word:
  `include every region and write "unchanged" where you changed nothing`. Omission and "no change"
  must be distinguishable.
- Ban the substitutes by name: `Do not summarise instead of the table and do not ask me a follow-up
  question.` Narration and a helpful "would you like me to..." are the two shapes a swallowed
  report takes.
- Always close with the unpreserved line. Small type is the known weak spot, so make the model
  declare drift rather than leaving a developer to diff digits by eye.
- Treat the table as documentation of intent, not proof. Cross-check it against the image before
  acting on it.

### When the report does not arrive

A picture with no table is a failed turn, not a partial success. Recover it in the same conversation
with the image attached, rather than reversing the styling from the pixels:

```text
Do not change the image. Reply only with the table I asked for: columns "Region | What changed | App
anchor", one row for each region, including rows that did not change. Then one line naming anything
you could not reproduce exactly.
```

`Do not change the image` matters - without it the model edits the picture again and answers with a
new image. If the second ask still returns prose, narrow to one region at a time, or restart on
`gemini-3-pro-image` with the full prompt.

## Text handling

- Put literal UI strings in double quotes inside the prompt and ask for them to be reproduced exactly.
- Long paragraphs and dense tables are the first thing to garble. Prefer prompts that keep text
  short, and expect a second pass for a screen full of small type.
- Complex typography is a known weak spot; if the first result mangles labels, retry with
  `gemini-3-pro-image` before editing the prompt again.

## Models and settings

| Model id | Name | When to use |
| --- | --- | --- |
| `gemini-nano-banana-2.1` | Nano Banana 2.1 | Default: fast, strong text rendering, 1K/2K/4K |
| `gemini-3-pro-image` | Nano Banana Pro | Dense small text, brand consistency, most complex screens |
| `gemini-3.1-flash-image` | Nano Banana 2 | Cheap fast passes and earlier model generation |
| `gemini-3.1-flash-lite-image` | Nano Banana 2 Lite | Bulk iterations only; weak multi-turn editing |
| `gemini-2.5-flash-image` | Nano Banana (legacy) | Avoid; migrate to 2.1 |

Settings live in `response_format` when calling the API: `aspect_ratio` and `image_size`
(`0.5K` where supported, `1K`, `2K`, `4K`). In AI Studio the same two values are picked in the UI.
Generated images carry a SynthID watermark.

## Aspect ratios

Supported: `1:1`, `2:3`, `3:2`, `3:4`, `4:3`, `4:5`, `5:4`, `9:16`, `16:9`, `21:9`, plus `1:4`,
`4:1`, `1:8`, `8:1` on Nano Banana 2.1 and Gemini 3.1 Flash Image.

For an edit, the model generally keeps the input ratio. When a run changes it, add
`Do not change the input aspect ratio.` to the prompt. With multiple reference images the model
adopts the ratio of the last one.

## Iteration

- Multi-turn conversation is the intended workflow. Start with the full prompt, then steer with
  short follow-ups that hold the rest fixed: `Keep everything the same, but make the card borders
  one step lighter.`
- If repeated edits drift, start a fresh conversation with the strongest result attached and the
  full prompt again - do not keep patching a degraded image.
- Ask for one change per follow-up. Combining three changes in one turn usually loses one.

## Known limitations to plan for

- Small type drifts or garbles on dense tables; keep the promised text short and legible, and let the
  change-report table declare the drift instead of hiding it.
- Letter-perfect reproduction of long strings is not guaranteed; treat the output as a concept
  image, never as a pixel-accurate spec.
- Icons and glyph fonts may be reinterpreted; describe their role ("a calendar glyph beside the
  date field") rather than naming a codepoint.
- Layout can subtly reflow. If region order shifts, repeat the preservation paragraph verbatim in a
  follow-up rather than rewriting it.
- The change table is itself a text output, so it can under-report. A row saying "unchanged" is the
  model's claim, not a measurement.

## Sources

- Gemini API image generation docs: <https://ai.google.dev/gemini-api/docs/image-generation>
- Gemini image prompt guide: <https://deepmind.google/models/gemini-image/prompt-guide/>
- Google Developers Blog, prompting Gemini image generation:
  <https://developers.googleblog.com/how-to-prompt-gemini-2-5-flash-image-generation-for-the-best-results/>
