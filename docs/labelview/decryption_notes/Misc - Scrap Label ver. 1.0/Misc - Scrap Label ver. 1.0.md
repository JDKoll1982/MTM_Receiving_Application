# Misc - Scrap Label ver. 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Misc - Scrap Label ver. 1.0.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `KONICA MINOLTA bizhub C3110(BF:85:43)` ()

## Container streams

| Stream | Bytes | Used for |
| --- | ---: | --- |
| BackGround | 32 | page background |
| Contents | 116 | data source and query |
| Database | 2 | data source and query |
| DocumentSummaryInformation | 193 | document properties |
| Form | 10442 | data-entry dialog (XAML) |
| Format | 130 | label size |
| General | 12 | not decoded |
| GroupsObjects | 4 | object grouping |
| InputPrintOrder | 18 | input/print order |
| Objects | 22374 | graphical objects and geometry |
| Printer | 1650 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 1164105 | rendered preview thumbnail |
| Variables | 10375 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |
| Date0 | `Friday - May 15, 2026` · `Wednesday - October 15, 2025` · `(UK)ddddd - mmmm dd, yyyy` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| Date Formula | (shared) | `"Date: " &{Date0}` | `Date0` |
| Employee Formula | (shared) | `"Employee: " & {Employee}` | `Employee` |
| Header Formula | (shared) | (no expression stored) |  |
| Material Weight | (shared) | `if({Checkbox} = TRUE , "", "Material Weight: " & {Total Weight} -{Tare Weight}  & " Lbs.")` | `Checkbox`, `Total Weight`, `Tare Weight` |
| No Weight Message | (shared) | (no expression stored) |  |
| Tare Formula | (shared) | `if({Checkbox} = TRUE, "", "Tare Weight: " &{Tare Weight}  & " Lbs.")` | `Checkbox`, `Tare Weight` |
| Total Formula | (shared) | `if({Checkbox} = TRUE, "", "Total Weight: " & {Total Weight} & " Lbs.")` | `Checkbox`, `Total Weight` |

## Data-entry form

- Title: Form · 470 x 600 · Segoe UI 12

| # | Field | Label | Element | Variable |
| ---: | --- | --- | --- | --- |
| 1 | CheckBox | No Weight Needed | CheckBox | Checkbox |
| 2 | TextInputControl1 | Material | TextInputControl | Material |
| 3 | TextInputControl2 | Tare Weight | TextInputControl | Tare Weight |
| 4 | TextInputControl3 | Total Weight | TextInputControl | Total Weight |
| 5 | TextInputControl4 | Employee | TextInputControl | Employee |
| 6 | TextInputControl4_Copy1 | Message L1 | TextInputControl | No Weight Message 1 |
| 7 | TextInputControl4_Copy | Message L2 | TextInputControl | No Weight Message 2 |
| 8 | TextInputControl4_Copy2 | Message L3 | TextInputControl | No Weight Message 3 |
| 9 | TextInputControl4_Copy3 | Message L4 | TextInputControl | No Weight Message 4 |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Text0 | text |  |  | 12.7 | 12.7 | 254 | 25.4 | 0° | left |
| Text1 | text | Tare Formula |  | 12.7 | 50.8 | 254 | 25.4 | 0° | left |
| Text2 | text | Total Formula |  | 12.7 | 76.2 | 254 | 25.4 | 0° | left |
| Text3 | text | Material Weight |  | 12.7 | 101.6 | 254 | 25.4 | 0° | left |
| Text4 | text | Employee Formula | Employee: 6229 | 12.7 | 139.7 | 254 | 19.05 | 0° | left |
| Text5 | text | Date Formula | Date: Friday - May 15, 2026 | 12.7 | 165.1 | 254 | 19.05 | 0° | left |
| Text6 | text | No Weight Message | 5052 AluminumWeight andReturn to ExpoWhen Ga… | 12.7 | 12.7 | 254 | 114.3 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Text1 | Tare Formula | `if({Checkbox} = TRUE, "", "Tare Weight: " &{Tare Weight}  & " Lbs.")` |  |
| Text2 | Total Formula | `if({Checkbox} = TRUE, "", "Total Weight: " & {Total Weight} & " Lbs.")` |  |
| Text3 | Material Weight | `if({Checkbox} = TRUE , "", "Material Weight: " & {Total Weight} -{Tare Weight}  & " Lbs.")` |  |
| Text4 | Employee Formula | `"Employee: " & {Employee}` |  |
| Text5 | Date Formula | `"Date: " &{Date0}` | `Date0=Friday - May 15, 2026` · `Date0=Wednesday - October 15, 2025` · `Date0=(UK)ddddd - mmmm dd, yyyy` |

## Validation

- Objects checked: 7
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Misc - Scrap Label ver. 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Misc - Scrap Label ver. 1.0.preview.png>)
