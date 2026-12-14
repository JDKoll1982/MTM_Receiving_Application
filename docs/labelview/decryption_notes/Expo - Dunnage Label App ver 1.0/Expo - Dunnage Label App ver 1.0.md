# Expo - Dunnage Label App ver 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Expo - Dunnage Label App ver 1.0.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Receiving Printer Expo` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 2297 | data source and query |
| Database | 902 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 9266 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 101811 | graphical objects and geometry |
| Printer | 12796 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 411721 | rendered preview thumbnail |
| Variables | 52673 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [id],[load_uuid],[part_id],[dunnage_type_name],[quantity],[quantity_type],[po_number],[received_date],[user_id],[employee_number],[location],[part_skid_sequence],[part_skid_total],[created_at],[udc1],[udc2],[udc3],[udc4] FROM [dunnage_label_data]` |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [part_id],[dunnage_type_name],[quantity],[quantity_type],[po_number],[received_date],[user_id],[part_skid_sequence],[part_skid_total] FROM [dunnage_label_data]` |
| Receiving Test | `Type=ODBC;DSN=Receiving Test;Name=Receiving Test;Options=0` | `SELECT [id],[load_uuid],[part_id],[dunnage_type_id],[dunnage_type_name],[dunnage_type_icon],[quantity],[quantity_type],[po_number],[received_date],[user_id],[employee_number],[location],[label_number],[is_reprint],[part_skid_sequence],[part_skid_total],[created_at],[udc1],[udc2],[udc3],[udc4],[udc5],[udc6],[udc7],[udc8],[udc9],[udc10] FROM [dunnage_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| created_at | `12/4/2026 9:30:56 A` · `12/3/2026 12:39:48 PM` · `12/4/2026 9:30:56 AM` |
| dunnage_type_icon |  |
| dunnage_type_id |  |
| dunnage_type_name | `Plastic Dunnage` · `Oils & Lubricants` |
| employee_number | `6229` · `5834` |
| id | `216` · `183` |
| is_reprint |  |
| label_number |  |
| load_uuid | `39d90f4b-1a3b-48dd-826a-fe8f21627f2c` · `06da4eb6-d68f-4b8d-a4a8-5a348e8aec6d` |
| location | `CS-01` |
| part_id | `Tall IM Foldable` · `Draw Lube 47` |
| part_skid_sequence |  |
| part_skid_total |  |
| po_number | `Customer Supplied` · `PO-073424` |
| quantity | `6.00` · `55.00` |
| quantity_type | `Crates` · `Gallons` |
| udc1 | `45` · `Gallons` |
| udc10 |  |
| udc2 | `48` · `55` |
| udc3 | `50` |
| udc4 |  |
| udc5 |  |
| udc6 |  |
| udc7 |  |
| udc8 |  |
| udc9 |  |
| user_id | `jkoll` · `ssnyder` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| date_string | created_at | `"Date: " & {created_at}` | `created_at` |
| dunnage_type_string | dunnage_type_name | `{dunnage_type_name} & " Tag"` | `dunnage_type_name` |
| employee_string | employee_number | `"Tag Created By: " & {employee_number}` | `employee_number` |
| HeaderFormula | load_uuid | `if({udc_name_1} = "Label Text", {udc_value_1},  if({udc_name_2} = "Label Text", {udc_value_2},    if({udc_name_3} = "Label Text", {udc_value_3},      if({udc_na…` | `udc_name_1`, `udc_value_1`, `udc_name_2`, `udc_value_2`, `udc_name_3`, `udc_value_3`, `udc_name_4`, `udc_value_4`, `udc_name_5`, `udc_value_5`, `udc_name_6`, `udc_value_6`, `udc_name_7`, `udc_value_7`, `udc_name_8`, `udc_value_8`, `udc_name_9`, `udc_value_9`, `udc_name_10`, `udc_value_10`, `part_id` |
| inventory_status_string | part_id | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP")), if({part_inventory_status} = "WIP", "…` | `part_inventory_status` |
| label_#_string | part_skid_total | `"Label: " & {part_skid_sequence} & " of " & {part_skid_total}` | `part_skid_sequence`, `part_skid_total` |
| location_string | (shared) | `"Location: " & {location}` | `location` |
| non_inventory_status_string | (shared) | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` | `part_inventory_status` |
| part_inventory_status | part_id | (no expression stored) |  |
| POFiller | po_number | `if(find({po_number} , "Return", 1) , {po_number} , if(find({po_number} , "PO-", 1) , {po_number} , "PO-" & {po_number} ) )` | `po_number` |
| PONumber | po_number | `"PO Number: " & {POFiller}` | `POFiller` |
| quantity_string | (shared) | `{quantity_type} &": " & Ceil({quantity} )` | `quantity_type`, `quantity` |
| ThicknessFormula | (shared) | (no expression stored) |  |
| udc_name_1 | (shared) | (no expression stored) |  |
| udc_name_10 | (shared) | (no expression stored) |  |
| udc_name_2 | (shared) | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` | `udc_value_1`, `udc_value_2`, `udc_value_3`, `udc_value_4`, `udc_name_1` |
| udc_name_3 | (shared) | (no expression stored) |  |
| udc_name_4 | (shared) | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` | `udc_value_1`, `udc_value_2`, `udc_value_3`, `udc_value_4`, `udc_name_3` |
| udc_name_5 | (shared) | (no expression stored) |  |
| udc_name_6 | load_uuid | (no expression stored) |  |
| udc_name_7 | (shared) | (no expression stored) |  |
| udc_name_8 | (shared) | (no expression stored) |  |
| udc_name_9 | (shared) | (no expression stored) |  |
| udc_string_1 | (shared) | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` | `udc_value_1`, `udc_value_2`, `udc_value_3`, `udc_value_4`, `udc_name_2` |
| udc_string_10 | (shared) | `if(or(search({udc_name_10}, "Customer", 1) > 0, or({udc_name_10} = "Label Text", {udc_name_10} & ": " & {udc_value_10} = ": ")), "", {udc_name_10} & ": " & {udc…` | `udc_name_10`, `udc_value_10` |
| udc_string_2 | (shared) | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` | `udc_value_1`, `udc_value_2`, `udc_value_3`, `udc_value_4`, `udc_name_4` |
| udc_string_3 | (shared) | (no expression stored) |  |
| udc_string_4 | (shared) | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` | `udc_value_1`, `udc_value_2`, `udc_value_3`, `udc_value_4` |
| udc_string_5 | (shared) | `if(or(search({udc_name_5}, "Customer", 1) > 0, or({udc_name_5} = "Label Text", {udc_name_5} & ": " & {udc_value_5} = ": ")), "", {udc_name_5} & ": " & {udc_valu…` | `udc_name_5`, `udc_value_5` |
| udc_string_6 | (shared) | `if(or(search({udc_name_6}, "Customer", 1) > 0, or({udc_name_6} = "Label Text", {udc_name_6} & ": " & {udc_value_6} = ": ")), "", {udc_name_6} & ": " & {udc_valu…` | `udc_name_6`, `udc_value_6` |
| udc_string_7 | (shared) | `if(or(search({udc_name_7}, "Customer", 1) > 0, or({udc_name_7} = "Label Text", {udc_name_7} & ": " & {udc_value_7} = ": ")), "", {udc_name_7} & ": " & {udc_valu…` | `udc_name_7`, `udc_value_7` |
| udc_string_8 | (shared) | `if(or(search({udc_name_8}, "Customer", 1) > 0, or({udc_name_8} = "Label Text", {udc_name_8} & ": " & {udc_value_8} = ": ")), "", {udc_name_8} & ": " & {udc_valu…` | `udc_name_8`, `udc_value_8` |
| udc_string_9 | (shared) | `if(or(search({udc_name_9}, "Customer", 1) > 0, or({udc_name_9} = "Label Text", {udc_name_9} & ": " & {udc_value_9} = ": ")), "", {udc_name_9} & ": " & {udc_valu…` | `udc_name_9`, `udc_value_9` |
| udc_value_1 | (shared) | (no expression stored) |  |
| udc_value_10 | (shared) | (no expression stored) |  |
| udc_value_2 | (shared) | (no expression stored) |  |
| udc_value_3 | (shared) | (no expression stored) |  |
| udc_value_4 | (shared) | (no expression stored) |  |
| udc_value_5 | (shared) | (no expression stored) |  |
| udc_value_6 | (shared) | (no expression stored) |  |
| udc_value_7 | (shared) | (no expression stored) |  |
| udc_value_8 | (shared) | (no expression stored) |  |
| udc_value_9 | (shared) | (no expression stored) |  |

## Data-entry form

- Title: Form · 450 x 300 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | TextInputControl1 | Label Line 1:  | TextInputControl | Part Number / Line 1 |
| 2 | TextInputControl2 | Label Line 2:  | TextInputControl | Quantity / Line 2 |
| 3 | TextInputControl2_Copy | PO Number:  | TextInputControl | PO Number |
| 4 | TextInputControl2_Copy1 | Employee ID:  | TextInputControl | Employee |
| 5 | TextInputControl2_Copy2 | Duplicates:  | TextInputControl | Duplicates |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Inventory Status Textbox | text |  |  | 3.15 | 150.37 | 273.53 | 16.71 | 0° | left |
| Text1 | text | ThicknessFormula |  | 3.73 | 168.94 | 133.99 | 45.54 | 0° | left |
| UDC1 Textbox | text | udc_string_1 | Length: 45 | 4.45 | 170.59 | 129.97 | 9.5 | 0° | left |
| ODC3 Textbox | text | udc_string_3 | Depth: 50 | 4.45 | 191.82 | 129.97 | 9.5 | 0° | left |
| ODC2 Textbox | text | udc_string_2 | Width: 48 | 4.45 | 181.2 | 129.97 | 9.5 | 0° | right |
| ODC4 Textbox | text | udc_string_4 |  | 4.45 | 202.46 | 129.97 | 9.5 | 0° | left |
| Quantity Textbox | text | quantity_string | Crates: 6 | 0.74 | 114.68 | 278.66 | 36.19 | 0° | left |
| HeaderText | text | HeaderFormula | Tall IM Foldable | 0 | 63.3 | 279.27 | 51.89 | 0° | left |
| WeldImage | image |  |  | 228.47 | 12.6 | 50.8 | 25.4 | 0° | center / middle |
| NormalLabelHeader | text |  | Manitowoc Tool and Manufacturing | 50.8 | 11.76 | 177.67 | 13.56 | 0° | left |
| Image1 | image |  |  | 0 | 12.7 | 50.8 | 25.4 | 0° | center / middle |
| NormalLabelTagText | text | dunnage_type_string | Plastic Dunnage Tag | 50.01 | 25.3 | 177.67 | 25.63 | 0° | left |
| Line2 | line |  |  | 0 | 166.57 | 279.4 | 0.5 | 0° | left |
| Line1 | line |  |  | 0.61 | 150.37 | 279.4 | 0.5 | 0° | left |
| Employee Textbox | text | employee_string | Tag Created By: 6229 | 143.08 | 192.23 | 129.97 | 8.89 | 0° | left |
| Date Textbox | text | date_string | Date: 12/4/2026 9:30:56 AM | 143.08 | 181.2 | 129.97 | 8.89 | 0° | left |
| Label Number Textbox | text | label_#_string | Label: 1 of 3 | 143.08 | 203.07 | 129.97 | 8.89 | 0° | left |
| PO Textbox | text | PONumber | PO Number: PO-Customer Supplied | 143.08 | 170.59 | 129.97 | 8.89 | 0° | left |
| Line3 | line |  |  | 0.86 | 114.68 | 279.4 | 0.5 | 0° | left |
| Not Inventoried | text | non_inventory_status_string | This does NOT need to be Inventoried | 3.15 | 150.37 | 273.53 | 16.71 | 0° | left |
| Line5 | line |  |  | 140.56 | 166.83 | 0.5 | 49.32 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| UDC1 Textbox | udc_string_1 | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` |  |
| ODC2 Textbox | udc_string_2 | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` |  |
| ODC4 Textbox | udc_string_4 | `if(or(search({udc_value_1} , "Walled", 1) , or(search({udc_value_2} , "Walled", 1) , or(search({udc_value_3} , "Walled", 1) , search({udc_value_4} , "Walled", 1…` |  |
| Quantity Textbox | quantity_string | `{quantity_type} &": " & Ceil({quantity} )` | `quantity_type=Crates` · `quantity_type=Gallons` · `quantity=6.00` · `quantity=55.00` |
| HeaderText | HeaderFormula | `if({udc_name_1} = "Label Text", {udc_value_1},  if({udc_name_2} = "Label Text", {udc_value_2},    if({udc_name_3} = "Label Text", {udc_value_3},      if({udc_na…` | `part_id=Tall IM Foldable` · `part_id=Draw Lube 47` |
| NormalLabelTagText | dunnage_type_string | `{dunnage_type_name} & " Tag"` | `dunnage_type_name=Plastic Dunnage` · `dunnage_type_name=Oils & Lubricants` |
| Employee Textbox | employee_string | `"Tag Created By: " & {employee_number}` | `employee_number=6229` · `employee_number=5834` |
| Date Textbox | date_string | `"Date: " & {created_at}` | `created_at=12/4/2026 9:30:56 A` · `created_at=12/3/2026 12:39:48 PM` · `created_at=12/4/2026 9:30:56 AM` |
| Label Number Textbox | label_#_string | `"Label: " & {part_skid_sequence} & " of " & {part_skid_total}` |  |
| PO Textbox | PONumber | `"PO Number: " & {POFiller}` | `po_number=Customer Supplied` · `po_number=PO-073424` |
| Not Inventoried | non_inventory_status_string | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` |  |

## Validation

- Objects checked: 21
- Errors: 0
- Warnings: 2
- Embedded preview decoded: yes
- Warning: Line1: box (61,15037)-(28001,15087) is clipped by the 27940x21590 label
- Warning: Line3: box (86,11468)-(28026,11518) is clipped by the 27940x21590 label

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Dunnage Label App ver 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Dunnage Label App ver 1.0.preview.png>)
