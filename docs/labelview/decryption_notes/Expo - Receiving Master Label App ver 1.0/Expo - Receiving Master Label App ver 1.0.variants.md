# Expo - Receiving Master Label App ver 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date | `12/07/2026` | design-time sample |
| id | `` | synthetic |
| label_index | `` | synthetic |
| location | `V-C0-04` | synthetic |
| lot_numbers | `` | synthetic |
| module | `Receiving` | design-time sample |
| operator_name | `jkoll` | design-time sample |
| row_data | `` | synthetic |
| source_row_count | `12` | synthetic |
| user_set_customer_name | `Dalco Metals, Inc.` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Quantity | `#000000` black | yes |  |  | 91 |
| Part ID | `#000000` black | yes |  |  | 91 |
| Barcode2 | `#000000` black |  |  |  | 138 |
| Material Barcode | `#000000` black |  |  |  | 137 |
| Quantity/WeightLabel | `#000000` black |  |  | yes | 31 |
| MaterialIDLabel | `#000000` black |  |  | yes | 31 |
| RevisionNumberLabel | `#050C64` |  |  |  | 10 |
| Left1TextBox | `#000000` black |  |  |  | 25 |
| Left2Textbox | `#000000` black |  |  |  | 25 |
| Right2TextBox | `#000000` black |  |  |  | 25 |
| Right3TextBox | `#DB2004` |  |  |  | 53 |
| NormalLabelTagText | `#0106F8` | yes |  |  | 58 |
| Text1 | `#000000` black | yes |  |  | 32 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Receiving Master Label App ver 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Quantity | 1250 |
| Part ID |  |
| Barcode2 | 1250 |
| Material Barcode |  |
| Quantity/WeightLabel | Quantity / Weight |
| MaterialIDLabel | Part ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 |
| Left2Textbox | PO Number: PO-073424 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | 6229 |
| NormalLabelTagText | MASTER LABEL |
| Text1 | Created By: |

## 02 - po_number = "Customer Supplied"

The label is printed when po_number equals "Customer Supplied" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| po_number | `Customer Supplied` |

![po_number = "Customer Supplied"](<Expo - Receiving Master Label App ver 1.0.variant-02-po-number-customer-supplied.png>)

| Object | Resolved text |
| --- | --- |
| Quantity | 1250 |
| Part ID |  |
| Barcode2 | 1250 |
| Material Barcode |  |
| Quantity/WeightLabel | Quantity / Weight |
| MaterialIDLabel | Part ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 |
| Left2Textbox | PO Number: PO-Customer Supplied |
| Right2TextBox | Vendor: Customer Supplied |
| Right3TextBox | 6229 |
| NormalLabelTagText | MASTER LABEL |
| Text1 | Created By: |

## 03 - WeldedCoil = "1"

The label is printed when WeldedCoil equals "1" (1 expression(s) test for it).

| Override | Value |
| --- | --- |
| WeldedCoil | `1` |

![WeldedCoil = "1"](<Expo - Receiving Master Label App ver 1.0.variant-03-weldedcoil-1.png>)

| Object | Resolved text |
| --- | --- |
| Quantity | 1250 |
| Part ID |  |
| Barcode2 | 1250 |
| Material Barcode |  |
| Quantity/WeightLabel | Quantity / Weight |
| MaterialIDLabel | Part ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 |
| Left2Textbox | PO Number: PO-073424 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | 6229 |
| NormalLabelTagText | MASTER LABEL |
| Text1 | Created By: |

## 04 - Contrast

Every branching variable set to a value none of the expressions test for.

| Override | Value |
| --- | --- |
| po_number | `ZZZ-OTHER` |
| RequiresLotMark | `ZZZ-OTHER` |
| WeldedCoil | `ZZZ-OTHER` |

![Contrast](<Expo - Receiving Master Label App ver 1.0.variant-04-contrast.png>)

| Object | Resolved text |
| --- | --- |
| Quantity | 1250 |
| Part ID | 23-12729-008 |
| Barcode2 | 1250 |
| Material Barcode |  |
| Quantity/WeightLabel | Quantity / Weight |
| MaterialIDLabel | Part ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 |
| Left2Textbox | PO Number: PO-ZZZ-OTHER |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | 6229 |
| NormalLabelTagText | MASTER LABEL |
| Text1 | Created By: |
