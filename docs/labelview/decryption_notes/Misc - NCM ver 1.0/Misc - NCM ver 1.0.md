# Misc - NCM ver 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Misc - NCM ver 1.0.lbl`.

## Label

- Size: 28360 x 22010 (0.01 mm) = 283.6 x 220.1 mm = 11.17 x 8.67 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `\\mtmanu-dc01\Receiving Printer Expo` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 116 | data source and query |
| Database | 2 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 140 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 583026 | graphical objects and geometry |
| Printer | 12796 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 411721 | rendered preview thumbnail |
| Variables | 4272 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |
| Date | `12/14/2026` · `11/03/2026` · `(UK)mm/dd/yyyy` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Image1 | text | BMP | \\MTMANU-FS01\Expo Drive\Shipping\Labels - L… | 1.22 | 0.03 | 279.4 | 215.9 | 0° | left |
| WorkOrderText | text |  |  | 97.64 | 63.7 | 51.59 | 10.59 | 0° | left |
| Part Text | text | PartNumber |  | 185.88 | 63.7 | 64.92 | 10.59 | 0° | left |
| Quantity Text | text | Quantity | 6310 | 67.08 | 85.8 | 51.59 | 18.34 | 0° | left |
| Defect Text | text | Defect | Incorrect Coil, Already Un-Received from Vis… | 165.74 | 85.8 | 87.73 | 18.34 | 0° | left |
| Date Text | text | Date | 12/14/2026 | 59.82 | 119.35 | 51.59 | 12.78 | 0° | left |
| Employee Text | text | Employee | 6229 | 186.08 | 119.35 | 57.91 | 12.78 | 0° | left |
| Disposition | text | Disposition | Not Inventoried in Visual due to being the i… | 11.84 | 171.6 | 255.7 | 18.34 | 0° | left |

## Validation

- Objects checked: 8
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Misc - NCM ver 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Misc - NCM ver 1.0.preview.png>)
