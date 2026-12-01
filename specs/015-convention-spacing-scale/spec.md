# Feature Specification: Convention Cleanup 8 — Spacing Is On The Scale

**Spec series**: 8 of 10 in the `convention-violations.json` remediation run
**Source findings**: `xaml.spacing-scale` (572 violations across 113 `.xaml` files)
**Run order**: after [014-type-ramp](../014-convention-type-ramp/spec.md), before
[016-theme-resources](../016-convention-theme-resources/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Two elements that look aligned are aligned (Priority: P1)

The solution uses 7 distinct `Spacing` values and 70 distinct `Margin`/`Padding` combinations, and
only one of those numbers is on the 4-epx scale. `Spacing="6"` appears 121 times, `Spacing="2"` 62
times, `Spacing="10"` 57 times. Nothing lines up with anything: a stack gap of 6 next to a stack gap
of 10 next to a padding of 20 produces rows that are one or two pixels out and, at a glance, look
sloppy in a way nobody can name.

**Why this priority**: 572 sites across 113 files is the largest single finding in the scan, and it
is the one a user *sees* every day. It is also the finding that makes every future layout edit
guesswork, because there is no rhythm to snap to.

**Independent Test**: every `Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin`, `Padding`, `Width`
and `Height` value in `Module_*/**/*.xaml`, `MainWindow.xaml`, and
`MTM_Database_Deployment/**/*.xaml` is 0 or an allowed multiple at an allowed magnitude.

**Acceptance Scenarios**:

1. **Given** `MainWindow.xaml:473` sets `Margin="6,0,0,0"`, **When** normalized, **Then** it reads
   `Margin="8,0,0,0"` and the six repeated `Margin="8,6,8,0"` header rows in the same file read
   `Margin="8,8,8,0"`.
2. **Given** `Spacing="10"` appears 57 times, **When** normalized, **Then** each is `12` (nearest
   allowed) unless the module's visual pass records a deliberate 8.
3. **Given** `Padding="20"` appears 84 times, **When** normalized, **Then** it is `24` and the
   screen's overall density is unchanged to the eye.

---

### User Story 2 - A new layout snaps to a scale instead of inventing a number (Priority: P2)

A developer adding a card reaches for a token — `SpacingSnug` or `PaddingCard` — rather than
`Padding="14,10"`. After this work the tokens exist in one dictionary and the page's diff contains
no bare number.

**Why this priority**: without tokens the normalization decays within a month, because the path of
least resistance is to type a number that looks right.

**Independent Test**: `Module_Core/Themes/Spacing.xaml` defines the tokens and at least the top
twenty files name one.

**Acceptance Scenarios**:

1. **Given** a new stack needs an 8-epx gap, **When** the developer writes
   `Spacing="{StaticResource SpacingSnug}"`, **Then** the value resolves to 8 and the page carries
   no number.
2. **Given** a card needs 24 all round, **When** the developer writes
   `Padding="{StaticResource PaddingCard}"`, **Then** the `Thickness` resolves to 24.

---

### Edge Cases

- **Negative margins exist.** `MainWindow.xaml:215` sets `Margin="-36,0,-4,0"`. A negative value is
  allowed only as the negative of an allowed value: -36 is not allowed (36 is not in the set), so
  it normalizes to `-32`; -4 is allowed and stays.
- **Some "sizes" are layout offsets, not spacing rhythm.** `Margin="0,0,260,0"` (3 uses) and
  `Margin="0,0,220,0"` (2 uses) reserve space for a pane. They normalize to the nearest allowed
  multiple — 256 and 224 — and are recorded in `research.md` as offsets so a reviewer does not read
  them as spacing.
- **`MinWidth`, `MaxWidth`, `Height` on a control** are dimensions. The rule counts them; normalize
  them to allowed values the same way, and if a dimensional value is load-bearing (a 260-px pane
  gutter), keep the nearest allowed value and note it.
- **A `Thickness` inside a `Style` `Setter`** is normalized identically; search
  `Property="Margin"` and `Property="Padding"` as well as the attributes.
- **`Grid.RowSpacing` / `Grid.ColumnSpacing`** are doubles and take a spacing token, not a
  `Thickness`.
- **A control template's internal spacing** belongs to the control, not the page; normalize it too
  where it is in a page file, but do not reach into `XamlControlsResources` or `DevWinUI`.
- **Two elements deliberately 2 epx apart** (a label and its unit) become 4. A 2-epx gap is below
  the scale's floor; if a module's pass finds this visually wrong, the exception is recorded per
  site in `research.md` rather than silently kept.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every one of the 572 reported `Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin` and
  `Padding` values is normalized so each component is 0 or one of 4, 8, 12, 16, 24, 32, 40, 48 (or
  the negative of one of those).
- **FR-002**: The normalization uses the nearest allowed value; the full mapping is in
  `research.md` and is applied mechanically, with a per-module visual pass allowed to move a site
  one step and record why.
- **FR-003**: A new resource dictionary `Module_Core/Themes/Spacing.xaml` defines the spacing
  doubles (`SpacingHairline` 4, `SpacingSnug` 8, `SpacingDefault` 12, `SpacingRoomy` 16,
  `SpacingSection` 24, `SpacingPage` 32) and the common `Thickness` values
  (`PaddingCard`, `PaddingSection`, `MarginPage`), and is merged in `App.xaml`.
- **FR-004**: The twenty files with the most violations name a token rather than a bare number; the
  remainder may keep a bare allowed number, because the rule constrains the value, not its carrier.
- **FR-005**: No control's functional geometry breaks: a pane gutter that was 260 becomes 256, a
  dialog width that was 220 becomes 224, and every converted page is opened and inspected.
- **FR-006**: The per-module visual pass is recorded — a before/after screenshot pair per module and
  a note for every site moved off the mechanical mapping.
- **FR-007**: The scale and the tokens are documented in
  `Module_Core/Documentation/How-To-Guides/Daily-Tasks.md` and the repo's XAML guidance, and each
  touched module's `Documentation/AI-Handoff/Guardrails.md` gains the one-line rule.

### Key Entities

- **Allowed magnitude**: 0, 4, 8, 12, 16, 24, 32, 40, 48, and their negatives.
- **Spacing token**: a named `x:Double` or `Thickness` in `Module_Core/Themes/Spacing.xaml`.
- **Layout offset**: a margin component that reserves structural space; normalized but recorded.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `xaml.spacing-scale` violations.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and no
  `XamlParseException` at runtime.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the baseline.
- **SC-004**: Distinct `Thickness` values across the solution fall from 70 to at most 25, and
  distinct `Spacing` doubles fall from 7 to the 6 tokens.
- **SC-005**: Every module's landing page and its two densest pages are screenshotted before and
  after; no page shows a broken row, an overlapping element, or a clipped label.

## Assumptions

- The 4-epx scale is the intended rhythm; the rule names it explicitly and the WinUI layout
  guidance uses the same steps.
- A 2-epx gap can move to 4 without breaking a layout, because no control in the app has a
  minimum separation tighter than 4.
- `MTM_Database_Deployment` (19 violations) shares the same guidance and is normalized too.

## Verbatim Constraints

- The rule's statement: "Every margin, padding, spacing and size is 0 or one of 4, 8, 12, 16, 24,
  32, 40, 48." Note that 20 and 28 are **not** in the set even though they divide by 4.
- `StackPanel.Spacing`, `Grid.RowSpacing`, and `Grid.ColumnSpacing` take a `double`;
  `Margin` and `Padding` take a `Thickness`. A single token cannot serve both, so the dictionary
  carries both kinds.
