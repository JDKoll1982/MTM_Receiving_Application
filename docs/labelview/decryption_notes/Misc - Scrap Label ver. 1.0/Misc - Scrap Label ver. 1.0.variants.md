# Misc - Scrap Label ver. 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date0 | `Friday - May 15, 2026` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Text0 | `#000000` black |  |  |  | 99 |
| Text1 | `#000000` black | yes |  |  | 71 |
| Text2 | `#000000` black |  |  |  | 98 |
| Text3 | `#000000` black |  |  |  | 99 |
| Text4 | `#000000` black |  |  |  | 76 |
| Text5 | `#000000` black |  |  |  | 75 |
| Text6 | `#000000` black |  |  |  | 651 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Misc - Scrap Label ver. 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Text1 |  |
| Text2 |  |
| Text3 |  |
| Text4 | Employee:  |
| Text5 | Date: Friday - May 15, 2026 |
| Text6 | 5052 AluminumWeight andReturn to ExpoWhen Gaylord is Full |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Text0 - overlaps 'Text6', which has the text at print time
