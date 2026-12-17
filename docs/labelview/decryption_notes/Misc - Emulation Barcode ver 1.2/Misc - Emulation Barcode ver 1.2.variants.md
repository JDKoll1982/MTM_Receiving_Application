# Misc - Emulation Barcode ver 1.2 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Main Square | `#000000` black |  |  |  | 883 |
| Barcode 1 | `#000000` black |  |  |  | 75 |
| Text1 | `#020166` |  |  |  | 11 |
| Center Line | (no ink) | | | | |
| H Line 1 | (no ink) | | | | |
| H Line 2 | (no ink) | | | | |
| H Line 3 | (no ink) | | | | |
| H Line 4 | (no ink) | | | | |
| Barcode 2 | `#000000` black |  |  |  | 75 |
| Text2 | `#020166` |  |  |  | 11 |
| Barcode 3 | `#000000` black |  |  |  | 73 |
| Text3 | `#000000` black |  |  |  | 8 |
| Barcode 5 | `#000000` black |  |  |  | 70 |
| Text5 | `#000000` black |  |  |  | 6 |
| Barcode 7 | `#000000` black |  |  |  | 67 |
| Text7 | `#000000` black | yes |  |  | 1 |
| Text9 | `#000000` black |  |  |  | 3 |
| Barcode 9 | `#000000` black |  |  |  | 64 |
| Barcode 4 | `#000000` black |  |  |  | 73 |
| Barcode 6 | `#000000` black |  |  |  | 70 |
| Barcode 8 | `#000000` black |  |  |  | 67 |
| Barcode 10 | `#000000` black |  |  |  | 64 |
| Text4 | `#000000` black |  |  |  | 8 |
| Text6 | `#000000` black | yes |  |  | 6 |
| Text8 | `#000000` black | yes |  |  | 1 |
| Text10 | `#000000` black |  |  |  | 3 |
| Text11 | (no ink) | | | | |
| Text12 | `#000000` black |  |  |  | 24 |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<Misc - Emulation Barcode ver 1.2.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Barcode 1 | 		002	RECV					002 |
| Text1 |  |
| Center Line | 2;0,2;0,2;8195; |
| H Line 1 | 2;0,2;0,2;8195; |
| H Line 2 | 2;0,2;0,2;8195; |
| H Line 3 | 2;0,2;0,2;8195; |
| H Line 4 | 2;0,2;0,2;8195; |
| Barcode 2 | 		002	RECV					002	R-03 |
| Text2 |  |
| Barcode 3 | 		002	RECV					002	U-A0-00 |
| Text3 |  |
| Barcode 5 | 		002	RECV					002	S-00 |
| Text5 |  |
| Barcode 7 | 		002	RECV					002	T-00 |
| Text7 |  |
| Text9 |  |
| Barcode 9 | 		002	RECV					002	U-04 |
| Barcode 4 | 		002	RECV					002	R-04 |
| Barcode 6 | 		002	RECV					002	R-05 |
| Barcode 8 | 		002	RECV					002	R-06 |
| Barcode 10 | 		002	RECV					002	W-04 |
| Text4 |  |
| Text6 |  |
| Text8 |  |
| Text10 |  |
| Text12 | Transfer From RECV to OTHER |

### Suppressed objects

These objects would overprint another object, so they are not drawn:

- Main Square - overlaps 'Barcode 1', which has the text at print time
- Text11 - overlaps 'Text12', which has the text at print time
