# Misc - 6 x 9 Message ver. 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| LabelCount | `99` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Text2 | (no ink) | | | | |
| Text3 | (no ink) | | | | |
| Text0 | (no ink) | | | | |
| Text1 | (no ink) | | | | |
| Text4 | (no ink) | | | | |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Misc - 6 x 9 Message ver. 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Text2 |  |
| Text3 |  |
| Text0 | 12 |

## 02 - Line1 = "CO-"

The label is printed when Line1 equals "CO-" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| Line1 | `CO-` |

![Line1 = "CO-"](<Misc - 6 x 9 Message ver. 1.0.variant-02-line1-co.png>)

| Object | Resolved text |
| --- | --- |
| Text3 |  |
| Text0 | 12 |
| Text1 | CO Number |
| Text4 |  |

## 03 - Contrast

Every branching variable set to a value none of the expressions test for.

| Override | Value |
| --- | --- |
| Line1 | `ZZZ-OTHER` |

![Contrast](<Misc - 6 x 9 Message ver. 1.0.variant-03-contrast.png>)

| Object | Resolved text |
| --- | --- |
| Text2 |  |
| Text3 |  |
| Text0 | 12 |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Text1 - overlaps 'Text2'
- Text4 - overlaps 'Text2'
