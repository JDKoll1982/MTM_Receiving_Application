# Expo - Mini Dunnage Label App ver 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/4x6_Landscape/Expo - Mini Dunnage Label App ver 1.0.lbl`.

## Label

- Size: 15240 x 10160 (0.01 mm) = 152.4 x 101.6 mm = 6 x 4 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Zebra 07 GK420d` (Zebra  ZP 450-200 dpi)

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 2241 | data source and query |
| Database | 902 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 9266 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 107961 | graphical objects and geometry |
| Printer | 1855 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 107201 | rendered preview thumbnail |
| Variables | 48925 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [id],[load_uuid],[part_id],[dunnage_type_name],[quantity],[quantity_type],[po_number],[received_date],[user_id],[employee_number],[location],[part_skid_sequence],[part_skid_total],[created_at] FROM [dunnage_label_data]` |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [part_id],[dunnage_type_name],[quantity],[quantity_type],[po_number],[received_date],[user_id],[part_skid_sequence],[part_skid_total] FROM [dunnage_label_data]` |
| Receiving Test | `Type=ODBC;DSN=Receiving Test;Name=Receiving Test;Options=0` | `SELECT [id],[load_uuid],[part_id],[dunnage_type_id],[dunnage_type_name],[dunnage_type_icon],[quantity],[quantity_type],[po_number],[received_date],[user_id],[employee_number],[location],[label_number],[is_reprint],[part_skid_sequence],[part_skid_total],[created_at],[udc1],[udc2],[udc3],[udc4],[udc5],[udc6],[udc7],[udc8],[udc9],[udc10] FROM [dunnage_label_data]` |
| Receiving Application | `TYPE=odbc;DSN=Receiving Application;` | `SELECT [id],[load_uuid],[part_id],[dunnage_type_name],[quantity],[quantity_type],[po_number],[received_date],[user_id],[employee_number],[location],[part_skid_sequence],[part_skid_total],[created_at],[udc1],[udc2],[udc3],[udc4] FROM [dunnage_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| created_at | `12/3/2026 7:25:51 A` · `12/3/2026 7:25:51 AM` |
| dunnage_type_icon |  |
| dunnage_type_id |  |
| dunnage_type_name | `Oils & Lubricants` |
| employee_number | `6229` |
| id | `178` |
| is_reprint |  |
| label_number |  |
| load_uuid | `3e07c01e-7172-4cec-9640-3ab3d5ae0f68` |
| location | `U-A0-00` |
| part_id | `Pro Puramax R&O 32-55` |
| part_skid_sequence |  |
| part_skid_total |  |
| po_number | `PO-073367` |
| quantity | `55.00` |
| quantity_type | `Gallons` |
| udc10 |  |
| udc2 | `55` |
| udc3 |  |
| udc4 |  |
| udc5 |  |
| udc6 |  |
| udc7 |  |
| udc8 |  |
| udc9 |  |
| user_id | `jkoll` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| date_string | created_at | `"Date: " & {created_at}` | `created_at` |
| employee_string | employee_number | `"Tag Created By: " & {employee_number}` | `employee_number` |
| HeaderFormula | dunnage_type_name | `IF({dunnage_type_name} = "Raffle", {part_id}, IF(AND({udc_string_1} = "", AND({udc_string_2} = "", AND({udc_string_3} = "", AND({udc_string_4} = "", AND({udc_st…` | `dunnage_type_name`, `part_id`, `udc_string_1`, `udc_string_2`, `udc_string_3`, `udc_string_4`, `udc_string_5`, `udc_string_6`, `udc_string_7`, `udc_string_8`, `udc_string_9`, `udc_string_10` |
| inventory_status_string | part_id | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP")), if({part_inventory_status} = "WIP", "…` | `part_inventory_status` |
| label_#_string | part_skid_total | `"Label: " & {part_skid_sequence} & " of " & {part_skid_total}` | `part_skid_sequence`, `part_skid_total` |
| location_string | (shared) | `"Location: " & {location}` | `location` |
| non_inventory_status_string | (shared) | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` | `part_inventory_status` |
| part_inventory_status | part_id | (no expression stored) |  |
| quantity_string | (shared) | `{quantity_type} &": " & Ceil({quantity} )` | `quantity_type`, `quantity` |
| RafflePartFormula | (shared) | `if({dunnage_type_name} = "Raffle", "Raffle Tag", if({udc_name_1} = "Label Text", {udc_value_1},  if({udc_name_2} = "Label Text", {udc_value_2},    if({udc_name_…` | `dunnage_type_name`, `udc_name_1`, `udc_value_1`, `udc_name_2`, `udc_value_2`, `udc_name_3`, `udc_value_3`, `udc_name_4`, `udc_value_4`, `udc_name_5`, `udc_value_5`, `udc_name_6`, `udc_value_6`, `udc_name_7`, `udc_value_7`, `udc_name_8`, `udc_value_8`, `udc_name_9`, `udc_value_9`, `udc_name_10`, `udc_value_10`, `part_id` |
| SpecHeaderFormula | (shared) | `if({dunnage_type_name} = "Raffle", "Package Contents", {dunnage_type_name} & " Specifications")` | `dunnage_type_name` |
| udc_name_1 | (shared) | (no expression stored) |  |
| udc_name_10 | (shared) | (no expression stored) |  |
| udc_name_2 | (shared) | (no expression stored) |  |
| udc_name_3 | (shared) | (no expression stored) |  |
| udc_name_4 | (shared) | (no expression stored) |  |
| udc_name_5 | (shared) | (no expression stored) |  |
| udc_name_6 | load_uuid | (no expression stored) |  |
| udc_name_7 | (shared) | (no expression stored) |  |
| udc_name_8 | (shared) | (no expression stored) |  |
| udc_name_9 | (shared) | (no expression stored) |  |
| udc_string_1 | (shared) | (no expression stored) |  |
| udc_string_10 | (shared) | (no expression stored) |  |
| udc_string_2 | (shared) | (no expression stored) |  |
| udc_string_3 | (shared) | (no expression stored) |  |
| udc_string_4 | (shared) | (no expression stored) |  |
| udc_string_5 | (shared) | (no expression stored) |  |
| udc_string_6 | load_uuid | (no expression stored) |  |
| udc_string_7 | (shared) | (no expression stored) |  |
| udc_string_8 | (shared) | (no expression stored) |  |
| udc_string_9 | (shared) | (no expression stored) |  |
| udc_value_1 | (shared) | (no expression stored) |  |
| udc_value_10 | (shared) | `if(or(find({udc_name_10} , "Customer" , 1), or({udc_name_10} = "Label Text" , {udc_name_10} & ":" & {udc_value_10} = ":" )), "", {udc_name_10} & ":" & {udc_valu…` | `udc_name_10`, `udc_value_10` |
| udc_value_2 | (shared) | `if(or(find({udc_name_2} , "Customer" , 1), or({udc_name_2} = "Label Text" , {udc_name_2} & ":" & {udc_value_2} = ":" )), "", {udc_name_2} & ":" & {udc_value_2})` | `udc_name_2`, `udc_value_2` |
| udc_value_3 | (shared) | `if(or(find({udc_name_3} , "Customer" , 1), or({udc_name_3} = "Label Text" , {udc_name_3} & ":" & {udc_value_3} = ":" )), "", {udc_name_3} & ":" & {udc_value_3})` | `udc_name_3`, `udc_value_3` |
| udc_value_4 | (shared) | `if(or(find({udc_name_4} , "Customer" , 1), or({udc_name_4} = "Label Text" , {udc_name_4} & ":" & {udc_value_4} = ":" )), "", {udc_name_4} & ":" & {udc_value_4})` | `udc_name_4`, `udc_value_4` |
| udc_value_5 | (shared) | `if(or(find({udc_name_5} , "Customer" , 1), or({udc_name_5} = "Label Text" , {udc_name_5} & ":" & {udc_value_5} = ":" )), "", {udc_name_5} & ":" & {udc_value_5})` | `udc_name_5`, `udc_value_5` |
| udc_value_6 | (shared) | `if(or(find({udc_name_6} , "Customer" , 1), or({udc_name_6} = "Label Text" , {udc_name_6} & ":" & {udc_value_6} = ":" )), "", {udc_name_6} & ":" & {udc_value_6})` | `udc_name_6`, `udc_value_6` |
| udc_value_7 | (shared) | `if(or(find({udc_name_7} , "Customer" , 1), or({udc_name_7} = "Label Text" , {udc_name_7} & ":" & {udc_value_7} = ":" )), "", {udc_name_7} & ":" & {udc_value_7})` | `udc_name_7`, `udc_value_7` |
| udc_value_8 | (shared) | `if(or(find({udc_name_8} , "Customer" , 1), or({udc_name_8} = "Label Text" , {udc_name_8} & ":" & {udc_value_8} = ":" )), "", {udc_name_8} & ":" & {udc_value_8})` | `udc_name_8`, `udc_value_8` |
| udc_value_9 | (shared) | `if(or(find({udc_name_9} , "Customer" , 1), or({udc_name_9} = "Label Text" , {udc_name_9} & ":" & {udc_value_9} = ":" )), "", {udc_name_9} & ":" & {udc_value_9})` | `udc_name_9`, `udc_value_9` |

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
| Text1 | text |  |  | 6.35 | 33.12 | 139.7 | 39.88 | 0° | left |
| Image1 | image |  |  | 125.12 | 5.08 | 24.38 | 12.7 | 0° | left |
| Line2 | line |  |  | 0 | 82.55 | 152.4 | 0.5 | 0° | left |
| HeaderText | text | HeaderFormula | Pro Puramax R&O 32-55 | 27.58 | 2.54 | 97.54 | 17.78 | 0° | left |
| Line1 | line |  |  | 0 | 22.86 | 152.4 | 0.5 | 0° | left |
| UDC1 Textbox | text | udc_string_1 | Quantity Type:Gallons | 6.35 | 33.12 | 143.15 | 8.23 | 0° | left |
| ODC3 Textbox | text | udc_string_3 |  | 6.35 | 54.2 | 143.15 | 8.23 | 0° | left |
| ODC2 Textbox | text | udc_string_2 | Quantity Amount:55 | 6.35 | 43.66 | 143.15 | 8.23 | 0° | left |
| ODC4 Textbox | text | udc_string_4 |  | 6.35 | 64.77 | 143.15 | 8.23 | 0° | left |
| Employee Textbox | text | employee_string | Tag Created By: 6229 | 78.23 | 84.53 | 70.23 | 4.8 | 0° | left |
| Date Textbox | text | date_string | Date: 12/3/2026 7:25:51 AM | 78.23 | 89.33 | 70.23 | 4.8 | 0° | left |
| Label Number Textbox | text | label_#_string | Label: 1 of 1 | 78.23 | 94.13 | 70.23 | 4.8 | 0° | left |
| Location Textbox | text | location_string | Location: U-A0-00 | 5.08 | 84.53 | 70.23 | 4.8 | 0° | left |
| Quantity Textbox | text | quantity_string | Gallons: 55 | 5.08 | 89.33 | 70.23 | 9.6 | 0° | left |
| Line3 | line |  |  | 0 | 30.48 | 152.4 | 0.5 | 0° | left |
| Dunnage Specs Textbox | text | SpecHeaderFormula | Oils & Lubricants Specifications | 0 | 23.37 | 152.4 | 7.11 | 0° | left |
| Image2 | image |  |  | 3.2 | 5.08 | 24.38 | 12.7 | 0° | left |
| Not Inventoried | text | non_inventory_status_string | This does NOT need to be Inventoried | 3.15 | 150.37 | 273.53 | 16.71 | 0° | left |
| Text2 | text | non_inventory_status_string | This does NOT need to be Inventoried | 3.15 | 150.37 | 273.53 | 16.71 | 0° | left |
| Line4 | line |  |  | 0 | 74.35 | 152.4 | 0.5 | 0° | left |
| Text3 | text |  |  | 8.51 | 76.91 | 10 | 31.15 | 0° | left |
| Text4 | text | inventory_status_string |  | 0 | 74.57 | 152.4 | 8.23 | 0° | left |
| Text5 | text | non_inventory_status_string | This does NOT need to be Inventoried | 0 | 74.57 | 152.4 | 8.23 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| HeaderText | HeaderFormula | `IF({dunnage_type_name} = "Raffle", {part_id}, IF(AND({udc_string_1} = "", AND({udc_string_2} = "", AND({udc_string_3} = "", AND({udc_string_4} = "", AND({udc_st…` | `dunnage_type_name=Oils & Lubricants` · `part_id=Pro Puramax R&O 32-55` |
| Employee Textbox | employee_string | `"Tag Created By: " & {employee_number}` | `employee_number=6229` |
| Date Textbox | date_string | `"Date: " & {created_at}` | `created_at=12/3/2026 7:25:51 A` · `created_at=12/3/2026 7:25:51 AM` |
| Label Number Textbox | label_#_string | `"Label: " & {part_skid_sequence} & " of " & {part_skid_total}` |  |
| Location Textbox | location_string | `"Location: " & {location}` | `location=U-A0-00` |
| Quantity Textbox | quantity_string | `{quantity_type} &": " & Ceil({quantity} )` | `quantity_type=Gallons` · `quantity=55.00` |
| Dunnage Specs Textbox | SpecHeaderFormula | `if({dunnage_type_name} = "Raffle", "Package Contents", {dunnage_type_name} & " Specifications")` | `dunnage_type_name=Oils & Lubricants` |
| Not Inventoried | non_inventory_status_string | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` |  |
| Text2 | non_inventory_status_string | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` |  |
| Text4 | inventory_status_string | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP")), if({part_inventory_status} = "WIP", "…` |  |
| Text5 | non_inventory_status_string | `if(or({part_inventory_status} = "Adjust In", or({part_inventory_status} = "Receive In", {part_inventory_status} = "WIP") ) , "", "This does NOT need to be Inven…` |  |

## Validation

- Objects checked: 23
- Errors: 0
- Warnings: 5
- Embedded preview decoded: yes
- Warning: Not Inventoried: box (315,15037)-(27668,16708) is entirely off the 15240x10160 label
- Warning: Not Inventoried: no ink inside the predicted box for 'This does NOT need to be Inventoried' (object is off the label)
- Warning: Text2: box (315,15037)-(27668,16708) is entirely off the 15240x10160 label
- Warning: Text2: no ink inside the predicted box for 'This does NOT need to be Inventoried' (object is off the label)
- Warning: Text3: box (851,7691)-(1851,10806) is clipped by the 15240x10160 label

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Mini Dunnage Label App ver 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Mini Dunnage Label App ver 1.0.preview.png>)
