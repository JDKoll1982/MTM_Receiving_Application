<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 7-9: ## 2026-12-01 - Private field naming
[DOC-META-END]
-->

# Change Log

## 2026-12-07 - Master label path resolution

- New `Service_SettingsLabelPathResolver` and `Model_SettingsLabelPathRequest`. The master label path resolves in the pinned order: settings-page footer button, then the user-scoped key, then the system-scoped fallback; an empty string means nothing is configured.
- New `Helper_MasterLabelPathRequest` builds the request for each module. Its footer button ids are master-specific (`receiving-master`, `dunnage-master`, `volvo-master`) on purpose: the ordinary footer buttons hold the normal Print Label file, so resolving one of those first would open the wrong label from the master dialog. No master footer button exists yet, so that tier stays empty.
- `Dao_SettingsCoreUser.GetByKeyAsync` is now `virtual` so the resolver can be tested without a database. Signature and behaviour unchanged.
- System fallbacks added to the settings manifest: `Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, `Volvo.Labels.MasterVolvoLabelPath`.
- Feature: `specs/019-master-label-print`.

## 2026-12-01 - Private field naming

- Renamed 8 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Removed two orphaned settings pages

- Deleted `View_Settings_Database` and `View_Settings_Logging` with their view models. Only `.xaml.cs` files existed, they were already excluded from compilation in `MTM_Receiving_Application.csproj`, and nothing navigated to them.
- Removed the two stale `"Database Settings"` and `"Logging Settings"` arms from the title table in `View_Settings_CoreWindow.xaml.cs`. The live surface is `View_Settings_DatabaseConfig`.
- Removed the four `<Compile Remove>` entries that had been hiding the deleted files.
- Source: `cleanup-findings.json` `unused-type` rows, applied by spec `010-convention-dead-code-removal`.

## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015, 016)

- `xaml.spacing-scale`: 37 finding(s) resolved.
- `xaml.no-raw-fontsize`: 13 finding(s) resolved.
- `naming.static-field-s`: 8 finding(s) resolved.
- `mvvm.thin-codebehind`: 6 finding(s) resolved.
- `xaml.pane-display-auto`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
