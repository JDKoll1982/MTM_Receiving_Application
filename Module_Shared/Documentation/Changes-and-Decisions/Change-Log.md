<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 13-18: ## 2026-12-04 - Shared date range controls
[DOC-META-END]
-->

# Change Log

## 2026-12-04 - Shared date range controls

- Added `Views/Controls/Control_Shared_DateRangeRow`, the one date range row in the app: an optional caption above each box, two boxes that stretch to the width they are given, and a `to` connector centred in the auto middle column with equal gaps either side.
- Added `Views/Controls/Control_Shared_DateRangeFlyout`, the one popup body that hosts that row, plus an optional preset area, an optional footer note, the apply action, and an optional secondary action.
- Each page keeps its own shortcuts through `PresetContent`, so no filter lost a preset; the page code-behind only closes the flyout on `Applied` or `SecondaryClicked`.

## 2026-12-01 - Private field naming

- Renamed 4 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 5 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - One padding-rule parser and a canonical lookup value

- Added `Model_SharedLookupPrefixPaddingRule.ParseMany`, the single reader of the stored part-number padding rules. It replaces three view-level copies across Receiving and Scanner.
- Added `Model_SharedLookupValidationResult.CanonicalValue`, the "resolved unless blank, else formatted, trimmed" rule the lookup controls had duplicated.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.

## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)

- `xaml.spacing-scale`: 30 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `layout.file-scoped-namespace`: 5 finding(s) resolved.
- `mvvm.thin-codebehind`: 5 finding(s) resolved.
- `naming.static-field-s`: 4 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
