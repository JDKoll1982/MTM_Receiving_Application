# Misc - Damaged Daimler Rack ver. 1.0

Decoded by `tools/labelview-parser` from `docs/labelview/label_files/8.5x11_Landscape/Misc - Damaged Daimler Rack ver. 1.0.lbl`.

## Label

- Size: 27940 x 21590 (0.01 mm) = 279.4 x 215.9 mm = 11 x 8.5 in
- Authoring tool: LABELVIEW 2022 - Pro
- Printer: `KONICA MINOLTA A4 Multi Model PS-PPD` ()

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
| Objects | 28675 | graphical objects and geometry |
| Printer | 1592 | printer target |
| RfTagObject | 0 | RF tag payload |
| SummaryInformation | 31225 | rendered preview thumbnail |
| Variables | 4477 | variable and formula records |
| VarsCategories | 2 | variable categories |

## Data sources

| Name | Connection | Query |
| --- | --- | --- |

## Variables

| Variable | Sample values |
| --- | --- |
| Date0 | `10/13/2025` · `(UK)mm/dd/yyyy` · `+0d` |

## Formulas

Each formula is the expression LABELVIEW evaluates at print time. `References` lists the variables the expression reads.

| Formula | Declared for | Expression | References |
| --- | --- | --- | --- |
| DamageFormula | (shared) | `if({Damage} = "", "Enter a description of damage in this box", "" )` | `Damage` |
| DamageInputFormula | (shared) | `if({Damage} = "", "", {Damage} )` | `Damage` |
| DateFormula | (shared) | `if({Damage} = "", "Date: ________________", "Date: " & {Date0} )` | `Damage`, `Date0` |
| EmployeeFormula | (shared) | `if({Employee} = "", "Employee: ____________", "Employee: " & {Employee} )` | `Employee` |

## Objects

Boxes are in millimetres from the top-left corner of the label, matching the raw 0.01 mm values in the JSON.

| Object | Kind | Formula | Content | Left | Top | Width | Height | Rot | Align |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Title | text |  |  | 6.35 | 2.54 | 266.7 | 20.32 | 0° | left |
| Date | text | DateFormula | Date: ________________ | 6.35 | 196.85 | 133.35 | 12.7 | 0° | left |
| Employee | text | EmployeeFormula | Employee: ____________ | 139.7 | 196.85 | 133.35 | 12.7 | 0° | right |
| DamageTitle | text |  | Description of Damages: | 6.35 | 43.18 | 152.4 | 6.35 | 0° | left |
| Damages | text | DamageInputFormula |  | 6.35 | 50.8 | 266.7 | 133.35 | 0° | left |
| Line1 | line |  |  | 0 | 25.4 | 279.4 | 0.5 | 0° | left |
| Line2 | line |  |  | 0 | 190.5 | 279.4 | 0.5 | 0° | left |
| DamagesPlaceholder | text | DamageFormula | Enter a description of damage in this box | 6.35 | 176.68 | 266.7 | 6.35 | 0° | left |
| ReturnToExpo | text |  | Return to Expo Drive \| Attention: Bryce or C… | 6.35 | 27.94 | 266.7 | 12.7 | 0° | left |

### Formula bindings

`Content` above is the value LABELVIEW rendered at design time. The expression shows how it was produced from the input samples.

| Object | Formula | Expression | Input samples |
| --- | --- | --- | --- |
| Date | DateFormula | `if({Damage} = "", "Date: ________________", "Date: " & {Date0} )` | `Date0=10/13/2025` · `Date0=(UK)mm/dd/yyyy` · `Date0=+0d` |
| Employee | EmployeeFormula | `if({Employee} = "", "Employee: ____________", "Employee: " & {Employee} )` |  |
| Damages | DamageInputFormula | `if({Damage} = "", "", {Damage} )` |  |
| DamagesPlaceholder | DamageFormula | `if({Damage} = "", "Enter a description of damage in this box", "" )` |  |

## Validation

- Objects checked: 9
- Errors: 0
- Warnings: 0
- Embedded preview decoded: yes

## Control map

Every parsed control frame, one colour per type: text blue, bar code green, image orange, line purple. This is a parser artefact written beside the untouched LABELVIEW preview.

![Parsed control frames](<Misc - Damaged Daimler Rack ver. 1.0.controls.png>)

## Preview

![Parsed object boxes on the embedded label preview](<Misc - Damaged Daimler Rack ver. 1.0.preview.png>)
