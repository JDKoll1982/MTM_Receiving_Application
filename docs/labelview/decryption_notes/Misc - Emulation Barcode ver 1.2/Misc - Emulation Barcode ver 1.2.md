# Misc - Emulation Barcode ver 1.2

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/4x6_Landscape/Misc - Emulation Barcode ver 1.2.lbl`.

## Label

- Size: 22013 x 28363 (0.01 mm) = 220.13 x 283.63 mm = 8.67 x 11.17 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Recieving 4050 Tray 1` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 116 | data source and query |
| Database | 2 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 81096 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 86509 | graphical objects and geometry |
| Printer | 12786 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 412985 | rendered preview thumbnail |
| Variables | 60111 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| Barcode 1 | (shared) | (no expression stored) |  |
| Barcode 10 | (shared) | (no expression stored) |  |
| Barcode 2 | (shared) | (no expression stored) |  |
| Barcode 3 | (shared) | (no expression stored) |  |
| Barcode 4 | (shared) | (no expression stored) |  |
| Barcode 5 | (shared) | (no expression stored) |  |
| Barcode 6 | (shared) | (no expression stored) |  |
| Barcode 7 | (shared) | (no expression stored) |  |
| Barcode 8 | (shared) | (no expression stored) |  |
| Barcode 9 | (shared) | (no expression stored) |  |
| Text 1 | (shared) | `if(and({Barcode Type 1} = "Transfer From", {From Location 1} <> "") , "Transfer TO: " & {From Location 1} , if(and({Barcode Type 1} = "Transfer", {To Location 1…` | `Barcode Type 1`, `From Location 1`, `To Location 1`, `Quantity 1` |
| Text 10 | (shared) | `if(and({Barcode Type 10} = "Transfer", {To Location 10} <> "")  , "Transfer from: " & {From Location 10} & " to " & {To Location 10} , if(and({Barcode Type 10} …` | `Barcode Type 10`, `To Location 10`, `From Location 10`, `Quantity 10` |
| Text 2 | (shared) | `if(and({Barcode Type 2} = "Transfer", {To Location 2} <> "")  , "Transfer from: " & {From Location 2} & " to " & {To Location 2} , if(and({Barcode Type 2} = "Tr…` | `Barcode Type 2`, `To Location 2`, `From Location 2`, `Quantity 2` |
| Text 3 | (shared) | `if(and({Barcode Type 3} = "Transfer", {To Location 3} <> "")  , "Transfer from: " & {From Location 3} & " to " & {To Location 3} , if(and({Barcode Type 3} = "Tr…` | `Barcode Type 3`, `To Location 3`, `From Location 3`, `Quantity 3` |
| Text 4 | (shared) | `if(and({Barcode Type 4} = "Transfer", {To Location 4} <> "")  , "Transfer from: " & {From Location 4} & " to " & {To Location 4} , if(and({Barcode Type 4} = "Tr…` | `Barcode Type 4`, `To Location 4`, `From Location 4`, `Quantity 4` |
| Text 5 | (shared) | `if(and({Barcode Type 5} = "Transfer", {To Location 5} <> "")  , "Transfer from: " & {From Location 5} & " to " & {To Location 5} , if(and({Barcode Type 5} = "Tr…` | `Barcode Type 5`, `To Location 5`, `From Location 5`, `Quantity 5` |
| Text 6 | (shared) | `if(and({Barcode Type 6} = "Transfer", {To Location 6} <> "")  , "Transfer from: " & {From Location 6} & " to " & {To Location 6} , if(and({Barcode Type 6} = "Tr…` | `Barcode Type 6`, `To Location 6`, `From Location 6`, `Quantity 6` |
| Text 7 | (shared) | `if(and({Barcode Type 7} = "Transfer", {To Location 7} <> "")  , "Transfer from: " & {From Location 7} & " to " & {To Location 7} , if(and({Barcode Type 7} = "Tr…` | `Barcode Type 7`, `To Location 7`, `From Location 7`, `Quantity 7` |
| Text 8 | (shared) | `if(and({Barcode Type 8} = "Transfer", {To Location 8} <> "")  , "Transfer from: " & {From Location 8} & " to " & {To Location 8} , if(and({Barcode Type 8} = "Tr…` | `Barcode Type 8`, `To Location 8`, `From Location 8`, `Quantity 8` |
| Text 9 | (shared) | `if(and({Barcode Type 9} = "Transfer", {To Location 9} <> "")  , "Transfer from: " & {From Location 9} & " to " & {To Location 9} , if(and({Barcode Type 9} = "Tr…` | `Barcode Type 9`, `To Location 9`, `From Location 9`, `Quantity 9` |

## Data-entry form

- Title: Form · 904 x 566 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | TextInputControl1 | Barcode Type: | TextInputControl | Barcode Type 1 |
| 2 | TextInputControl2 | From or WO: | TextInputControl | From Location 1 |
| 3 | TextInputControl3 | Quantity: | TextInputControl | Quantity 1 |
| 4 | TextInputControl4 | To Location: | TextInputControl | To Location 1 |
| 5 | TextInputControl1_Copy | Barcode Type: | TextInputControl | Barcode Type 2 |
| 6 | TextInputControl3_Copy | Quantity: | TextInputControl | Quantity 2 |
| 7 | TextInputControl2_Copy | From or WO: | TextInputControl | From Location 2 |
| 8 | TextInputControl4_Copy | To Location: | TextInputControl | To Location 2 |
| 9 | TextInputControl2_Copy1 | From or WO: | TextInputControl | From Location 3 |
| 10 | TextInputControl4_Copy1 | To Location: | TextInputControl | To Location 3 |
| 11 | TextInputControl3_Copy1 | Quantity: | TextInputControl | Quantity 3 |
| 12 | TextInputControl1_Copy1 | Barcode Type: | TextInputControl | Barcode Type 3 |
| 13 | TextInputControl1_Copy2 | Barcode Type: | TextInputControl | Barcode Type 4 |
| 14 | TextInputControl3_Copy2 | Quantity: | TextInputControl | Quantity 4 |
| 15 | TextInputControl4_Copy2 | To Location: | TextInputControl | To Location 4 |
| 16 | TextInputControl2_Copy2 | From or WO: | TextInputControl | From Location 4 |
| 17 | TextInputControl1_Copy3 | Barcode Type: | TextInputControl | Barcode Type 6 |
| 18 | TextInputControl3_Copy3 | Quantity: | TextInputControl | Quantity 6 |
| 19 | TextInputControl4_Copy3 | To Location: | TextInputControl | To Location 6 |
| 20 | TextInputControl2_Copy3 | From or WO: | TextInputControl | From Location 6 |
| 21 | TextInputControl1_Copy4 | Barcode Type: | TextInputControl | Barcode Type 8 |
| 22 | TextInputControl3_Copy4 | Quantity: | TextInputControl | Quantity 8 |
| 23 | TextInputControl4_Copy4 | To Location: | TextInputControl | To Location 8 |
| 24 | TextInputControl2_Copy4 | From or WO: | TextInputControl | From Location 8 |
| 25 | TextInputControl1_Copy5 | Barcode Type: | TextInputControl | Barcode Type 10 |
| 26 | TextInputControl3_Copy5 | Quantity: | TextInputControl | Quantity 10 |
| 27 | TextInputControl4_Copy5 | To Location: | TextInputControl | To Location 10 |
| 28 | TextInputControl2_Copy5 | From or WO: | TextInputControl | From Location 10 |
| 29 | TextInputControl1_Copy6 | Barcode Type: | TextInputControl | Barcode Type 9 |
| 30 | TextInputControl3_Copy6 | Quantity: | TextInputControl | Quantity 9 |
| 31 | TextInputControl4_Copy6 | To Location: | TextInputControl | To Location 9 |
| 32 | TextInputControl2_Copy6 | From or WO: | TextInputControl | From Location 9 |
| 33 | TextInputControl1_Copy7 | Barcode Type: | TextInputControl | Barcode Type 7 |
| 34 | TextInputControl3_Copy7 | Quantity: | TextInputControl | Quantity 7 |
| 35 | TextInputControl4_Copy7 | To Location: | TextInputControl | To Location 7 |
| 36 | TextInputControl2_Copy7 | From or WO: | TextInputControl | From Location 7 |
| 37 | TextInputControl1_Copy8 | Barcode Type: | TextInputControl | Barcode Type 5 |
| 38 | TextInputControl3_Copy8 | Quantity: | TextInputControl | Quantity 5 |
| 39 | TextInputControl4_Copy8 | To Location: | TextInputControl | To Location 5 |
| 40 | TextInputControl2_Copy8 | From or WO: | TextInputControl | From Location 5 |
| 41 | TextInputControl5 | Header :  | TextInputControl | Header |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Main Square | text |  |  | 6.35 | 17.2 | 203.2 | 255.85 | 0° | left |
| Barcode 1 | barcode | Barcode 1 | 		002	RECV					002 | 32.5 | 23.37 | 49.31 | 21.59 | 0° | center |
| Text1 | text |  |  | 37.26 | 47.5 | 39.79 | 4.74 | 0° | center |
| Center Line | text |  | 2;0,2;0,2;8195; | 107.95 | 17.19 | 0.5 | 255.86 | 0° | left |
| H Line 1 | text |  | 2;0,2;0,2;8195; | 6.35 | 59.69 | 203.2 | 0.5 | 0° | left |
| H Line 2 | text |  | 2;0,2;0,2;8195; | 6.35 | 113.03 | 203.2 | 0.5 | 0° | left |
| H Line 3 | text |  | 2;0,2;0,2;8195; | 6.35 | 166.37 | 203.2 | 0.5 | 0° | left |
| H Line 4 | text |  | 2;0,2;0,2;8195; | 6.35 | 219.71 | 203.2 | 0.5 | 0° | left |
| Barcode 2 | barcode | Barcode 2 | 		002	RECV					002	R-03 | 128.28 | 23.37 | 60.95 | 21.59 | 0° | center |
| Text2 | text | Text 2 | Transfer from: RECV to R-03 | 131.32 | 47.5 | 54.86 | 4.74 | 0° | center |
| Barcode 3 | barcode | Barcode 3 | 		002	RECV					002	U-A0-00 | 23.18 | 72.39 | 67.94 | 21.59 | 0° | center |
| Text3 | text | Text 3 | Transfer from: RECV to U-A0-00 | 26.42 | 96.52 | 61.46 | 4.74 | 0° | center |
| Barcode 5 | barcode | Barcode 5 | 		002	RECV					002	S-00 | 26.68 | 125.73 | 60.95 | 21.59 | 0° | center |
| Text5 | text | Text 5 | Transfer from: RECV to S-00 | 29.83 | 149.86 | 54.65 | 4.74 | 0° | center |
| Barcode 7 | barcode | Barcode 7 | 		002	RECV					002	T-00 | 26.68 | 181.61 | 60.95 | 21.59 | 0° | center |
| Text7 | text | Text 7 | Transfer from: RECV to T-00 | 29.94 | 205.74 | 54.43 | 4.74 | 0° | center |
| Text9 | text | Text 9 | Transfer from: RECV to U-04 | 29.72 | 259.08 | 54.86 | 4.74 | 0° | center |
| Barcode 9 | barcode | Barcode 9 | 		002	RECV					002	U-04 | 26.68 | 234.95 | 60.95 | 21.59 | 0° | center |
| Barcode 4 | barcode | Barcode 4 | 		002	RECV					002	R-04 | 128.28 | 72.39 | 60.95 | 21.59 | 0° | center |
| Barcode 6 | barcode | Barcode 6 | 		002	RECV					002	R-05 | 128.28 | 125.73 | 60.95 | 21.59 | 0° | center |
| Barcode 8 | barcode | Barcode 8 | 		002	RECV					002	R-06 | 128.28 | 181.61 | 60.95 | 21.59 | 0° | center |
| Barcode 10 | barcode | Barcode 10 | 		002	RECV					002	W-04 | 128.28 | 234.95 | 60.95 | 21.59 | 0° | center |
| Text4 | text | Text 4 | Transfer from: RECV to R-04 | 131.32 | 96.52 | 54.86 | 4.74 | 0° | center |
| Text6 | text | Text 6 | Transfer from: RECV to R-05 | 131.32 | 149.86 | 54.86 | 4.74 | 0° | center |
| Text8 | text | Text 8 | Transfer from: RECV to R-06 | 131.32 | 205.74 | 54.86 | 4.74 | 0° | center |
| Text10 | text | Text 10 | Transfer from: RECV to W-04 | 130.75 | 259.08 | 56 | 4.74 | 0° | center |
| Text11 | text |  |  | 34.54 | 7.32 | 8.34 | 3.47 | 0° | left |
| Text12 | text | Header | Transfer From RECV to OTHER | 6.35 | 5.97 | 203.2 | 10.21 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Text1 |  | `if(and({Barcode Type 1} = "Transfer From", {From Location 1} <> "") , "Transfer TO: " & {From Location 1} , if(and({Barcode Type 1} = "Transfer", {To Location 1…` |  |
| Text2 | Text 2 | `if(and({Barcode Type 2} = "Transfer", {To Location 2} <> "")  , "Transfer from: " & {From Location 2} & " to " & {To Location 2} , if(and({Barcode Type 2} = "Tr…` |  |
| Text3 | Text 3 | `if(and({Barcode Type 3} = "Transfer", {To Location 3} <> "")  , "Transfer from: " & {From Location 3} & " to " & {To Location 3} , if(and({Barcode Type 3} = "Tr…` |  |
| Text5 | Text 5 | `if(and({Barcode Type 5} = "Transfer", {To Location 5} <> "")  , "Transfer from: " & {From Location 5} & " to " & {To Location 5} , if(and({Barcode Type 5} = "Tr…` |  |
| Text7 | Text 7 | `if(and({Barcode Type 7} = "Transfer", {To Location 7} <> "")  , "Transfer from: " & {From Location 7} & " to " & {To Location 7} , if(and({Barcode Type 7} = "Tr…` |  |
| Text9 | Text 9 | `if(and({Barcode Type 9} = "Transfer", {To Location 9} <> "")  , "Transfer from: " & {From Location 9} & " to " & {To Location 9} , if(and({Barcode Type 9} = "Tr…` |  |
| Text4 | Text 4 | `if(and({Barcode Type 4} = "Transfer", {To Location 4} <> "")  , "Transfer from: " & {From Location 4} & " to " & {To Location 4} , if(and({Barcode Type 4} = "Tr…` |  |
| Text6 | Text 6 | `if(and({Barcode Type 6} = "Transfer", {To Location 6} <> "")  , "Transfer from: " & {From Location 6} & " to " & {To Location 6} , if(and({Barcode Type 6} = "Tr…` |  |
| Text8 | Text 8 | `if(and({Barcode Type 8} = "Transfer", {To Location 8} <> "")  , "Transfer from: " & {From Location 8} & " to " & {To Location 8} , if(and({Barcode Type 8} = "Tr…` |  |
| Text10 | Text 10 | `if(and({Barcode Type 10} = "Transfer", {To Location 10} <> "")  , "Transfer from: " & {From Location 10} & " to " & {To Location 10} , if(and({Barcode Type 10} …` |  |

## Validation

- Objects checked: 28
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Misc - Emulation Barcode ver 1.2.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Misc - Emulation Barcode ver 1.2.preview.png>)
