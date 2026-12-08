# Expo - Mini RECV Label - App ver. 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| employee_number | `6229` | design-time sample |
| initial_location | `V-C0-04` | synthetic |
| LabelCount | `99` | design-time sample |
| packages_per_load | `27` | design-time sample |
| package_type_name | `Boxes` | design-time sample |
| part_description | `2" x 2.69" x 3.62" (3.0#)` | design-time sample |
| part_id | `23-12729-008` | design-time sample |
| part_skid_sequence | `1` | synthetic |
| part_skid_total | `2` | synthetic |
| po_number | `073284` | design-time sample |
| transaction_date | `12/7/2026` | design-time sample |
| unit_of_measure | `LBS` | synthetic |
| vendor_name | `Styrene Products Inc` | design-time sample |
| weight_per_package | `1250.00` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Text9 | `#000000` black |  |  |  | 63 |
| Text12 | `#55A5EB` |  |  |  | 10 |
| Text13 | `#55A5EB` |  |  |  | 10 |
| Text14 | `#55A5EB` |  |  |  | 10 |
| QFCode - DONT DELETE | `#55A5EB` |  |  | yes | 67 |
| Text16 | `#55A5EB` |  |  |  | 10 |
| Text20 | `#55A5EB` |  |  |  | 10 |
| Text11 | `#55A5EB` |  |  |  | 10 |
| DescriptionText | `#000000` black | yes |  |  | 20 |
| POText | `#000000` black | yes |  |  | 20 |
| QuantityText | `#000000` black | yes |  |  | 20 |
| HeatText | `#000000` black | yes |  |  | 20 |
| RCKFormula | `#000000` black |  |  |  | 106 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Mini RECV Label - App ver. 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Text9 |  |
| Text12 | Location: V-C0-04 |
| Text13 | Boxes: 27 (1250.00 LBS Each) |
| Text14 | Vendor: Styrene Products Inc |
| QFCode - DONT DELETE | QF840-3-2 Rev. A. |
| Text16 | Date: 12/7/2026 |
| Text20 | Label Number: 1 of 2 |
| Text11 | Employee: 6229 |
| DescriptionText | Description: 2" x 2.69" x 3.62" (3.0#) |
| POText | PO Number: PO-073284 |
| QuantityText | Weight: 1250 |
| HeatText | Lot / Heat : A12345 |

## 02 - part_id = "RCK25"

The label is printed when part_id equals "RCK25" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_id | `RCK25` |

![part_id = "RCK25"](<Expo - Mini RECV Label - App ver. 1.0.variant-02-part-id-rck25.png>)

| Object | Resolved text |
| --- | --- |
| Text9 |  |
| Text12 | Location: V-C0-04 |
| Text13 | Boxes: 27 (1250.00 LBS Each) |
| Text14 | Vendor: Styrene Products Inc |
| QFCode - DONT DELETE | QF840-3-2 Rev. A. |
| Text16 | Date: 12/7/2026 |
| Text20 | Label Number: 1 of 2 |
| Text11 | Employee: 6229 |
| DescriptionText | Description: 2" x 2.69" x 3.62" (3.0#) |
| QuantityText |  |
| HeatText |  |
| RCKFormula | This MUST be transfered to WC in Visual |

## 03 - po_number = "PO-"

The label is printed when po_number equals "PO-" (1 expression(s) test for it).

| Override | Value |
| --- | --- |
| po_number | `PO-` |

![po_number = "PO-"](<Expo - Mini RECV Label - App ver. 1.0.variant-03-po-number-po.png>)

| Object | Resolved text |
| --- | --- |
| Text9 |  |
| Text12 | Location: V-C0-04 |
| Text13 | Boxes: 27 (1250.00 LBS Each) |
| Text14 | Vendor: Styrene Products Inc |
| QFCode - DONT DELETE | QF840-3-2 Rev. A. |
| Text16 | Date: 12/7/2026 |
| Text20 | Label Number: 1 of 2 |
| Text11 | Employee: 6229 |
| DescriptionText | Description: 2" x 2.69" x 3.62" (3.0#) |
| POText | PO Number: PO- |
| QuantityText | Weight: 1250 |
| HeatText | Lot / Heat : A12345 |

## 04 - Contrast

Every branching variable set to a value none of the expressions test for.

| Override | Value |
| --- | --- |
| part_id | `ZZZ-OTHER` |
| po_number | `ZZZ-OTHER` |
| unit_of_measure | `ZZZ-OTHER` |

![Contrast](<Expo - Mini RECV Label - App ver. 1.0.variant-04-contrast.png>)

| Object | Resolved text |
| --- | --- |
| Text9 |  |
| Text12 | Location: V-C0-04 |
| Text13 | Boxes: 27 (1250.00 ZZZ-OTHER Each) |
| Text14 | Vendor: Styrene Products Inc |
| QFCode - DONT DELETE | QF840-3-2 Rev. A. |
| Text16 | Date: 12/7/2026 |
| Text20 | Label Number: 1 of 2 |
| Text11 | Employee: 6229 |
| DescriptionText | Description: 2" x 2.69" x 3.62" (3.0#) |
| POText | PO Number: ZZZ-OTHER |
| QuantityText | Quantity: 1250 |
| HeatText | Lot / Heat : A12345 |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- RCKFormula - overlaps 'POText', which has the text at print time
