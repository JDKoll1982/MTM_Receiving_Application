<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-28
- Quick TOC:
  - Line 20-36: ## 2026-12-10 - A sensitive setting stops nagging, and a read stops re-keying
  - Line 38-59: ## 2026-12-09 - The hub fits four across, and each print type can name its tray
  - Line 61-78: ## 2026-12-09 - The printing settings page opens, and the hub's cards stop sharing a cell
  - Line 80-90: ## 2026-12-10 - The overlay's settings rows leave the manifest
  - Line 92-97: ## 2026-12-07 - Master label path resolution
  - Line 99-104: ## 2026-12-07 - Required label buttons and one label path resolver
  - Line 106-112: ## 2026-12-07 - Sensitive settings: versioned key ring and an honest decrypt failure
  - Line 114-119: ## 2026-12-07 - Footer label button rows setting
  - Line 121-125: ## 2026-12-01 - Private field naming
  - Line 127-133: ## 2026-12-01 - Removed two orphaned settings pages
  - Line 135-149: ## 2026-12-01 - Convention remediation (specs 008, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-28 - Printing settings choose a printer and its Favorite Setting

- **Each print type row now offers only a printer and that printer's Favorite Setting.** Choosing a
  printer reloads its driver's favorite list; a saved favorite the printer no longer offers falls back
  to `Default Setting`, and a row with no printer keeps the favorite box disabled.
- **Removed the tray, paper-type and orientation controls** and their row hints. The favorite's own
  description is shown under the print type name so the operator can tell configurations apart.
- Tests: `ViewModel_Settings_PrintingTests`, `ViewModel_Settings_PrintingTestPrintTests`.

## 2026-12-23 - Printing settings offer paper type and keep edits when leaving

- **The Printing settings page now offers a paper type choice for each print type, alongside its
  tray.** The page reads the driver's media types (for example `Thick 3`), keeps the chosen name and
  driver value in the print setup, and clears a choice the printer no longer offers or that a
  no-tray print type cannot use. Test pages name the chosen paper type too.
- **Edited rows are saved when the operator leaves the page**, so printer, tray, paper type and
  orientation changes are not discarded when navigating away, and a setup changed from the print
  preview's printer dialog is written back to the saved settings.
- Tests: paper type selection and fallback cases in `ViewModel_Settings_PrintingTests`,
  `Helper_PrinterMediaMatchTests`, `Helper_PrinterDevModeTests`, `Model_PrintSetupTests`, and
  `Service_SharedPrintSettingsTests`.

## 2026-12-15 - Multi-term search separator is a user setting

- **Search boxes can now narrow by several terms at once.** A user-scoped setting,
  `Core.Search.TokenDelimiter`, chooses the separator (default `|`) for find-anything boxes, and every
  term separated by it must match a field on the row. The Core Settings hub gained a Search Preferences
  card and page for choosing the character, saved per user through the settings facade.
- Search preferences are wired into Receiving Edit Mode, By Receiver, Part Selection and Receiver
  Selection; Dunnage Edit Mode, image part search and saved-spec selection; Print Saved Labels;
  Ship/Rec Tools (Dunnage Book, Lot Marking and Delivery Schedule); Reconciliation; and the Users,
  Scanner Access and Waitlist Names grids.
- Tests: `Helper_SearchTokensTests`, multi-term cases in `Helper_ReceivingLoadSearchTests` and
  `ViewModel_Settings_Dunnage_WaitlistNamesTests`, `ViewModel_Settings_SearchPreferencesTests`, and
  `ViewModel_Tool_DeliveryScheduleTests`.

## 2026-12-10 - A sensitive setting stops nagging, and a read stops re-keying

- **The startup warning about `System:Core.Database.ConnectionSecret` is fixed at its cause.** The setting
  was declared sensitive and system-scoped, so it lived once for every workstation but was encrypted with a
  key ring that is per-machine and per-Windows-account. The stored row had been written by another PC under
  another Windows profile (its default value, per the audit trail), so no other machine could ever decrypt
  it, and login's cache warm-up reported it on every launch. Nothing in the code read the setting, so the
  manifest entry and its stored rows are gone.
- **A failed read no longer replaces the key.** `ReadKeyForVersion` used to generate a fresh key whenever
  the current key file would not unprotect, which silently orphaned every value already stored under the old
  one — turning "unreadable on this PC" into "unreadable everywhere, forever". Only `Encrypt` creates a key
  now, and `Decrypt` reports the value as unreadable without touching the key ring.
- **A key file that will not unprotect is kept.** Writing a new key moves the old file to
  `settings-key.unreadable.<timestamp>.bin`, deliberately outside the `settings-key.v*` archive pattern, so a
  restored profile could still read what it wrote.
- Tests: a read leaves an unreadable key file byte-for-byte untouched, and an encrypt keeps it aside before
  writing the replacement.

## 2026-12-09 - The hub fits four across, and each print type can name its tray

- **The navigation hub is a four-column, three-row grid.** The cards were re-flowed so Printing follows
  LabelView on the same row instead of starting the next row with an empty cell beside it, and the two
  admin-only cards (Database Config, Scanner Access) close the grid on its last row. Ten cards, ten cells,
  no card sharing another's cell.
- **Each print type on the Printing page chooses its tray.** A tray box sits between the printer and the
  orientation switch, fed from the chosen printer's own paper sources; it is disabled, with the reason in
  its tooltip, when the print type does not use sheet stock (the miniature label), when no printer is chosen
  yet, or when the printer reports no trays. The choice is kept on the setup as `PaperSourceName`, and a
  saved tray the printer no longer offers is dropped when the page opens rather than left to fail the
  pre-print check.
- **The saved-label control remembers its current-user filter.** The manifest gained one user-scoped Bool,
  `Printing.PrintSavedLabels.CurrentOperatorOnly`, defaulting to `true`, so the switch on the shared print
  control survives a restart without a new table or column.
- Files: `Module_Settings.Core/Defaults/settings.manifest.json`,
  `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml` and its code-behind,
  `Module_Settings.Core/Views/View_Settings_Printing.xaml`,
  `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`,
  `Module_Settings.Core/ViewModels/ViewModel_SettingsPrintingRow.cs`.
- Tests: the tray list, its disabled reasons, the choice reaching the setup, and a saved tray being dropped
  when the printer does not offer it.

## 2026-12-09 - The printing settings page opens, and the hub's cards stop sharing a cell

- **Printing settings no longer fails on navigation.** `View_Settings_Printing.xaml` padded its root with
  `{StaticResource PaddingPage}`, a key no dictionary defines, so opening the page threw
  `Cannot find a Resource with the Name/Key PaddingPage` and the hub showed its Error dialog. It now uses
  `PaddingCard` — 24, the same padding every other settings page uses — and the hub's new Printing card
  reaches a page that loads.
- **Scanner Access and Printing no longer draw on top of each other.** Both buttons sat in
  `Grid.Row="2" Grid.Column="1"`, so an admin saw "Scan Print Access" with the two descriptions overlapping.
  The two admin-only cards (Database Config, Scanner Access) now live in a fourth row of their own, and that
  row's height is 0 unless one of them is shown, so an ordinary operator's grid is unchanged.
- **A new guard stops this class of crash at `dotnet test` time.**
  `ConventionGuardTests.PageMarkup_ShouldOnlyNameDefinedTokens_WhenAStaticResourceIsUsed` fails with the
  file and line of any `{StaticResource Padding…/Spacing…/FontSize…}` key that no dictionary defines, which
  the markup compiler cannot catch because the dictionaries are merged at runtime.
- Files: `Module_Settings.Core/Views/View_Settings_Printing.xaml`,
  `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml` and its code-behind,
  `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`.

## 2026-12-10 - The overlay's settings rows leave the manifest

- Five `Receiving.LabelOverlay.*` entries and the `Receiving.UiText.Shell.Overlay` caption are gone from
  `Defaults/settings.manifest.json`, touching no other section. The rows they describe in the MySQL settings
  table were left in place: dropping them is an owner decision and no schema change was made.
- The manifest now carries the print-type setup rows the shared print stack reads
  (`normal-labels`, `mini-labels`, `normal-print-paper`), the legacy per-label setup keys the migration
  reads once, and `Printing.Migration.Completed` as the marker that the migration has run.
- The settings navigation hub and window gained the destination the print-type setup editor needs, so an
  operator can reach it without hunting.
- Feature: the unified print refactor (T126).

## 2026-12-07 - Master label path resolution

- New `Service_SettingsLabelPathResolver` and `Model_SettingsLabelPathRequest`. The master label path resolves in the pinned order: settings-page footer button, then the user-scoped key, then the system-scoped fallback; an empty string means nothing is configured.
- New `Helper_MasterLabelPathRequest` builds the request for each module. Its footer button ids are master-specific (`receiving-master`, `dunnage-master`, `volvo-master`) on purpose: the ordinary footer buttons hold the normal Print Label file, so resolving one of those first would open the wrong label from the master dialog. No master footer button exists yet, so that tier stays empty.
- `Dao_SettingsCoreUser.GetByKeyAsync` is now `virtual` so the resolver can be tested without a database. Signature and behaviour unchanged.
- System fallbacks added to the settings manifest: `Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, `Volvo.Labels.MasterVolvoLabelPath`.
- Feature: `specs/019-master-label-print`.
## 2026-12-07 - Required label buttons and one label path resolver

- The Receiving, Mini Receiving, Dunnage, Mini Dunnage and Volvo footer buttons can no longer be deleted. `Service_SettingsUserLabelButtons.IsRequiredButton` matches by id or label, the LabelView settings page disables Delete with an explanation, and the footer context menu omits it.
- `Core.LabelView.MainWindowButtons` now defaults to five buttons, adding `Mini Dunnage Label`.
- New `IService_SettingsLabelPathResolver` / `Service_SettingsLabelPathResolver` resolves a label file as button, then user key, then system key, falling through a store that does not hold an existing .lbl file. `IService_SettingsUserValues` wraps the user-scoped DAO read so the resolver can be unit tested.
- Manifest gains `Dunnage.Labels.MiniDunnageLabelPath` and `Volvo.Labels.MiniVolvoLabelPath`.

## 2026-12-07 - Sensitive settings: versioned key ring and an honest decrypt failure

- `Service_SettingsEncryptionService` now keeps a key ring: the current key is `settings-key.bin`, every rotation archives the outgoing key as `settings-key.v{N}.bin`, and the current version is always one past the newest archive. No pointer file, and rotating no longer makes the values written before it unreadable.
- Each payload carries the key version that produced it (`v2:<base64>`). Untagged payloads from before this change are still read: every key in the ring is tried.
- `ISettingsEncryptionService.Decrypt` returns `null` instead of `string.Empty` when no key can read the payload. `GetSettingQueryHandler` treats that as a corrupt value: it warns the operator, resets the setting to its default and rewrites the row. The ciphertext is never shown in the message.
- Consequence to know about: a sensitive setting whose key is genuinely lost now visibly returns its default instead of silently reading blank.
- Tests: round trip, version tagging, rotation keeping earlier values, a lost key returning null, an untagged payload, and malformed input.

## 2026-12-07 - Footer label button rows setting

- Added system setting `Core.LabelView.MainWindowButtonRows` (default 1, range 1-3) to the settings manifest and to Core Settings > System Settings.
- The main window footer now renders the label buttons in that many rows of four, and the paging arrows show the current page number between them.
- `Service_SettingsUserLabelButtons.GetButtonRowCountAsync` reads the value and clamps anything out of range.
- Fixed a stale read after saving: the settings row snapshot is now updated by every successful write, so a saved value (not the pre-save one) is read back by the main window and the label-button service.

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

