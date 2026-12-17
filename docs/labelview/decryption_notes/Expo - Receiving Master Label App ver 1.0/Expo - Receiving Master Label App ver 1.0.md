# Expo - Receiving Master Label App ver 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Expo - Receiving Master Label App ver 1.0.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Receiving Printer Expo` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 2453 | data source and query |
| Database | 868 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 32292 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 72955 | graphical objects and geometry |
| Printer | 12796 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 411725 | rendered preview thumbnail |
| Variables | 21569 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [id],[module],[operator_employee_number],[operator_name],[work_date],[po_number],[part_id],[location],[piece_quantity],[source_row_count],[lot_numbers],[row_data],[label_index],[created_at],[created_by] FROM [master_label_data]` |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [quantity],[part_id],[part_description],[part_type],[po_number],[unit_of_measure],[employee_number],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |
| Receiving Test | `Type=ODBC;DSN=Receiving Test;Name=Receiving Test;Options=0` | `SELECT [quantity],[part_id],[part_description],[part_type],[po_number],[unit_of_measure],[employee_number],[user_set_customer_name],[user_set_variable],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| Date | `12/07/2026` · `(UK)mm/dd/yyyy` · `+0d` |
| id |  |
| label_index |  |
| location |  |
| lot_numbers |  |
| module | `Receiving` |
| operator_name | `jkoll` |
| row_data |  |
| source_row_count |  |
| user_set_customer_name | `Dalco Metals, Inc.` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| DescriptionFormula | (shared) | `"Description: " & {part_description}` | `part_description` |
| EmployeeFormula | (shared) | `{operator_employee_number}` | `operator_employee_number` |
| PartID | (shared) | `if({RequiresLotMark} = "1", "", {part_id} )` | `RequiresLotMark`, `part_id` |
| POFiller | (shared) | `if(find({po_number} , "Return", 1) , {po_number} , if(find({po_number} , "PO-", 1) , {po_number} , "PO-" & {po_number} ) )` | `po_number` |
| PONumber | (shared) | `"PO Number: " & {POFiller}` | `POFiller` |
| Quantity | (shared) | `Ceil({piece_quantity} )` | `piece_quantity` |
| RequiresLotMark | (shared) | (no expression stored) |  |
| ScrapFormula | (shared) | `"Scrap Type: " & {ScrapLookup}` | `ScrapLookup` |
| ScrapLookup | (shared) | (no expression stored) |  |
| TransactionDate | (shared) | `"Label Created on: " & {work_date}` | `work_date` |
| VendorID | (shared) | (no expression stored) |  |
| VendorName | (shared) | (no expression stored) |  |
| VendorNameFormula | (shared) | `if({po_number} = "Customer Supplied", "Vendor: Customer Supplied" , "Vendor: " & {vendor_name} )` | `po_number`, `vendor_name` |
| WeldCheck | (shared) | `if({WeldedCoil} = "1", "X:\Shipping\Labels - Labelview\SharedData\Images\Weld.png", "X:\Shipping\Labels - Labelview\SharedData\Images\MTM_Logo.png")` | `WeldedCoil` |
| WeldedCoil | (shared) | (no expression stored) |  |

## Data-entry form

- Title: Form · 438 x 499 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | TextInputControl1 | PO Number:  | TextInputControl | PO Number |
| 2 | TextInputControl2 | Part Number:  | TextInputControl | Material ID |
| 3 | TextInputControl3 | Quantity:  | TextInputControl | quantity |
| 4 | TextInputControl4 | Heat:  | TextInputControl | Heat |
| 5 | TextInputControl5 | Employee ID:  | TextInputControl | Employee |
| 10 | CheckBox1 | Master Label? | CheckBox | MasterLabelCheck |
| 11 | TextInputControl6 | Custom Data L-1:  | TextInputControl | Left1Select |
| 12 | TextInputControl6_Copy | Custom Data L-2:  | TextInputControl | Left2Select |
| 13 | TextInputControl6_Copy1 | Custom Data L-3:  | TextInputControl | Left3Select |
| 14 | TextInputControl6_Copy2 | Custom Data R-2:  | TextInputControl | Right2Select |
| 15 | TextInputControl6_Copy3 | Custom Data R-3:  | TextInputControl | Right3Select |
| 16 | TextInputControl6_Copy4 | Custom Data R-1:  | TextInputControl | Right1Select |
| 17 | TextInputControl7 | Duplicates:  | TextInputControl | @serialqty |
| 18 | TextInputControl5_Copy | Special (CoS):  | TextInputControl | Coils on Skid (Optional) |
| 19 | TextInputControl5_Copy1 | Location:  | TextInputControl | Initial Location |
| 20 | TextInputControl5_Copy2 | Label #:  | TextInputControl | Label # |
| 21 | TextInputControl5_Copy3 | Notes:  | TextInputControl | Notes |
| 22 | TextInputControl5_Copy4 | Time:  | TextInputControl | Time |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| WeldImage | image |  |  | 228.47 | 12.6 | 50.8 | 25.4 | 0° | center / middle |
| Quantity | text |  |  | 5.49 | 128.73 | 203.56 | 38.43 | 0° | left |
| Part ID | text | PartID |  | 5.49 | 64.03 | 203.56 | 38.43 | 0° | left |
| Barcode2 | barcode | Quantity | 2500 | 216.16 | 128.75 | 50.29 | 38.43 | 0° | right / middle |
| Material Barcode | barcode | GENFOAM3 |  | 216.76 | 64.03 | 49.69 | 38.43 | 0° | right / middle |
| Image1 | image |  |  | 0 | 12.7 | 50.8 | 25.4 | 0° | center / middle |
| Quantity/WeightLabel | text |  | Quantity / Weight | 5.49 | 117.5 | 203.56 | 10.52 | 0° | left |
| MaterialIDLabel | text |  | Part ID | 5.49 | 51.79 | 203.56 | 10.52 | 0° | left |
| Line2 | line |  |  | 0 | 173.99 | 279.4 | 0.5 | 0° | left |
| RevisionNumberLabel | text |  | QF840-3-1 Rev. B. | 140.41 | 0 | 138.86 | 11.73 | 0° | left |
| Left1TextBox | text | TransactionDate | Label Created on: 12/7/2026 | 5.49 | 175.34 | 133.35 | 12.7 | 0° | left |
| Left2Textbox | text | PONumber | PO Number: PO-073361 | 5.49 | 188.04 | 168.28 | 12.7 | 0° | left |
| Right2TextBox | text | VendorNameFormula | Vendor: Dalco Metals, Inc. | 5.48 | 200.74 | 168.28 | 12.7 | 0° | right |
| Right3TextBox | text | EmployeeFormula | 6229 | 172.7 | 188.82 | 99.44 | 24.61 | 0° | right |
| NormalLabelTagText | text |  | MASTER LABEL | 50.01 | 8.53 | 177.67 | 33.55 | 0° | left |
| Text1 | text |  | Created By: | 172.69 | 175.34 | 99.44 | 13.49 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Quantity |  | `Ceil({piece_quantity} )` |  |
| Part ID | PartID | `if({RequiresLotMark} = "1", "", {part_id} )` |  |
| Barcode2 | Quantity | `Ceil({piece_quantity} )` |  |
| Left1TextBox | TransactionDate | `"Label Created on: " & {work_date}` |  |
| Left2Textbox | PONumber | `"PO Number: " & {POFiller}` |  |
| Right2TextBox | VendorNameFormula | `if({po_number} = "Customer Supplied", "Vendor: Customer Supplied" , "Vendor: " & {vendor_name} )` |  |
| Right3TextBox | EmployeeFormula | `{operator_employee_number}` |  |

## Validation

- Objects checked: 16
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Receiving Master Label App ver 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Receiving Master Label App ver 1.0.preview.png>)
