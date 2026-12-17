# Misc - 6 x 9 Message ver. 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/4x6_Landscape/Misc - 6 x 9 Message ver. 1.0.lbl`.

## Label

- Size: 15240 x 10160 (0.01 mm) = 152.4 x 101.6 mm = 6 x 4 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Zebra 07 GK420d` (Zebra  ZP 450-200 dpi)

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 116 | data source and query |
| Database | 2 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 10878 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 15856 | graphical objects and geometry |
| Printer | 1855 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 107201 | rendered preview thumbnail |
| Variables | 8831 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |
| LabelCount | `99` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| Attention Formula | (shared) | (no expression stored) |  |
| BoxCountForm | (shared) | (no expression stored) |  |
| COChecker-Line1 | (shared) | `if(search({Line1} , "CO-", 1) , "CO Number", if(search({Line1} , "WO-", 1) , "Work Order Number", "") )` | `Line1` |
| COChecker-Line2 | (shared) | `if(search({Line1} , "CO-", 1) , {Line1} , if(search({Line1} , "WO-", 1) , {Line1} , "") )` | `Line1` |
| Large Text | (shared) | `if(and({Line2} = "", {COChecker-Line1} = "") , {Line1} , "")` | `Line2`, `COChecker-Line1`, `Line1` |
| Line1Form | (shared) | `if({COChecker-Line1} = "", if({Line2} = "", "", {Line1} ) , {COChecker-Line1} )` | `COChecker-Line1`, `Line2`, `Line1` |
| Line2Form | (shared) | (no expression stored) |  |
| LowerLabelFormula | (shared) | `if({LowerLabel} = "", "Attention: ", {LowerLabel} & ": ")` | `LowerLabel` |

## Data-entry form

- Title: Form · 450 x 600 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | TextInputControl1 | Line1 | TextInputControl | Line1 |
| 2 | TextInputControl2 | Line2 | TextInputControl | Line2 |
| 3 | TextInputControl4 | LowerLabel | TextInputControl | LowerLabel |
| 4 | TextInputControl3 |   | TextInputControl | Attention: |
| 5 | NumericUpDown1 | How Many | NumericUpDown | @SERIALQTY |
| 6 | CheckBox1 | "Box" Count | CheckBox | Box Counter |
| 7 | TextInputControl3_Copy |   | TextInputControl | BoxName |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Text2 | text |  |  | 3.18 | 3.18 | 146.05 | 84.53 | 0° | left |
| Text3 | text | Attention Formula |  | 76.2 | 89.05 | 73.03 | 8.94 | 0° | left |
| Text0 | text | BoxCountForm |  | 3.18 | 93.52 | 73.03 | 8.94 | 0° | left / middle |
| Text1 | text | Line1Form |  | 3.18 | 5.08 | 146.05 | 40.36 | 0° | left |
| Text4 | text | Line2Form |  | 3.18 | 45.44 | 146.05 | 40.36 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Text1 | Line1Form | `if({COChecker-Line1} = "", if({Line2} = "", "", {Line1} ) , {COChecker-Line1} )` |  |

## Validation

- Objects checked: 5
- Errors: 0
- Warnings: 1
- Embedded preview decoded: yes
- Warning: Text0: box (318,9352)-(7621,10246) is clipped by the 15240x10160 label

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Misc - 6 x 9 Message ver. 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Misc - 6 x 9 Message ver. 1.0.preview.png>)
