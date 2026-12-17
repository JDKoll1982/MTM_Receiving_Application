# MTM Rack Label Ver. 1.1 - print variants

Each image below is the parsed label rendered with mock data, one per print scenario the label's own expressions test for. Overrides win over the mock baseline.

## Mock baseline

| Variable | Mock value | From |
| --- | --- | --- |
| LabelCounter | `01` | design-time sample |
## Text colours and styles

Measured from the label's own rendered preview, because the typeface lives in a shared prototype and the per-object style record is not decoded yet.

| Object | Colour | Bold | Italic | Underlined | Cap height (px) |
| --- | --- | --- | --- | --- | ---: |
| Bar Code 1 | `#000000` black |  |  |  | 78 |
| Text1 | (no ink) | | | | |
| Text2 | (no ink) | | | | |

## 01 - Default

Every variable at its design-time sample or a synthetic value.

![Default](<MTM Rack Label Ver. 1.1.variant-01-default.png>)

| Object | Resolved text |
| --- | --- |
| Bar Code 1 |  |
| Text1 |  |
| Text2 | ↑ |

## 02 - RackHeight = "0"

The label is printed when RackHeight equals "0" (2 expression(s) test for it).

| Override | Value |
| --- | --- |
| RackHeight | `0` |

![RackHeight = "0"](<MTM Rack Label Ver. 1.1.variant-02-rackheight-0.png>)

| Object | Resolved text |
| --- | --- |
| Bar Code 1 |  |
| Text1 |  |
| Text2 | ↓ |

## 03 - Contrast

Every branching variable set to a value none of the expressions test for.

| Override | Value |
| --- | --- |
| RackHeight | `ZZZ-OTHER` |

![Contrast](<MTM Rack Label Ver. 1.1.variant-03-contrast.png>)

| Object | Resolved text |
| --- | --- |
| Bar Code 1 |  |
| Text1 |  |
| Text2 |  |
