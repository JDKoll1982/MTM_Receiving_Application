<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-10: ## 2026-12-01 - Removed dead interfaces, a dead model and a dead helper
[DOC-META-END]
-->

# Change Log

## 2026-12-01 - Removed dead interfaces, a dead model and a dead helper

- Deleted the `Module_Volvo/Interfaces/` folder: `IDao_VolvoPart`, `IDao_VolvoShipment`, `IDao_VolvoShipmentLine`. No DAO implemented them and none was registered.
- Deleted `ViewModel_Volvo_ShipmentEntry.FormatRecipientsFromJson`, which nothing called.
- Deleted `Model_EmailRecipient`, which only that helper used.
- Kept `RemovePartFromShipmentCommandHandler`: it is dispatched through `IMediator.Send` from the same view model, so the scan's `unused-type` row is a false finding.
- Source: `cleanup-findings.json` `unused-type` and `unused-member` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Three async void shipment members

- Converted `ViewModel_Volvo_ShipmentEntry.UpdatePartSuggestions`, `AddPart` and `RemovePart` to `Task`. The suggestion refresh is discarded from the generated `partial void` change handler, which already catches; the two commands keep the generated `AddPartCommand` because CommunityToolkit strips a trailing `Async` from the method name.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.

## 2026-12-01 - Convention remediation (specs 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 16 finding(s) resolved.
- `mvvm.thin-codebehind`: 5 finding(s) resolved.
- `async.no-async-void`: 4 finding(s) resolved.
- `xaml.no-raw-fontsize`: 3 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
