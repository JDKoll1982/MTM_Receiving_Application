# Research: Spacing Census, Mapping, and Token Design

**Date**: 2026-12-01
**Input**: `convention-violations.json` rule `xaml.spacing-scale` (572 rows, 113 files)

## Property census

| Property | Count | Type | Token kind |
| --- | --- | --- | --- |
| `Spacing` | 238 | `double` | `x:Double` |
| `Padding` | 191 | `Thickness` | `Thickness` |
| `Margin` | 80 | `Thickness` | `Thickness` |
| `ColumnSpacing` | 33 | `double` | `x:Double` |
| `RowSpacing` | 30 | `double` | `x:Double` |

So 301 sites take a double and 271 take a `Thickness`. Two token kinds are required.

## Value census

### Spacing doubles — only 7 distinct values, none on the scale except none

| Value | Uses | Nearest allowed |
| --- | --- | --- |
| 6 | 121 | 8 |
| 2 | 62 | 4 |
| 10 | 57 | 12 (8 is equidistant — see tie rule) |
| 20 | 37 | 24 |
| 14 | 14 | 16 |
| 3 | 9 | 4 |
| 18 | 1 | 16 |

`Spacing="6"` at 121 uses is the single largest off-scale value in the solution. It is a stack gap
that was tuned by eye; 8 is the scale's next step and the visual difference is one epx in each gap.

### Thickness — 70 distinct values

| Value | Uses |
| --- | --- |
| `20` | 84 |
| `12,6` | 17 |
| `12,10` | 14 |
| `2,0` | 11 |
| `0,0,0,6` | 10 |
| `6` | 8 |
| `0,2` | 8 |
| `0,6,0,0` | 6 |
| `8,6,8,0` | 5 |
| `16,10` | 5 |
| `10` | 5 |
| `0,28,0,0` | 5 |
| `0,0,0,2` | 4 |
| `10,4` | 4 |
| `20,18,20,20` | 4 |
| `6,0,0,0` | 3 |
| `0,0,0,10` | 3 |
| `0,0,260,0` | 3 |
| `10,6` | 3 |
| `0,10,0,0` | 3 |
| `14` | 3 |
| `0,3` | 3 |
| `16,6` | 2 |
| `8,5,40,5` | 2 |
| `0,0,2,0` | 2 |
| `0,0,220,0` | 2 |
| `0,4,16,10` | 2 |
| `8,2,8,2` | 2 |
| `8,6` | 2 |
| `20,12` | 2 |

The remaining 40 combinations appear once each.

## Mapping table

**Corrected 2026-12-01 after implementation.** The ladder below was re-derived empirically: every
`Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin`, and `Padding` value present anywhere in the tree
was compared against the values the scan flagged. A value that appears in the tree but never in a
flagged row is on the scale. That gives the authoritative ladder:

**Allowed: `0, 4, 8, 12, 16, 24, 32, 40, 48`.** Steps of 4 up to 16, then steps of 8. Note that 20
and 28 are multiples of 4 but are *not* on the scale — that is why they are flagged.

Two of this table's original rows were wrong and are corrected here:

- ~~80 — already allowed~~ **80 is flagged.** It is a multiple of 4 but it is not on the ladder.
- ~~220 → 224, 260 → 256 — "nearest allowed multiple"~~ **224 and 256 are not on the ladder
  either.** Nothing above 48 is. These three samples (80 ×1, 220 ×2, 260 ×3) are pane gutters, not
  rhythm; no on-scale value can carry them. They are left unconverted and recorded as accepted
  deviations, by decision of the repository owner on 2026-12-01, which also overrides FR-005's
  "260 becomes 256" — that mapping would not have cleared the rule either.

Applied mechanically to every component of every value, for the five properties in scope. Component
values of 80 and above are geometry and are skipped.

| Current | Target | Why |
| --- | --- | --- |
| 0 | 0 | already allowed |
| 2 | 4 | equidistant from 0 and 4; tie goes larger |
| 3 | 4 | nearest |
| 5 | 4 | nearest |
| 6 | 8 | equidistant from 4 and 8; tie goes larger |
| 10 | 12 | equidistant from 8 and 12; tie goes larger |
| 14 | 16 | equidistant from 12 and 16; tie goes larger |
| 18 | 16 | nearest (2 away; 24 is 6 away) |
| 20 | 24 | equidistant from 16 and 24; tie goes larger |
| 28 | 32 | equidistant from 24 and 32; tie goes larger |
| 50 | 48 | nearest |
| -6 | -4 | equidistant from -4 and -8; for a negative value the tie goes to the **smaller
  magnitude**, so the pull does not grow. The original table said -8, contradicting its own tie
  rule. |
| -10 | -8 | equidistant from -8 and -12; smaller magnitude |
| -36 | -32 | equidistant from -32 and -40; smaller magnitude |
| 80, 220, 260 | left as-is | pane gutter geometry, no on-scale equivalent |

### Tie rule

For a positive value exactly between two allowed values (10 between 8 and 12; 20 between 16 and 24),
take the larger. Spacing in this app was tuned upward from the scale, so rounding up preserves more
of the intent than rounding down, and it makes the change visible enough that the visual pass will
catch a bad one.

For a negative value halfway, take the smaller magnitude. A negative margin pulls content; growing
the pull is the higher-risk direction.

## Layout offsets vs rhythm

Three sites use `Margin="0,0,260,0"` and two use `Margin="0,0,220,0"`. These reserve gutter space
next to a pane, so they are geometry, not rhythm. They normalize to 256 and 224 and are listed here
so a reviewer does not read them as arbitrary spacing.

`8,5,40,5` and `0,4,16,10` are compound: each component normalizes independently.

## Token design

`Module_Core/Themes/Spacing.xaml`:

```xml
<!-- Doubles: StackPanel/grid gaps -->
<x:Double x:Key="SpacingHairline">4</x:Double>
<x:Double x:Key="SpacingSnug">8</x:Double>
<x:Double x:Key="SpacingDefault">12</x:Double>
<x:Double x:Key="SpacingRoomy">16</x:Double>
<x:Double x:Key="SpacingSection">24</x:Double>
<x:Double x:Key="SpacingPage">32</x:Double>

<!-- Thickness: padding and margin -->
<Thickness x:Key="PaddingCard">24</Thickness>
<Thickness x:Key="PaddingSection">16</Thickness>
<Thickness x:Key="ThicknessCardStack">12,8</Thickness>
<Thickness x:Key="MarginHeaderRow">8,8,8,0</Thickness>
<Thickness x:Key="MarginPage">24</Thickness>
```

`SpacingSnug` at 8 absorbs 121 of the 238 `Spacing` uses, so the token earns its name immediately.

## Distribution by area

| Area | Violations |
| --- | --- |
| `Module_ShipRec_Tools` | 114 |
| `Module_Receiving` | 92 |
| `Module_Dunnage` | 64 |
| `Module_Settings.Receiving` | 43 |
| `Module_Reporting` | 40 |
| `Module_Settings.Core` | 37 |
| `Module_Settings.Dunnage` | 35 |
| `Module_Shared` | 30 |
| `Module_Reconciliation` | 24 |
| `MTM_Database_Deployment` | 19 |
| `MainWindow.xaml` | 17 |
| `Module_Volvo` | 16 |
| `Module_Scanner` | 14 |
| `Module_Reprint` | 11 |
| `Module_Settings.Volvo` | 9 |
| `Module_Settings.Reporting` | 4 |
| `Module_Core` | 2 |
| `Module_Settings.Reconciliation` | 1 |

## Verification approach

1. Export the 572 rows to a table of `file, line, property, current, target`.
2. Apply the mapping; where the visual pass overrides a site, record the site and the chosen value.
3. Re-run the scan; expect 0.
4. Count distinct `Thickness` strings before and after; SC-004 sets the bar at 25.
5. Screenshot one landing page and the two densest pages per module, before and after.
