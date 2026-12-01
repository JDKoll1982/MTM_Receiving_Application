---
description: 'Spacing scale rules for MTM WinUI 3 markup: the allowed 0-4-8-12-16-24-32-40-48 ladder, the spacing tokens, why 20 and 28 are off-scale, and which values are geometry rather than rhythm.'
applyTo: '**/*.xaml'
---

<!-- 
[DOC-META-START]
- File Name: xaml-spacing.instructions.md
- Description: Spacing scale rules for MTM WinUI 3 markup — the allowed ladder, the spacing tokens, why 20 and 28 are off-scale, and which values are geometry rather than rhythm.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 22-23: # XAML Spacing — The Scale
  - Line 24-34: ## The Rule
  - Line 35-57: ## The Ladder
  - Line 58-77: ## Tokens
  - Line 78-84: ## Geometry, Not Rhythm
  - Line 85-96: ## What Not To Do
- Critical Notes: Spacing, RowSpacing, ColumnSpacing, Margin and Padding may only use 0, 4, 8, 12, 16, 24, 32, 40, 48. 20 and 28 are multiples of four but off-scale.
[DOC-META-END]
-->

# XAML Spacing — The Scale

## The Rule

`Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin`, and `Padding` take their values from one ladder.
The convention scan reports anything else as `xaml.spacing-scale`:

```
`Margin="0,20,20,20"` uses 20, which is off the 4 epx scale.
```

A value that names a resource is not raw, so `Padding="{StaticResource PaddingCard}"` is compliant.

## The Ladder

**`0, 4, 8, 12, 16, 24, 32, 40, 48`** and their negatives.

Steps of 4 up to 16, then steps of 8. Note carefully that **20 and 28 are multiples of four but are
not on the scale.** They are the two most common off-scale values in the repository (146 and 14
component uses before the cleanup), so this is the mistake to watch for.

Rounding is mechanical. For a positive value exactly between two rungs the tie goes to the larger —
spacing in this app was tuned upward from the scale, so rounding up preserves more intent. For a
negative value the tie goes to the smaller magnitude, because growing a negative margin pulls
content further and that is the higher-risk direction.

| Off-scale | Rung | | Off-scale | Rung |
| --- | --- | --- | --- | --- |
| 2 | 4 | | 20 | 24 |
| 3 | 4 | | 28 | 32 |
| 5 | 4 | | 50 | 48 |
| 6 | 8 | | -6 | -4 |
| 10 | 12 | | -10 | -8 |
| 14 | 16 | | -36 | -32 |
| 18 | 16 | | | |

## Tokens

`Module_Core/Themes/Spacing.xaml` is merged into `Application.Resources` in `App.xaml`.

| Token | Value | Use for |
| --- | --- | --- |
| `SpacingHairline` | 4 | The tightest gap two elements may have |
| `SpacingSnug` | 8 | The default StackPanel gap |
| `SpacingDefault` | 12 | Related elements inside a group |
| `SpacingRoomy` | 16 | Separating groups |
| `SpacingSection` | 24 | Between page sections |
| `SpacingPage` | 32 | Page-level breathing room |
| `PaddingSection` | 16 | A section's inner padding |
| `PaddingCard` | 24 | A card's inner padding |
| `MarginPage` | 24 | A page's outer margin |

A bare on-scale number is acceptable — the rule constrains the value, not its carrier. Name a token
where the number means "the standard gap" or "a card's padding", so changing that role later is one
edit instead of a search.

## Geometry, Not Rhythm

Some margins reserve structural space rather than expressing rhythm: the pane gutters beside a
column chooser use 260, 220, and 80. No on-scale value can express those without breaking the
layout, so they are left as literals and treated as accepted deviations. If you add a new one, keep
it at 80 or above and say so in a comment — do not round it onto the ladder.

## What Not To Do

- Do not write `Spacing="6"` or `Margin="0,20,20,20"`. Both are reported.
- Do not round 20 down to 16 or 28 down to 24. The tie rule says up; going down tightens layouts that
  were deliberately opened.
- Do not grow a negative margin's magnitude when it is exactly between two rungs.
- Do not add a new off-scale value for a one-off page. If the ladder genuinely cannot express what
  you need, that is a design conversation, not a literal.
- Do not touch `BorderThickness`. It is not on this scale and the rule does not apply to it.
