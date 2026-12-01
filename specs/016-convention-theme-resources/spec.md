# Feature Specification: Convention Cleanup 9 — Colours Come From The Theme

**Spec series**: 9 of 10 in the `convention-violations.json` remediation run
**Source findings**: `xaml.themeresource-colours` (21 violations), `xaml.pane-display-auto` (2 violations)
**Run order**: after [015-spacing-scale](../015-convention-spacing-scale/spec.md), before
[017-guardrails-and-docs](../017-convention-guardrails-and-docs/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A scrim is one colour, defined once, in both themes (Priority: P1)

Six overlay colours are hard-coded hex today: `#CC000000`, `#99000000`, `#66000000`, `#33000000`,
`#22000000`, `#40000000`. They are the same idea — a dark scrim behind a dialog — at six different
opacities, each typed directly into the page that happens to need it. Adding a seventh overlay
means guessing an alpha. In the light theme they are the only thing that reads correctly; in the
dark theme a black scrim over a dark card is invisible. After this work each is a named theme
resource with a Light and a Dark value.

**Why this priority**: an overlay scrim is the one colour a page uses structurally, and six
hand-typed alphas means the app has six different "dimmed" states. It is also the only finding in
this scan that is already wrong in the dark theme.

**Independent Test**: `rg -n '#[0-9A-Fa-f]{6,8}' --glob "*.xaml"` over the module view and dialog
folders returns no hit outside the resource dictionaries.

**Acceptance Scenarios**:

1. **Given** `View_Shared_ImageLightbox.xaml:11` sets `#CC000000` and
   `View_Receiving_LabelOverlayDialog.xaml:843` sets `#99000000`, **When** converted, **Then** both
   name a resource from one overlay family and the heavier overlay is the "strong" rung.
2. **Given** `MainWindow.xaml` uses `#26FFFFFF` and `#3DFFFFFF` for its header chrome, **When**
   converted, **Then** those are the Light/Dark counterparts of the same named brushes, so the
   header reads correctly in both themes.
3. **Given** the app is switched to the dark theme, **When** a dialog opens, **Then** the scrim is
   visibly darker than the card behind it.

---

### User Story 2 - A chart series colour is a palette, not a hex in a page (Priority: P2)

`View_Tool_DeliverySchedule.xaml`, `View_Tool_ReceivingAnalytics.xaml`, and
`View_Tool_ReceivingAnalyticsTopDays.xaml` carry ten hard-coded brand hexes between them —
`#0D6EFD`, `#D90429`, `#FFC107`, `#28A745`, `#7B1FA2`, `#E91E63`, `#00BCD4`, `#3CB371`, `#9370DB`,
`#1E90FF`. They are chart series colours. A fourth chart picks a new hex by eye, and the three
existing charts do not share a palette.

**Why this priority**: a chart palette is a design decision, and right now it is made ten times in
three files with no shared list.

**Independent Test**: the three analytics views name `ChartSeries1..n` resources and contain no
colour literal.

**Acceptance Scenarios**:

1. **Given** `View_Tool_ReceivingAnalytics.xaml:44` sets `#7B1FA2`, **When** converted, **Then** it
   names a palette rung and the same rung is available to the other two analytics views.
2. **Given** a new chart needs a fifth series colour, **When** the developer adds it, **Then** the
   value lives in the palette dictionary, not the page.

---

### User Story 3 - The nav pane mode is a recorded decision (Priority: P3)

`MainWindow.xaml:210` and `View_Settings_CoreWindow.xaml:37` both set
`PaneDisplayMode="Left"`. The rule wants `Auto`, which collapses the pane to icons at compact
widths. This app runs on fixed manufacturing workstations with a persistent navigation pane, so
`Left` is a deliberate product choice, not an oversight. After this work the choice is stated in the
markup and recorded in `Decisions.md`, so the next scan run does not reopen it.

**Why this priority**: it is two attributes, and the correct outcome is documentation rather than a
change. It is last because it is the smallest item.

**Independent Test**: both files carry an inline comment giving the reason, and
`Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md` holds the dated entry.

**Acceptance Scenarios**:

1. **Given** `MainWindow.xaml:210` sets `PaneDisplayMode="Left"`, **When** the comment is added,
   **Then** a reader learns why `Auto` was rejected without asking.
2. **Given** a future scan reports the same two rows, **When** the reader checks `Decisions.md`,
   **Then** they find the decision and the reason.

---

### Edge Cases

- **`#C42B1C` at `View_Scanner_Workbench.xaml:405`** is not a brand colour — it is the WinUI critical
  red. Replace it with `{ThemeResource SystemFillColorCriticalBrush}`; do not invent a resource.
- **`#FFFFFFFF` and `#33000000` at `View_Volvo_ShipmentEntry.xaml:191-192`** are text-on-colour and
  a border overlay. The white becomes the existing theme brush for text on an accent fill; the
  overlay joins the overlay family.
- **`View_Reporting_PreviewDialog.xaml:393`** is listed in the report but is **deleted by spec 010**.
  If it still exists when this spec runs, the series is out of order; skip it and note that.
- **A colour used as `Text` content** (a hex shown to the user) is not a theme use and stays.
- **A brush defined in a `ResourceDictionary`** is where the theme lives; those definitions are the
  destination, not a violation.
- **`{ThemeResource}` vs `{StaticResource}`**: a colour that changes with theme takes
  `ThemeResource`. A chart series palette that must not change with theme takes `StaticResource`
  from a theme-neutral dictionary — record which is which per resource.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The overlay scrim family is defined once, with a Light and a Dark value, and all six
  overlay hexes name it.
- **FR-002**: The two `MainWindow.xaml` header chrome colours join the same family as their
  Light/Dark counterparts.
- **FR-003**: The ten chart series hexes become a keyed palette in one dictionary; the three
  analytics views name palette rungs and share them.
- **FR-004**: `#C42B1C` becomes `{ThemeResource SystemFillColorCriticalBrush}`.
- **FR-005**: `#FFFFFFFF` becomes the theme's existing "text on accent fill" brush.
- **FR-006**: No page, dialog, or window file in the scan carries a colour literal after this work,
  except where the colour is displayed as text.
- **FR-007**: `PaneDisplayMode="Left"` stays in both files, each with an inline comment stating why,
  and the decision is recorded in
  `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`.
- **FR-008**: Both themes are verified: light and dark, a dialog open over a page, a chart page, and
  the header.
- **FR-009**: The rule, the overlay family, and the palette are documented in the repo's XAML
  guidance and in `Module_Core/Documentation/How-To-Guides/Daily-Tasks.md`, and each touched
  module's `Documentation/AI-Handoff/Guardrails.md` gains the one-line rule.

### Key Entities

- **Overlay scrim**: a translucent dark or light brush drawn behind a dialog.
- **Chart series palette**: an ordered set of distinct hues for series identity.
- **Accepted deviation**: a finding resolved by a recorded decision rather than a code change.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `xaml.themeresource-colours` violations
  outside the resource dictionaries.
- **SC-002**: `xaml.pane-display-auto` reports the same two rows, and both are recorded as accepted
  deviations with a reason — a documented finding is a resolved finding.
- **SC-003**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and no
  `XamlParseException` at runtime.
- **SC-004**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the baseline.
- **SC-005**: In the dark theme, every converted scrim is visibly darker than the surface behind it,
  verified by screenshot.
- **SC-006**: The three analytics views render with the same series colours as before, because the
  palette rungs carry the exact hexes that were in the pages.

## Assumptions

- The overlay hexes are intended as theme-neutral black scrims; in the Light theme the existing
  values are correct, so the Light value equals the hex that was there and only the Dark value is
  new.
- The ten chart hexes are brand/chart colours that must not shift between themes, so the palette is
  a theme-neutral dictionary.
- The manufacturing workstation context justifies a persistent nav pane; if that is wrong, the
  `PaneDisplayMode` decision reverses and both files take `Auto`.

## Verbatim Constraints

- The rule's statement: "A colour a page *uses* is a `{ThemeResource}` brush; a literal `#RRGGBB` or
  `Colors.X` assigned to an attribute that carries a colour is a defect. Showing one — a hex code in
  `Text` — is not a use, and defining a brush — a keyed `SolidColorBrush`, or any brush inside a
  resource dictionary — is where the theme itself lives."
- `#C42B1C` is WinUI's `SystemFillColorCritical` value; use the theme brush rather than redefining
  the colour.
