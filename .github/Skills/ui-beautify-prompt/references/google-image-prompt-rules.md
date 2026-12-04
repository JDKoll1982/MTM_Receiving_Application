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

## The five-part editing prompt

Every prompt for a screenshot refresh has these parts, in this order.

1. **Framing.** `Using the attached screenshot of <page>, produce an updated version of the same
   screen.` Name the input first so the model treats the task as an edit, not a new picture.
2. **Intent.** One sentence on the audience and purpose.
3. **Region by region.** Walk the page top to bottom. For each region state both what it is and how
   its surface changes - fill, border, radius, padding, elevation, icon style, alignment.
4. **Preservation.** The contract with the original: same layout grid and region order, same aspect
   ratio, every label, number, date, and unit reproduced exactly as shown, no sections added,
   renamed, reordered, or removed.
5. **Technique.** The visual language: theme, backdrop, corner radii, spacing rhythm, accent count,
   type hierarchy, table treatment, icon weight.

Keep the whole prompt around 200-300 words. Long prompts dilute the preservation constraints, which
are the ones that matter most for a UI edit.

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

- Small type drifts or garbles on dense tables; keep the promised text short and legible.
- Letter-perfect reproduction of long strings is not guaranteed; treat the output as a concept
  image, never as a pixel-accurate spec.
- Icons and glyph fonts may be reinterpreted; describe their role ("a calendar glyph beside the
  date field") rather than naming a codepoint.
- Layout can subtly reflow. If region order shifts, repeat the preservation paragraph verbatim in a
  follow-up rather than rewriting it.

## Sources

- Gemini API image generation docs: <https://ai.google.dev/gemini-api/docs/image-generation>
- Gemini image prompt guide: <https://deepmind.google/models/gemini-image/prompt-guide/>
- Google Developers Blog, prompting Gemini image generation:
  <https://developers.googleblog.com/how-to-prompt-gemini-2-5-flash-image-generation-for-the-best-results/>
