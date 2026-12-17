# MTM Rack Label Ver. 1.1

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/4x6_Landscape/MTM Rack Label Ver. 1.1.lbl`.

## Label

- Size: 5080 x 7620 (0.01 mm) = 50.8 x 76.2 mm = 2 x 3 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `ZDesigner GC420d Zebra 10` (ZDesigner GC420d Zebra 10)

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 116 | data source and query |
| Database | 2 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 17716 | data-entry dialog (XAML) |
| Format | 80 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 9542 | graphical objects and geometry |
| Printer | 1865 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 8733 | rendered preview thumbnail |
| Variables | 6983 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |
| LabelCounter | `01` · `99` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| @serialqty | (shared) | (no expression stored) |  |
| Arrow | (shared) | `if({RackHeight} = "1", "↑", if({RackHeight} = "0", "↓", ""))` | `RackHeight` |
| Label | (shared) | (no expression stored) |  |
| LabelPreview | (shared) | `"This will generate " & {@serialqty} & " labels."&char(10)&"Ranging from: " &char(10) & {RackLetter} & "-" & {BayLetter} &{RackHeight} &"-" &{StartLocationFormu…` | `@serialqty`, `RackLetter`, `BayLetter`, `RackHeight`, `StartLocationFormula`, `StartLocation` |
| StartLocationFormula | (shared) | (no expression stored) |  |

## Data-entry form

- Title: Form · 450 x 462 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 0 | Label1 |  | Label | LabelPreview |
| 1 | TextInputControl1 | Rack Letter (XX-OO-OO):  | TextInputControl | RackLetter |
| 2 | TextInputControl2 | Bay Letter (OO-XO-OO):  | TextInputControl | BayLetter |
| 3 | TextInputControl3 | Rack Height (OO-OX-OO):  | TextInputControl | RackHeight |
| 4 | TextInputControl4 | Start Location (OO-OO-XX):  | TextInputControl | StartLocation |
| 5 | TextInputControl5 | Stop Location (OO-OO-XX):  | TextInputControl | StopLocation |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Bar Code 1 | barcode | Label |  | 16.53 | 6.26 | 119.35 | 89.08 | 0° | center / middle |
| Text1 | text |  |  | 5.08 | 78.62 | 12.7 | 35.81 | 0° | left / middle |
| Text2 | text | Arrow | ↑ | 134.62 | 78.62 | 12.7 | 35.81 | 0° | right / middle |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Text2 | Arrow | `if({RackHeight} = "1", "↑", if({RackHeight} = "0", "↓", ""))` |  |

## Validation

- Objects checked: 3
- Errors: 0
- Warnings: 4
- Embedded preview decoded: yes
- Warning: Bar Code 1: box (1653,626)-(13588,9534) is clipped by the 5080x7620 label
- Warning: Text1: box (508,7862)-(1778,11443) is entirely off the 5080x7620 label
- Warning: Text2: box (13462,7862)-(14732,11443) is entirely off the 5080x7620 label
- Warning: Text2: no ink inside the predicted box for '↑' (object is off the label)

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<MTM Rack Label Ver. 1.1.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<MTM Rack Label Ver. 1.1.preview.png>)
