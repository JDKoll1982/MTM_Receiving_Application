# Expo - Volvo Label App ver 1.1 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date | `06/09/2026` | design-time sample |
| part_number | `23-12729-008` | synthetic |
| skid_number | `1` | synthetic |
| total_skids | `2` | synthetic |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| NormalLabel | `#000000` black |  |  |  | 30 |
| Quantity | `#000000` black | yes |  |  | 102 |
| Part ID | `#000000` black | yes |  |  | 99 |
| Barcode2 | `#000000` black |  |  |  | 151 |
| Material Barcode | `#000000` black |  |  |  | 150 |
| Quantity/WeightLabel | `#000000` black |  |  | yes | 30 |
| MaterialIDLabel | `#000000` black |  |  | yes | 31 |
| RevisionNumberLabel | `#000000` black |  |  |  | 10 |
| Left1TextBox | `#000000` black |  |  |  | 24 |
| Right3TextBox | `#D12C07` |  |  |  | 24 |
| Description | `#000000` black |  |  |  | 24 |
| Text1 | `#000000` black |  |  |  | 24 |
| PartTypeTextbox | `#000000` black |  |  |  | 32 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Volvo Label App ver 1.1.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabel |  |
| Quantity | 1250 |
| Part ID | 23-12729-008 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel | Quantity |
| MaterialIDLabel | Dunnage ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Date: 12/8/2026 8:15:00 AM |
| Right3TextBox | Received By: 6229 |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| PartTypeTextbox | V-EMB Tag |
