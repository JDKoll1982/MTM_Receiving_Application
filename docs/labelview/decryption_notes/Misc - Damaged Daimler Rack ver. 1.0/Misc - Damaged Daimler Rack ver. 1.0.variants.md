# Misc - Damaged Daimler Rack ver. 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date0 | `10/13/2025` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Title | `#000000` black |  |  |  | 12 |
| Date | `#579CEA` |  |  |  | 7 |
| Employee | `#579CEA` |  |  |  | 7 |
| DamageTitle | `#666666` | yes |  |  | 2 |
| Damages | `#9864F4` |  |  |  | 4 |
| DamagesPlaceholder | `#9864F4` |  |  |  | 3 |
| ReturnToExpo | `#9864F4` |  |  |  | 9 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Misc - Damaged Daimler Rack ver. 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Title |  |
| Date | Date: ________________ |
| Employee | Employee: ____________ |
| DamageTitle | Description of Damages: |
| DamagesPlaceholder | Enter a description of damage in this box |
| ReturnToExpo | Return to Expo Drive \| Attention: Bryce or Clint Load must include 1 good part for measuri… |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Damages - overlaps 'DamagesPlaceholder', which has the text at print time
