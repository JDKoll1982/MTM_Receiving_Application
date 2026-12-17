# Misc - NCM ver 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date | `12/14/2026` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Image1 | `#000000` black |  |  |  | 437 |
| WorkOrderText | `#000000` black | yes |  |  | 25 |
| Part Text | `#000000` black | yes |  |  | 25 |
| Quantity Text | `#000000` black | yes |  |  | 45 |
| Defect Text | `#000000` black |  |  |  | 54 |
| Date Text | `#000000` black | yes |  |  | 27 |
| Employee Text | `#000000` black | yes |  |  | 28 |
| Disposition | `#000000` black | yes |  |  | 25 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Misc - NCM ver 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Image1 | \\MTMANU-FS01\Expo Drive\Shipping\Labels - Labelview\Employee Folder\John Koll\LabelView F… |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- WorkOrderText - overlaps 'Image1', which has the text at print time
- Part Text - overlaps 'Image1', which has the text at print time
- Quantity Text - overlaps 'Image1', which has the text at print time
- Defect Text - overlaps 'Image1', which has the text at print time
- Date Text - overlaps 'Image1', which has the text at print time
- Employee Text - overlaps 'Image1', which has the text at print time
- Disposition - overlaps 'Image1', which has the text at print time
