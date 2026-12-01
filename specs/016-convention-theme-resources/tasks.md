# Tasks: Convention Cleanup 9 — Colours Come From The Theme

**Feature**: `016-convention-theme-resources` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)
**Size**: small (21 colour sites, 10 files, 2 documented deviations)

## How the files are owned

The two dictionaries come first; no page can name a resource that does not exist. After that, one
file is one task and every task is `[P]` because no two files share a colour. Build after each
phase and screenshot in both themes.

## Phase 1: Setup

- [x] **T000** Record the baseline: build, test pass count, and light/dark screenshots of the seven
  screens in `plan.md` `## Screens`.
- [x] **T001** Export the 21 rows of `xaml.themeresource-colours` to a working table of
  `file, line, hex, resource` so the audit in T019 has something to check against.

## Phase 2: Foundational — the dictionaries

- [x] **T002** Create `Module_Core/Themes/OverlayBrushes.xaml` with a `ThemeDictionaries` pair. In
  `Light`, `OverlayScrimLight` `#22000000`, `OverlayScrimMedium` `#66000000`, `OverlayScrimStrong`
  `#99000000`, `OverlayScrimOpaque` `#CC000000`, `ChromeTranslucent` `#22000000`. In `Dark`, the
  same keys at one step heavier, `ChromeTranslucent` `#26FFFFFF`.
- [x] **T003** Create `Module_Core/Themes/ChartPalette.xaml` with the ten series brushes at their
  exact current hexes: `ChartSeriesBlue` `#0D6EFD`, `ChartSeriesRed` `#D90429`,
  `ChartSeriesAmber` `#FFC107`, `ChartSeriesGreen` `#28A745`, `ChartSeriesPurple` `#7B1FA2`,
  `ChartSeriesPink` `#E91E63`, `ChartSeriesCyan` `#00BCD4`, `ChartSeriesSea` `#3CB371`,
  `ChartSeriesViolet` `#9370DB`, `ChartSeriesAzure` `#1E90FF`. Header comment: series identity, not
  theme — `StaticResource` by design.
- [x] **T004** Merge both in `App.xaml` after `Spacing.xaml`, and — if
  `MTM_Database_Deployment/MainWindow.xaml` does not inherit the app dictionary — merge them there
  too.
- [x] **T005** Build and launch with zero consumers.

## Phase 3: User Story 1 — the overlay family

- [x] **T006** [P] `View_Shared_ImageLightbox.xaml:11` — `Background="#CC000000"` →
  `Background="{ThemeResource OverlayScrimOpaque}"`
- [x] **T007** [P] `View_Receiving_LabelOverlayDialog.xaml:843` — `#99000000` →
  `{ThemeResource OverlayScrimStrong}`
- [x] **T008** [P] `View_Reporting_PreviewPage.xaml:473` — `#66000000` →
  `{ThemeResource OverlayScrimMedium}`. Skip `View_Reporting_PreviewDialog.xaml` — spec 010 deletes it.
- [x] **T009** [P] `View_Reprint_Main.xaml:51,56` — `#22000000` → `{ThemeResource OverlayScrimLight}`,
  `#40000000` → the medium rung if that is the nearer value, else record a `OverlayScrimSoft` rung.
  Read the surrounding markup first: these two may be a fill and a border on the same element.
- [x] **T010** [P] `View_Volvo_ShipmentEntry.xaml:191-192` — `#FFFFFFFF` →
  `{ThemeResource TextOnAccentFillColorPrimaryBrush}` (or the nearest existing theme brush — check
  what the element sits on); `#33000000` → `{ThemeResource OverlayScrimLight}` or a dedicated
  `OverlayScrimEdge` rung if it is a border.
- [x] **T011** [P] `MainWindow.xaml:104,110` — the two `Setter Value` entries →
  `{ThemeResource ChromeTranslucent}` for hover and a second `ChromeTranslucentPressed` rung for the
  pressed state. Keep the existing comment and extend it to say the value is theme-aware now.

## Phase 4: User Story 2 — the chart palette

- [x] **T012** [P] `View_Tool_DeliverySchedule.xaml:282,286,290,294` — `#0D6EFD`, `#D90429`,
  `#FFC107`, `#28A745` → `{StaticResource ChartSeriesBlue}`, `ChartSeriesRed`, `ChartSeriesAmber`,
  `ChartSeriesGreen`
- [x] **T013** [P] `View_Tool_ReceivingAnalytics.xaml:44,59,74` — `#7B1FA2`, `#E91E63`, `#00BCD4` →
  `ChartSeriesPurple`, `ChartSeriesPink`, `ChartSeriesCyan`
- [x] **T014** [P] `View_Tool_ReceivingAnalyticsTopDays.xaml:215,288,361` — `#3CB371`, `#9370DB`,
  `#1E90FF` → `ChartSeriesSea`, `ChartSeriesViolet`, `ChartSeriesAzure`

## Phase 5: User Story 1 — the one WinUI-critical colour

- [x] **T015** `View_Scanner_Workbench.xaml:405` — `Background="#C42B1C"` →
  `Background="{ThemeResource SystemFillColorCriticalBrush}"`. Screenshot the button; if the theme
  brush changes the foreground contrast, set the matching `Foreground` theme brush in the same task.

## Phase 6: User Story 3 — the recorded decision

- [x] **T016** Add an inline comment above `PaneDisplayMode="Left"` in `MainWindow.xaml:210` and
  `View_Settings_CoreWindow.xaml:37` stating that the pane is pinned because the app runs on fixed
  workstations and primary navigation must not collapse.
- [x] **T017** Add the dated entry to
  `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`: the finding, the rule,
  the product reason for keeping `Left`, and the condition that would reverse it (a window that is
  expected to run narrow).

## Phase 7: Verification

- [x] **T018** Re-run the convention scan: `xaml.themeresource-colours` = 0 outside the resource
  dictionaries; `xaml.pane-display-auto` still reports the two rows, which are now accepted
  deviations.
- [x] **T019** Audit the 21-row table: every row names a resource.
- [x] **T020** `rg -n '#[0-9A-Fa-f]{6,8}' --glob "*.xaml"` over `Module_*/Views`,
  `Module_*/Dialogs`, `Module_Settings.*`, `MainWindow.xaml` — expect only the dictionaries.
- [x] **T021** Screenshot every screen in `plan.md` `## Screens` in **both** themes and compare with
  T000. Record the dark-theme scrim result explicitly (SC-005).

## Phase 8: Documentation — so the next colour names a resource

- [x] **T022** Add the overlay family and the chart palette to
  `Module_Core/Documentation/How-To-Guides/Daily-Tasks.md`: which rung to use for a dimmed overlay,
  and which palette rung to use for a new chart series.
- [x] **T023** Add the rule to the repo's XAML guidance: a colour a page uses is a `ThemeResource`;
  a chart series colour is a `StaticResource` from `ChartPalette.xaml`; the definitions live in
  `Module_Core/Themes/OverlayBrushes.xaml` and `ChartPalette.xaml`. Note that `SystemFillColor*`
  theme brushes cover WinUI semantics and should be preferred over a new hex.
- [x] **T024** Add the one-line rule to every touched module's
  `Documentation/AI-Handoff/Guardrails.md`.
- [x] **T025** Append change notes to every touched module's
  `Documentation/Changes-and-Decisions/Change-Log.md`.
- [x] **T026** Refresh `Last Updated:` in every file touched by T022–T025 plus the
  `DOC-META-START` block of any instruction file edited.

## Validation

- Re-run the convention scan: `xaml.themeresource-colours` = 0 (excluding dictionaries);
  `xaml.pane-display-auto` = 2, both recorded as accepted deviations.
- `dotnet build MTM_Receiving_Application.slnx` — 0 errors; app launches in both themes.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` — pass count
  equal to the baseline.
- Dark-theme scrim screenshot shows the overlay darker than the card (SC-005).
- Chart screenshots are pixel-identical (the palette carries the same hexes).

## Guardrails

- Never change a chart hex. The palette rung must carry the value that was in the page.
- Never use `StaticResource` for a theme-varying colour, and never use `ThemeResource` for a chart
  series colour.
- Never edit `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml`.
- Never add a new hex where a `SystemFillColor*` theme brush already expresses the meaning.
- Never change `PaneDisplayMode` to `Auto` in this spec; the outcome is documentation.
- Never touch a `.xaml.cs` file.
- Do not start spec 017 until this spec's validation block passes.

## Completion Criteria

- Twenty-one colour sites name a resource; both dictionaries exist and are merged.
- Both themes verified, including a dialog scrim in dark.
- `PaneDisplayMode` documented in markup and decided in `Decisions.md`.
- The families and the rule are documented with refreshed `Last Updated`, and every touched
  module's Change-Log and Guardrails record the change.
