# Expo - Volvo Label App ver 1.1

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Expo - Volvo Label App ver 1.1.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Recieving-Temp` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 1275 | data source and query |
| Database | 678 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 32292 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 86448 | graphical objects and geometry |
| Printer | 12760 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 411725 | rendered preview thumbnail |
| Variables | 7441 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |
| MTM Receiving Application | `Type=ODBC;DSN=MTM Receiving Application;Name=MTM Receiving Application;Options=0` | `SELECT [id],[shipment_id],[shipment_number],[shipment_date],[part_number],[quantity],[skid_number],[total_skids],[part_description],[employee_number],[created_at],[updated_at] FROM [volvo_generated_label_data]` |
| Receiving Application | `Type=ODBC;DSN=Receiving Application;Name=Receiving Application;Options=0` | `SELECT [part_number],[quantity],[skid_number],[total_skids],[part_description],[employee_number],[created_at] FROM [volvo_generated_label_data]` |

## Variables

| Variable | Sample values |
| --- | --- |
| Date | `06/09/2026` · `(UK)mm/dd/yyyy` · `+0d` |
| part_number |  |
| skid_number |  |
| total_skids |  |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| DateFormula | (shared) | `if({created_at} = "",  {Date} , {created_at} )` | `created_at`, `Date` |
| DescriptionFormula | (shared) | `"Description: " & {part_description}` | `part_description` |
| EmployeeFormula | (shared) | `"Received By: " & {employee_number}` | `employee_number` |
| LabelNumberFormula | (shared) | `"Label Number: " & {skid_number}   & " of " & {total_skids}` | `skid_number`, `total_skids` |
| PartFormula | (shared) | `if({part_number} = "", "Empty", {part_number} )` | `part_number` |
| TransactionDate | (shared) | `"Date: " & {DateFormula}` | `DateFormula` |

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
| NormalLabel | text |  |  | 50.8 | 11.84 | 177.67 | 13.56 | 0° | left |
| Quantity | text | Quantity | 0 | 5.44 | 119.84 | 203.56 | 41.91 | 0° | left |
| Part ID | text | PartFormula | Empty | 5.44 | 59.74 | 203.56 | 41.91 | 0° | left |
| Barcode2 | barcode | Quantity | 0 | 216.84 | 119.84 | 49.61 | 41.9 | 0° | right / middle |
| Material Barcode | barcode | PartFormula | Empty | 211.42 | 57.05 | 55.03 | 41.9 | 0° | right / middle |
| Image1 | image |  |  | 0 | 12.7 | 50.8 | 25.4 | 0° | center / middle |
| Image2 | image |  |  | 228.47 | 12.7 | 50.8 | 25.4 | 0° | center / middle |
| Quantity/WeightLabel | text |  | Quantity | 5.44 | 105.46 | 203.56 | 10.52 | 0° | left |
| MaterialIDLabel | text |  | Dunnage ID | 5.44 | 45.42 | 203.56 | 10.52 | 0° | left |
| Line2 | line |  |  | 0 | 173.99 | 279.4 | 0.5 | 0° | left |
| RevisionNumberLabel | text |  | QF840-3-1 Rev. B. | 241.96 | 3.4 | 31.96 | 4.19 | 0° | left |
| Left1TextBox | text | TransactionDate | Date: 06/09/2026 | 2.57 | 189.84 | 133.35 | 12.47 | 0° | left |
| Right3TextBox | text | EmployeeFormula | Received By: 0 | 170.64 | 189.84 | 101.47 | 12.47 | 0° | right |
| Description | text | DescriptionFormula | Description:  | 2.57 | 176.45 | 269.54 | 12.47 | 0° | left |
| Text1 | text | LabelNumberFormula | Label Number: 0 of 0 | 2.57 | 200.99 | 269.54 | 12.47 | 0° | right |
| PartTypeTextbox | text |  | V-EMB Tag | 50.01 | 25.4 | 177.67 | 13.56 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Part ID | PartFormula | `if({part_number} = "", "Empty", {part_number} )` |  |
| Material Barcode | PartFormula | `if({part_number} = "", "Empty", {part_number} )` |  |
| Left1TextBox | TransactionDate | `"Date: " & {DateFormula}` | `Date=06/09/2026` · `Date=(UK)mm/dd/yyyy` · `Date=+0d` |
| Right3TextBox | EmployeeFormula | `"Received By: " & {employee_number}` |  |
| Description | DescriptionFormula | `"Description: " & {part_description}` |  |
| Text1 | LabelNumberFormula | `"Label Number: " & {skid_number}   & " of " & {total_skids}` |  |

## Validation

- Objects checked: 16
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Expo - Volvo Label App ver 1.1.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Expo - Volvo Label App ver 1.1.preview.png>)
