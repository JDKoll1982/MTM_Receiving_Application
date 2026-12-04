# MTM Fluent Design Vocabulary

Last Updated: 2026-12-04

The words that make a generated image land in this application's visual language instead of generic
"modern dashboard" territory. Use it to fill the technique paragraph of the prompt.

## The target look

This is the constraint set handed to the model, not a per-region instruction list. State it once in
the *Stay inside* paragraph and let the model decide how to apply it.

- Windows 11 Fluent, dark theme, Mica Alt backdrop on the window shell.
- Flat, straight-on desktop screen. No device frames, no perspective, no marketing composition.
- One accent colour per screen, taken from the module accents below. Accent appears on the primary
  button, the selected tab or segment indicator, small status pills, and selection tints - never as a
  large fill behind body text.
- Type hierarchy from the ramp: a page title, `SubtitleTextBlockStyle` section titles,
  `BodyStrongTextBlockStyle` card titles, secondary text in `TextFillColorSecondaryBrush`.
- Spacing rhythm on a 4 / 8 / 12 / 16 / 24 / 32 ladder. Nothing at 20 or 28.
- Iconography from the Segoe Fluent glyph set, single weight, 16-20 px, in accent or secondary fill.

The implementation values that carry this look - `CardBackgroundFillColorDefaultBrush`
fill, a 1 px `CardStrokeColorDefaultBrush` hairline, 12 px corner radius, 24 px inner padding - are
what the XAML uses once a design is chosen. They belong in the document and in the follow-up edits,
not as a clause the model must repeat back per region.

## Module accents

Pull the live value from `Module_Core/Themes/ModuleAccentBrushes.xaml`; these are the current dark
theme highlights.

| Module | Accent | Highlight used on dark |
| --- | --- | --- |
| Receiving | `#0B6157` | `#4DB6AC` |
| Reconciliation | `#00838F` | `#26C6DA` |
| Dunnage | `#8A5E00` | `#D9A441` |
| Volvo | `#1E4F7A` | `#64B5F6` |
| Reporting | `#6A1B9A` | `#BA68C8` |
| ShipRec | `#37474F` | `#90A4AE` |
| Reprint | `#2E7D32` | `#81C784` |
| Scanner | `#B71C1C` | `#E57373` |
| Settings | `#424242` | `#BDBDBD` |

Status colours: success `#6CCB5F`, danger `#FF99A4` on dark. Use them for status pills only.

## Regions to describe by name

Name the region and its job, so the model treats it as structure rather than decoration.

These five names are also the contract for the change table: the prompt names them, and the model's
reply gets exactly one row per name. Use the same words in both places, and add a name here for a
region this list does not cover rather than letting the model invent one.

| Region | How to describe it |
| --- | --- |
| Shell header | Slim header card with the page title and icon on the left, a user pill on the right |
| Step bar | Three compact steps with the current step filled, the previous step checked |
| Toolbar row | Title and secondary caption on the left, action cluster on the right, aligned on one baseline |
| Area card | Selectable metric card: glyph and title, large count, small caption, top-right selection badge |
| Summary strip | Single line of secondary text with a small info glyph |
| Report card | Full-width table card with a section banner above a hairline divider |
| Footer bar | Sticky bar with a hairline top border and one primary action on the right |
| Dialog | 680 px wide card, header with glyph and close button, stacked full-width section cards, action row at the bottom |

## Phrases that help

- "hairline border", "soft inner elevation", "generous empty margin", "baseline aligned"
- "one accent colour for the whole screen", "muted surface for unselected, accent tint for selected"
- "text-first: all labels crisp and legible at desktop scale"
- "flat UI, no shadows beyond a 1 px border and a slight surface lift"

## Phrases that hurt

- "glassmorphism everywhere", "neon glow", "gradient mesh background", "floating 3D icons"
- "hero section", "photography", "team photo", "hand holding a phone", "isometric mockup"
- "card stack with drop shadows", "bold saturated fills behind text"
- Naming a hex colour the app does not use, or a second accent that fights the module accent.

## Transcription discipline

- Copy every label, count, date, and unit exactly as shown. If the screenshot shows
  `326 records across 3 areas`, the prompt says that string, in quotes.
- If the screenshot shows personal data (employee name, employee number, email), describe the
  element generically instead of repeating the value.
- Drop nothing. A region the user can see but the prompt does not mention is the region the model
  will invent.
