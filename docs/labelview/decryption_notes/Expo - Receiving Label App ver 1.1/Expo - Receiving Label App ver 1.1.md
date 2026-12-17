# Expo - Receiving Label App ver 1.1

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Expo - Receiving Label App ver 1.1.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Receiving Printer Expo` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 2665 | data source and query |
| Database | 1080 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 32292 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 114500 | graphical objects and geometry |
| Printer | 12796 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 411725 | rendered preview thumbnail |
| Variables | 32659 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [quantity],[part_id],[part_description],[part_type],[unit_of_measure],[employee_number],[user_set_customer_name],[user_set_variable],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[is_reprint],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [quantity],[part_id],[part_description],[part_type],[po_number],[unit_of_measure],[employee_number],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |
| Receiving Test | `Type=ODBC;DSN=Receiving Test;Name=Receiving Test;Options=0` | `SELECT [quantity],[part_id],[part_description],[part_type],[po_number],[unit_of_measure],[employee_number],[user_set_customer_name],[user_set_variable],[heat],[transaction_date],[initial_location],[packages_per_load],[package_type_name],[weight_per_package],[vendor_name],[part_skid_sequence],[part_skid_total] FROM [receiving_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| Date | `12/08/2026` · `(UK)mm/dd/yyyy` · `+0d` |
| user_set_customer_name | `Facil North America Inc` · `Receiving Application` · `receiving_vendor_variables` |
| user_set_variable |  |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| DescriptionFormula | (shared) | `"Description: " & {part_description}` | `part_description` |
| EmployeeFormula | (shared) | `"Label Created By: " & {employee_number}` | `employee_number` |
| LabelNumberFormula | (shared) | `if(or(or({part_skid_sequence} = "", {part_skid_sequence} = "0"), or({part_skid_total}  = "", {part_skid_total} = "0"))  , "Label Number: 1 of 1", "Label Number:…` | `part_skid_sequence`, `part_skid_total` |
| LocationFormula | user_set_variable | `if({user_set_variable}  = "", "Location: " & {initial_location} , {UserSetVariableName} & ": " & {user_set_variable} )` | `user_set_variable`, `initial_location`, `UserSetVariableName` |
| LotNumberFormula | (shared) | `if(find({package_type_name} , "Old", 1) , "" , "Lot Number: " & {heat} )` | `package_type_name`, `heat` |
| Narrow-PartID | (shared) | `if({RequiresLotMark} = "1", "", {part_type} & " ID")` | `RequiresLotMark`, `part_type` |
| Narrow-PartIDLabel | (shared) | `if({RequiresLotMark} = "1", {part_type} & " ID", "")` | `RequiresLotMark`, `part_type` |
| Narrow-Quantity | (shared) | `if({RequiresLotMark} = "1", {quantity}, "" )` | `RequiresLotMark`, `quantity` |
| Narrow-QuantityLabel | (shared) | `if({RequiresLotMark} = "1", {part_id} , "")` | `RequiresLotMark`, `part_id` |
| NormalHeaderFormula | (shared) | `if(find({package_type_name}  , "Old", 1), "" , "Manitowoc Tool and Manufacturing")` | `package_type_name` |
| OldCoilDateFormula | (shared) | `if(find({package_type_name}  , "Old", 1), "Manitowoc Tool and Manufacturing" , "")` | `package_type_name` |
| OldHeaderFormula | (shared) | `if(find({package_type_name} , "Old", 1) , "Last Used: " & {heat} , "" )` | `package_type_name`, `heat` |
| OldTagFormula | (shared) | `if(find({package_type_name}  , "Old", 1), if({package_type_name}  = "DEFAULT", "Receiving Tag", {package_type_name}  & " Tag") , "")` | `package_type_name` |
| PackageFormula | (shared) | `if({packages_per_load} = "1", {package_type_name}  &": 1 @ " & {quantity} & " " & {unit_of_measure}  , {package_type_name}  &": " & {packages_per_load}  & " (" …` | `packages_per_load`, `package_type_name`, `quantity`, `unit_of_measure`, `weight_per_package` |
| PartTypeForm | (shared) | `if(find({package_type_name} , "Old", 1) , "", if(value({part_type} ) = 0 , "Receiving Tag", if({part_type} = "DEFAULT", "Receiving Tag", {part_type} & " Tag") )…` | `package_type_name`, `part_type` |
| POFiller | (shared) | `if(find({po_number} , "Return", 1) , {po_number} , if(find({po_number} , "PO-", 1) , {po_number} , "PO-" & {po_number} ) )` | `po_number` |
| PONumber | (shared) | `"PO Number: " & {POFiller}` | `POFiller` |
| ReprintFormula | (shared) | `if({is_reprint} = "1", "Reprinted: Not Original Label", "")` | `is_reprint` |
| RequiresLotMark | (shared) | (no expression stored) |  |
| ScrapFormula | (shared) | `"Scrap Type: " & {ScrapLookup}` | `ScrapLookup` |
| ScrapLookup | (shared) | (no expression stored) |  |
| TransactionDate | (shared) | `"Label Created on: " & {transaction_date}` | `transaction_date` |
| UserSetVariableName | (shared) | (no expression stored) |  |
| VendorID | (shared) | (no expression stored) |  |
| VendorName | (shared) | (no expression stored) |  |
| VendorNameFormula | (shared) | `if({po_number} = "Customer Supplied", "Vendor: Customer Supplied" , "Vendor: " & {vendor_name} )` | `po_number`, `vendor_name` |
| WeldCheck | (shared) | `if({WeldedCoil} = "1", "X:\Shipping\Labels - Labelview\SharedData\Images\Weld.png", "X:\Shipping\Labels - Labelview\SharedData\Images\MTM_Logo.png")` | `WeldedCoil` |
| WeldedCoil | (shared) | `if({RequiresLotMark} = "1", "", {part_id} )` | `RequiresLotMark`, `part_id` |
| Wide-PartID | (shared) | (no expression stored) |  |
| Wide-PartIDLabel | (shared) | (no expression stored) |  |
| Wide-Quantity | (shared) | `if({RequiresLotMark} = "1", "", {quantity} )` | `RequiresLotMark`, `quantity` |
| Wide-QuantityLabel | (shared) | `if({RequiresLotMark} = "1",  "Quantity / Weight", "")` | `RequiresLotMark` |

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
| OldCoilHeader | text |  |  | 50.8 | 11.73 | 177.67 | 13.56 | 0° | left |
| OldCoilTagText | text | OldTagFormula |  | 50.01 | 25.3 | 177.67 | 13.56 | 0° | left |
| NormalLabelHeader | text | NormalHeaderFormula | Manitowoc Tool and Manufacturing | 50.39 | 11.73 | 177.67 | 13.56 | 0° | left |
| Quantity | text | Wide-Quantity | 2400 | 5.44 | 113.46 | 203.56 | 30.48 | 0° | left |
| Part ID | text | Wide-PartID | 961614 | 5.66 | 61.47 | 203.56 | 30.48 | 0° | left |
| Barcode2 | barcode | quantity | 0 | 217.98 | 116.82 | 48.47 | 27.13 | 0° | right / middle |
| Material Barcode | barcode | part_id | 961614 | 217.43 | 64.06 | 49.02 | 27.89 | 0° | right / middle |
| Image1 | image |  |  | 0 | 12.7 | 50.8 | 25.4 | 0° | center / middle |
| Quantity/WeightLabel | text | Wide-QuantityLabel | Quantity / Weight | 5.44 | 97.43 | 203.56 | 10.52 | 0° | left |
| MaterialIDLabel | text | Wide-PartIDLabel | Standard ID | 5.49 | 45.42 | 203.56 | 10.52 | 0° | left |
| Line2 | line |  |  | 0 | 173.99 | 279.4 | 0.5 | 0° | left |
| RevisionNumberLabel | text |  | QF840-3-1 Rev. B. | 140.41 | 0 | 138.86 | 11.73 | 0° | left |
| Left1TextBox | text | TransactionDate | Label Created on: 12/8/2026 | 5.49 | 175.34 | 129.82 | 12.7 | 0° | left |
| Left2Textbox | text | PONumber | PO Number: PO-073361 | 5.49 | 188.04 | 129.82 | 12.7 | 0° | left |
| Left3TextBox | text | PackageFormula | Boxes: 1 @ 2400 EA | 5.46 | 200.74 | 129.82 | 12.7 | 0° | left |
| Right1TexBox | text | LotNumberFormula | Lot Number: TC093B908 | 142.32 | 175.34 | 129.82 | 12.7 | 0° | right |
| Right2TextBox | text | VendorNameFormula | Vendor: Facil North America Inc | 142.32 | 188.04 | 129.82 | 12.7 | 0° | right |
| Right3TextBox | text | EmployeeFormula | Label Created By: 6229 | 173.31 | 160.17 | 98.83 | 12.47 | 0° | right |
| ScrapType | text | ScrapFormula | Scrap Type: No Lube Oil | 5.44 | 160.17 | 161.8 | 12.47 | 0° | left |
| Description | text | DescriptionFormula | Description: Nut, Weld M8 x 1.25 * 6.4 | 5.44 | 146.69 | 161.8 | 12.47 | 0° | left |
| Text1 | text | LabelNumberFormula | Label Number: 1 of 1 | 142.32 | 200.74 | 129.82 | 12.7 | 0° | right |
| NormalLabelTagText | text | PartTypeForm | Receiving Tag | 50.39 | 25.3 | 177.67 | 13.56 | 0° | left |
| Text2 | text | LocationFormula | Location: RECV DESK | 173.31 | 146.69 | 98.83 | 12.47 | 0° | right |
| Text3 | text | ReprintFormula |  | 0.03 | 0.03 | 138.86 | 11.73 | 0° | left |
| NarrowPartIDLabel | text |  |  | 56.64 | 45.42 | 152.4 | 10.52 | 0° | left |
| NarrowPartID | text |  |  | 56.82 | 61.47 | 152.4 | 30.48 | 0° | left |
| NarrowQuantityLabel | text |  |  | 56.59 | 97.43 | 152.4 | 10.52 | 0° | left |
| NarrowQuantity | text |  |  | 56.59 | 113.46 | 152.4 | 30.48 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| OldCoilTagText | OldTagFormula | `if(find({package_type_name}  , "Old", 1), if({package_type_name}  = "DEFAULT", "Receiving Tag", {package_type_name}  & " Tag") , "")` |  |
| NormalLabelHeader | NormalHeaderFormula | `if(find({package_type_name}  , "Old", 1), "" , "Manitowoc Tool and Manufacturing")` |  |
| Quantity | Wide-Quantity | `if({RequiresLotMark} = "1", "", {quantity} )` |  |
| Quantity/WeightLabel | Wide-QuantityLabel | `if({RequiresLotMark} = "1",  "Quantity / Weight", "")` |  |
| Left1TextBox | TransactionDate | `"Label Created on: " & {transaction_date}` |  |
| Left2Textbox | PONumber | `"PO Number: " & {POFiller}` |  |
| Left3TextBox | PackageFormula | `if({packages_per_load} = "1", {package_type_name}  &": 1 @ " & {quantity} & " " & {unit_of_measure}  , {package_type_name}  &": " & {packages_per_load}  & " (" …` |  |
| Right1TexBox | LotNumberFormula | `if(find({package_type_name} , "Old", 1) , "" , "Lot Number: " & {heat} )` |  |
| Right2TextBox | VendorNameFormula | `if({po_number} = "Customer Supplied", "Vendor: Customer Supplied" , "Vendor: " & {vendor_name} )` |  |
| Right3TextBox | EmployeeFormula | `"Label Created By: " & {employee_number}` |  |
| ScrapType | ScrapFormula | `"Scrap Type: " & {ScrapLookup}` |  |
| Description | DescriptionFormula | `"Description: " & {part_description}` |  |
| Text1 | LabelNumberFormula | `if(or(or({part_skid_sequence} = "", {part_skid_sequence} = "0"), or({part_skid_total}  = "", {part_skid_total} = "0"))  , "Label Number: 1 of 1", "Label Number:…` |  |
| NormalLabelTagText | PartTypeForm | `if(find({package_type_name} , "Old", 1) , "", if(value({part_type} ) = 0 , "Receiving Tag", if({part_type} = "DEFAULT", "Receiving Tag", {part_type} & " Tag") )…` |  |
| Text2 | LocationFormula | `if({user_set_variable}  = "", "Location: " & {initial_location} , {UserSetVariableName} & ": " & {user_set_variable} )` |  |
| Text3 | ReprintFormula | `if({is_reprint} = "1", "Reprinted: Not Original Label", "")` |  |
| NarrowPartIDLabel |  | `if({RequiresLotMark} = "1", {part_type} & " ID", "")` |  |
| NarrowPartID |  | `if({RequiresLotMark} = "1", "", {part_type} & " ID")` |  |
| NarrowQuantityLabel |  | `if({RequiresLotMark} = "1", {part_id} , "")` |  |
| NarrowQuantity |  | `if({RequiresLotMark} = "1", {quantity}, "" )` |  |

## Validation

- Objects checked: 29
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Receiving Label App ver 1.1.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Receiving Label App ver 1.1.preview.png>)
