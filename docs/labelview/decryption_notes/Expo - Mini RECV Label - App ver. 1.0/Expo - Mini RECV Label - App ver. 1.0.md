# Expo - Mini RECV Label - App ver. 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/4x6_Landscape/Expo - Mini RECV Label - App ver. 1.0.lbl`.

## Label

- Size: 15240 x 10160 (0.01 mm) = 152.4 x 101.6 mm = 6 x 4 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Zebra 07 GK420d` (Zebra  ZP 450-200 dpi)

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 2397 | data source and query |
| Database | 974 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 9374 | data-entry dialog (XAML) |
| Format | 78 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 64882 | graphical objects and geometry |
| Printer | 1855 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 107201 | rendered preview thumbnail |
| Variables | 17063 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [quantity],[part_id],[part_description],[po_number],[unit_of_measure],[employee_number],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [quantity],[part_id],[part_description],[po_number],[unit_of_measure],[employee_number],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |
| Receiving Test | `Type=ODBC;DSN=Receiving Test;Name=Receiving Test;Options=0` | `SELECT [quantity],[part_id],[part_description],[po_number],[unit_of_measure],[employee_number],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| employee_number | `6229` |
| initial_location |  |
| LabelCount | `99` |
| packages_per_load | `27` |
| package_type_name | `Boxes` |
| part_description | `2" x 2.69" x 3.62" (3.0#)` · `Nut, Clinch M8 x 1.25` · `part_description` |
| part_id | `23-12729-008` · `part_id` |
| part_skid_sequence |  |
| part_skid_total |  |
| po_number | `073284` · `070353` |
| transaction_date | `12/7/2026` · `11/30/2026` |
| unit_of_measure |  |
| vendor_name | `Styrene Products Inc` · `Prestige Threaded Products` |
| weight_per_package | `1250.00` · `1400.00` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| DateFormula | transaction_date | `"Date: " & {transaction_date}` | `transaction_date` |
| DescriptionFormula | (shared) | `"Description: " & {part_description}` | `part_description` |
| EmployeeFormula | employee_number | `"Employee: " & {employee_number}` | `employee_number` |
| HeatFormula | (shared) | `if({RCK25Formula} = "", "Lot / Heat : " & {heat} , "")` | `RCK25Formula`, `heat` |
| Label#Formula | part_skid_total | `"Label Number: " & {part_skid_sequence}  & " of " & {part_skid_total}` | `part_skid_sequence`, `part_skid_total` |
| LocationFormula | initial_location | `"Location: " & {initial_location}` | `initial_location` |
| PackageFormula | unit_of_measure | `{package_type_name}  &": " & {packages_per_load}  & " (" & {weight_per_package} & " " & {unit_of_measure}  & " Each)"` | `package_type_name`, `packages_per_load`, `weight_per_package`, `unit_of_measure` |
| POFiller | po_number | `if(find({po_number} , "PO-", 1) , {po_number} , "PO-" & {po_number} )` | `po_number` |
| PONumber | po_number | `if(value({po_number}) = 0 , "PO Number: " & {po_number} , "PO Number: " & {POFiller} )` | `po_number`, `POFiller` |
| QuantityFormula | (shared) | `if({RCK25Formula} = "", if({unit_of_measure} = "LBS", "Weight: " & {quantity} , "Quantity: " & {quantity} )  , "" )` | `RCK25Formula`, `unit_of_measure`, `quantity` |
| RCK25Formula | (shared) | `if({part_id} = "RCK25", "This MUST be transfered to WC in Visual", "")` | `part_id` |
| VendorFormula | (shared) | `"Vendor: " & {vendor_name}` | `vendor_name` |

## Data-entry form

- Title: Form · 450 x 326 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | TextInputControl2 | Quantity:  | TextInputControl | quantity |
| 2 | TextInputControl3 | po_number | TextInputControl | po_number |
| 3 | TextInputControl4 | part_skid_total | TextInputControl | part_skid_total |
| 5 | TextInputControl6 | Heat:  | TextInputControl | heat |
| 6 | TextInputControl7 | employee_number | TextInputControl | employee_number |
| 7 | TextInputControl1 | part_id | TextInputControl | part_id |
| 8 | TextInputControl7_Copy | transaction_date | TextInputControl | transaction_date |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Text9 | text |  |  | 6.41 | 2.82 | 133.35 | 31.75 | 0° | center / middle |
| Text12 | text | LocationFormula | Location: RECV | 63.21 | 84.1 | 57.28 | 4.19 | 0° | center |
| Text13 | text | PackageFormula | Boxes: 1 (1250.00 EA Each) | 1.27 | 96.14 | 57.28 | 4.19 | 0° | left |
| Text14 | text | VendorFormula | Vendor: Styrene Products Inc | 1.26 | 90.11 | 57.28 | 4.19 | 0° | center / middle |
| Image1 | image |  |  | 120.47 | 84.1 | 29.72 | 16.21 | 0° | center / middle |
| QFCode - DONT DELETE | text |  | QF840-3-2 Rev. A. | 145.77 | 2.82 | 4.37 | 19.74 | 90° | left |
| Text16 | text | DateFormula | Date: 12/7/2026 | 1.27 | 84.12 | 57.28 | 4.19 | 0° | left |
| Text20 | text | Label#Formula | Label Number: 1 of 2 | 63.22 | 96.11 | 57.28 | 4.19 | 0° | left |
| Text11 | text | EmployeeFormula | Employee: 6229 | 63.22 | 90.09 | 57.28 | 4.19 | 0° | left |
| LowLine | line |  |  | 0 | 82.55 | 152.4 | 0.5 | 0° | left |
| DescriptionText | text | DescriptionFormula | Description: 2" x 2.69" x 3.62" (3.0#) | 3.1 | 72.62 | 146.2 | 8.61 | 0° | left |
| POText | text | PONumber | PO Number: PO-073284 | 3.1 | 49.3 | 146.2 | 8.61 | 0° | left |
| QuantityText | text | QuantityFormula | Quantity: 1250 | 3.1 | 37.64 | 146.2 | 8.61 | 0° | left |
| HeatText | text | HeatFormula | Lot / Heat : N/A | 3.1 | 60.96 | 146.2 | 8.61 | 0° | left |
| RCKFormula | text | RCK25Formula |  | 3.1 | 37.64 | 146.2 | 31.93 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Text12 | LocationFormula | `"Location: " & {initial_location}` |  |
| Text13 | PackageFormula | `{package_type_name}  &": " & {packages_per_load}  & " (" & {weight_per_package} & " " & {unit_of_measure}  & " Each)"` | `package_type_name=Boxes` · `packages_per_load=27` · `weight_per_package=1250.00` · `weight_per_package=1400.00` |
| Text14 | VendorFormula | `"Vendor: " & {vendor_name}` | `vendor_name=Styrene Products Inc` · `vendor_name=Prestige Threaded Products` |
| Text16 | DateFormula | `"Date: " & {transaction_date}` | `transaction_date=12/7/2026` · `transaction_date=11/30/2026` |
| Text20 | Label#Formula | `"Label Number: " & {part_skid_sequence}  & " of " & {part_skid_total}` |  |
| Text11 | EmployeeFormula | `"Employee: " & {employee_number}` | `employee_number=6229` |
| DescriptionText | DescriptionFormula | `"Description: " & {part_description}` | `part_description=2" x 2.69" x 3.62" (3.0#)` · `part_description=Nut, Clinch M8 x 1.25` · `part_description=part_description` |
| POText | PONumber | `if(value({po_number}) = 0 , "PO Number: " & {po_number} , "PO Number: " & {POFiller} )` | `po_number=073284` · `po_number=070353` |
| QuantityText | QuantityFormula | `if({RCK25Formula} = "", if({unit_of_measure} = "LBS", "Weight: " & {quantity} , "Quantity: " & {quantity} )  , "" )` | `part_id=23-12729-008` · `part_id=part_id` |
| HeatText | HeatFormula | `if({RCK25Formula} = "", "Lot / Heat : " & {heat} , "")` | `part_id=23-12729-008` · `part_id=part_id` |
| RCKFormula | RCK25Formula | `if({part_id} = "RCK25", "This MUST be transfered to WC in Visual", "")` | `part_id=23-12729-008` · `part_id=part_id` |

## Validation

- Objects checked: 15
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Mini RECV Label - App ver. 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Mini RECV Label - App ver. 1.0.preview.png>)
