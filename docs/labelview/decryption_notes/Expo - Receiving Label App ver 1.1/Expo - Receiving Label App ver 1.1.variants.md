# Expo - Receiving Label App ver 1.1 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| Date | `12/08/2026` | design-time sample |
| user_set_customer_name | `Facil North America Inc` | design-time sample |
| user_set_variable | `` | synthetic |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| OldCoilHeader | `#030103` black |  |  |  | 30 |
| OldCoilTagText | `#030103` black |  |  |  | 32 |
| NormalLabelHeader | `#030103` black |  |  |  | 30 |
| Quantity | `#030103` black | yes |  |  | 72 |
| Part ID | `#030103` black | yes |  |  | 72 |
| Barcode2 | `#030103` black |  |  |  | 96 |
| Material Barcode | `#030103` black |  |  |  | 98 |
| Quantity/WeightLabel | `#030103` black |  |  | yes | 31 |
| MaterialIDLabel | `#030103` black |  |  | yes | 31 |
| RevisionNumberLabel | `#030103` black |  |  |  | 10 |
| Left1TextBox | `#030103` black |  |  |  | 25 |
| Left2Textbox | `#030103` black |  |  |  | 25 |
| Left3TextBox | `#030103` black |  |  |  | 25 |
| Right1TexBox | `#030103` black |  |  |  | 25 |
| Right2TextBox | `#030103` black |  |  |  | 24 |
| Right3TextBox | `#C73207` |  |  |  | 24 |
| ScrapType | `#030103` black |  |  |  | 30 |
| Description | `#030103` black |  |  |  | 25 |
| Text1 | `#030103` black |  |  |  | 25 |
| NormalLabelTagText | `#030103` black |  |  |  | 32 |
| Text2 | `#030103` black |  |  |  | 24 |
| Text3 | (no ink) | | | | |
| NarrowPartIDLabel | `#030103` black |  |  | yes | 31 |
| NarrowPartID | `#030103` black | yes |  |  | 72 |
| NarrowQuantityLabel | `#030103` black |  |  | yes | 31 |
| NarrowQuantity | `#030103` black | yes |  |  | 72 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Receiving Label App ver 1.1.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |

## 02 - RequiresLotMark = "1"

The label is printed when RequiresLotMark equals "1" (13 expression(s) test for it).

| Override | Value |
| --- | --- |
| RequiresLotMark | `1` |

![RequiresLotMark = "1"](<Expo - Receiving Label App ver 1.1.variant-02-requireslotmark-1.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel | Quantity / Weight |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |
| NarrowQuantity | 1250 |

## 03 - package_type_name = "Old"

The label is printed when package_type_name equals "Old" (10 expression(s) test for it).

| Override | Value |
| --- | --- |
| package_type_name | `Old` |

![package_type_name = "Old"](<Expo - Receiving Label App ver 1.1.variant-03-package-type-name-old.png>)

| Object | Resolved text |
| --- | --- |
| OldCoilHeader |  |
| OldCoilTagText | Old Tag |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Old: 27 (~1250.00 LBS Each) |
| Right1TexBox |  |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| Text2 | Location: V-C0-04 |
| Text3 |  |

## 04 - is_reprint = "1"

The label is printed when is_reprint equals "1" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| is_reprint | `1` |

![is_reprint = "1"](<Expo - Receiving Label App ver 1.1.variant-04-is-reprint-1.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 | Reprinted: Not Original Label |

## 05 - packages_per_load = "1"

The label is printed when packages_per_load equals "1" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| packages_per_load | `1` |

![packages_per_load = "1"](<Expo - Receiving Label App ver 1.1.variant-05-packages-per-load-1.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 1 @ 1250 LBS |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |

## 06 - part_skid_sequence = "0"

The label is printed when part_skid_sequence equals "0" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_skid_sequence | `0` |

![part_skid_sequence = "0"](<Expo - Receiving Label App ver 1.1.variant-06-part-skid-sequence-0.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 1 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |

## 07 - part_skid_total = "0"

The label is printed when part_skid_total equals "0" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_skid_total | `0` |

![part_skid_total = "0"](<Expo - Receiving Label App ver 1.1.variant-07-part-skid-total-0.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 1 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |

## 08 - part_type = "DEFAULT"

The label is printed when part_type equals "DEFAULT" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_type | `DEFAULT` |

![part_type = "DEFAULT"](<Expo - Receiving Label App ver 1.1.variant-08-part-type-default.png>)

| Object | Resolved text |
| --- | --- |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| Quantity | 1250 |
| Part ID | 961614 |
| Barcode2 | 1250 |
| Material Barcode | 23-12729-008 |
| Quantity/WeightLabel |  |
| MaterialIDLabel | Standard ID |
| RevisionNumberLabel | QF840-3-1 Rev. B. |
| Left1TextBox | Label Created on: 12/8/2026 8:15:00 AM |
| Left2Textbox | PO Number: PO-073424 |
| Left3TextBox | Boxes: 27 (~1250.00 LBS Each) |
| Right1TexBox | Lot Number: A12345 |
| Right2TextBox | Vendor: Dalco Metals, Inc. |
| Right3TextBox | Label Created By: 6229 |
| ScrapType | Scrap Type: Scrap = Steel |
| Description | Description: Coil, 18Ga X 18.600 X 60.000 |
| Text1 | Label Number: 1 of 2 |
| NormalLabelTagText | Receiving Tag |
| Text2 | Location: V-C0-04 |
| Text3 |  |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- NarrowPartID - narrow layout of 'Part ID', which prints
- NarrowQuantity - narrow layout of 'Quantity', which prints
- OldCoilHeader - overlaps 'NormalLabelHeader', which has the text at print time
- OldCoilTagText - overlaps 'NormalLabelTagText', which has the text at print time
- NarrowPartIDLabel - overlaps 'MaterialIDLabel', which has the text at print time
- NarrowQuantityLabel - overlaps 'Quantity/WeightLabel'
