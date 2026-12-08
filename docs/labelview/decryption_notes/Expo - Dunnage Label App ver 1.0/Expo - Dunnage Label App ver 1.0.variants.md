# Expo - Dunnage Label App ver 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| created_at | `12/4/2026 9:30:56 A` | design-time sample |
| dunnage_type_icon | `` | synthetic |
| dunnage_type_id | `` | synthetic |
| dunnage_type_name | `Plastic Dunnage` | design-time sample |
| employee_number | `6229` | design-time sample |
| id | `216` | design-time sample |
| is_reprint | `1` | synthetic |
| label_number | `` | synthetic |
| load_uuid | `39d90f4b-1a3b-48dd-826a-fe8f21627f2c` | design-time sample |
| location | `CS-01` | design-time sample |
| part_id | `Tall IM Foldable` | design-time sample |
| part_skid_sequence | `1` | synthetic |
| part_skid_total | `2` | synthetic |
| po_number | `Customer Supplied` | design-time sample |
| quantity | `6.00` | design-time sample |
| quantity_type | `Crates` | design-time sample |
| udc1 | `45` | design-time sample |
| udc10 | `` | synthetic |
| udc2 | `48` | design-time sample |
| udc3 | `50` | design-time sample |
| udc4 | `` | synthetic |
| udc5 | `` | synthetic |
| udc6 | `` | synthetic |
| udc7 | `` | synthetic |
| udc8 | `` | synthetic |
| udc9 | `` | synthetic |
| user_id | `jkoll` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Inventory Status Textbox | `#000000` black | yes |  |  | 34 |
| Text1 | `#000000` black |  |  |  | 100 |
| UDC1 Textbox | `#000000` black | yes |  |  | 22 |
| ODC3 Textbox | `#000000` black | yes |  |  | 22 |
| ODC2 Textbox | `#000000` black | yes |  |  | 22 |
| ODC4 Textbox | (no ink) | | | | |
| Quantity Textbox | `#000000` black | yes |  |  | 74 |
| HeaderText | `#000000` black | yes |  |  | 97 |
| NormalLabelHeader | `#000000` black |  |  |  | 30 |
| NormalLabelTagText | `#000000` black |  |  |  | 50 |
| Employee Textbox | `#000000` black | yes |  |  | 21 |
| Date Textbox | `#000000` black | yes |  |  | 21 |
| Label Number Textbox | `#000000` black | yes |  |  | 21 |
| PO Textbox | `#000000` black | yes |  |  | 20 |
| Not Inventoried | `#000000` black | yes |  |  | 34 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Dunnage Label App ver 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 02 - udc_value_1 = "Single"

The label is printed when udc_value_1 equals "Single" (8 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_value_1 | `Single` |

![udc_value_1 = "Single"](<Expo - Dunnage Label App ver 1.0.variant-02-udc-value-1-single.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Single: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 03 - udc_value_2 = "Single"

The label is printed when udc_value_2 equals "Single" (8 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_value_2 | `Single` |

![udc_value_2 = "Single"](<Expo - Dunnage Label App ver 1.0.variant-03-udc-value-2-single.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Single |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 04 - udc_value_3 = "Single"

The label is printed when udc_value_3 equals "Single" (8 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_value_3 | `Single` |

![udc_value_3 = "Single"](<Expo - Dunnage Label App ver 1.0.variant-04-udc-value-3-single.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Single: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 05 - udc_value_4 = "Single"

The label is printed when udc_value_4 equals "Single" (8 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_value_4 | `Single` |

![udc_value_4 = "Single"](<Expo - Dunnage Label App ver 1.0.variant-05-udc-value-4-single.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Single |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 06 - part_inventory_status = "WIP"

The label is printed when part_inventory_status equals "WIP" (4 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_inventory_status | `WIP` |

![part_inventory_status = "WIP"](<Expo - Dunnage Label App ver 1.0.variant-06-part-inventory-status-wip.png>)

| Object | Resolved text |
| --- | --- |
| Inventory Status Textbox |  |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |

## 07 - udc_name_2 = "Label Text"

The label is printed when udc_name_2 equals "Label Text" (4 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_2 | `Label Text` |

![udc_name_2 = "Label Text"](<Expo - Dunnage Label App ver 1.0.variant-07-udc-name-2-label-text.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

## 08 - udc_name_4 = "Label Text"

The label is printed when udc_name_4 equals "Label Text" (4 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_4 | `Label Text` |

![udc_name_4 = "Label Text"](<Expo - Dunnage Label App ver 1.0.variant-08-udc-name-4-label-text.png>)

| Object | Resolved text |
| --- | --- |
| UDC1 Textbox | Quantity Type: Gallons: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons: Gallons |
| ODC4 Textbox |  |
| Quantity Textbox | Crates: 6 |
| HeaderText | Tall IM Foldable |
| NormalLabelHeader | Manitowoc Tool and Manufacturing |
| NormalLabelTagText | Plastic Dunnage Tag |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/4/2026 9:30:56 A |
| Label Number Textbox | Label: 1 of 2 |
| PO Textbox | PO Number: PO-Customer Supplied |
| Not Inventoried | This does NOT need to be Inventoried |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Text1 - overlaps 'UDC1 Textbox', which has the text at print time
- Inventory Status Textbox - overlaps 'Not Inventoried', which has the text at print time
