# Expo - Mini Dunnage Label App ver 1.0 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| created_at | `12/3/2026 7:25:51 A` | design-time sample |
| dunnage_type_icon | `` | synthetic |
| dunnage_type_id | `` | synthetic |
| dunnage_type_name | `Raffle` | synthetic |
| employee_number | `6229` | design-time sample |
| id | `178` | design-time sample |
| is_reprint | `1` | synthetic |
| label_number | `` | synthetic |
| load_uuid | `3e07c01e-7172-4cec-9640-3ab3d5ae0f68` | design-time sample |
| location | `U-A0-00` | design-time sample |
| part_id | `Pro Puramax R&O 32-55` | design-time sample |
| part_skid_sequence | `1` | synthetic |
| part_skid_total | `2` | synthetic |
| po_number | `PO-073367` | design-time sample |
| quantity | `55.00` | design-time sample |
| quantity_type | `Gallons` | design-time sample |
| udc10 | `` | synthetic |
| udc2 | `55` | design-time sample |
| udc3 | `` | synthetic |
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
| Text1 | `#000000` black |  |  |  | 58 |
| HeaderText | `#000000` black | yes |  |  | 22 |
| UDC1 Textbox | `#000000` black | yes |  |  | 19 |
| ODC3 Textbox | (no ink) | | | | |
| ODC2 Textbox | `#000000` black | yes |  |  | 19 |
| ODC4 Textbox | (no ink) | | | | |
| Employee Textbox | `#000000` black |  |  |  | 11 |
| Date Textbox | `#000000` black |  |  |  | 11 |
| Label Number Textbox | `#000000` black |  |  |  | 11 |
| Location Textbox | `#000000` black |  |  |  | 11 |
| Quantity Textbox | `#000000` black | yes |  |  | 22 |
| Dunnage Specs Textbox | `#000000` black |  |  |  | 15 |
| Not Inventoried | (no ink) | | | | |
| Text2 | (no ink) | | | | |
| Text3 | `#000000` black |  |  |  | 41 |
| Text4 | `#000000` black |  |  |  | 13 |
| Text5 | `#000000` black |  |  |  | 13 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Expo - Mini Dunnage Label App ver 1.0.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 02 - part_inventory_status = "WIP"

The label is printed when part_inventory_status equals "WIP" (8 expression(s) test for it).

| Override | Value |
| --- | --- |
| part_inventory_status | `WIP` |

![part_inventory_status = "WIP"](<Expo - Mini Dunnage Label App ver 1.0.variant-02-part-inventory-status-wip.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried |  |
| Text3 |  |
| Text4 | *** This MUST be Inventoried into WIP *** |

## 03 - udc_name_10 = "Label Text"

The label is printed when udc_name_10 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_10 | `Label Text` |

![udc_name_10 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-03-udc-name-10-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 04 - udc_name_2 = "Label Text"

The label is printed when udc_name_2 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_2 | `Label Text` |

![udc_name_2 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-04-udc-name-2-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 05 - udc_name_3 = "Label Text"

The label is printed when udc_name_3 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_3 | `Label Text` |

![udc_name_3 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-05-udc-name-3-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 06 - udc_name_4 = "Label Text"

The label is printed when udc_name_4 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_4 | `Label Text` |

![udc_name_4 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-06-udc-name-4-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 07 - udc_name_5 = "Label Text"

The label is printed when udc_name_5 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_5 | `Label Text` |

![udc_name_5 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-07-udc-name-5-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

## 08 - udc_name_6 = "Label Text"

The label is printed when udc_name_6 equals "Label Text" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| udc_name_6 | `Label Text` |

![udc_name_6 = "Label Text"](<Expo - Mini Dunnage Label App ver 1.0.variant-08-udc-name-6-label-text.png>)

| Object | Resolved text |
| --- | --- |
| HeaderText | Pro Puramax R&O 32-55 |
| UDC1 Textbox | Quantity Type: Gallons |
| ODC3 Textbox | Quantity Type: Gallons |
| ODC2 Textbox | Quantity Type: Gallons |
| ODC4 Textbox | Quantity Type: Gallons |
| Employee Textbox | Tag Created By: 6229 |
| Date Textbox | Date: 12/3/2026 7:25:51 A |
| Label Number Textbox | Label: 1 of 2 |
| Location Textbox | Location: U-A0-00 |
| Quantity Textbox | Gallons: 55 |
| Dunnage Specs Textbox | Package Contents |
| Not Inventoried | This does NOT need to be Inventoried |
| Text3 |  |
| Text5 | This does NOT need to be Inventoried |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Text1 - overlaps 'UDC1 Textbox', which has the text at print time
- Text2 - overlaps 'Not Inventoried', which has the text at print time
- Text4 - overlaps 'Text5', which has the text at print time
