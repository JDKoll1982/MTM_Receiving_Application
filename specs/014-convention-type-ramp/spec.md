# Feature Specification: Convention Cleanup 7 — A Text Size Ramp

**Spec series**: 7 of 10 in the `convention-violations.json` remediation run
**Source findings**: `xaml.no-raw-fontsize` (315 violations across 70 `.xaml` files)
**Run order**: after [013-test-method-names](../013-convention-test-method-names/spec.md), before
[015-spacing-scale](../015-convention-spacing-scale/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Changing a text size is one edit, not seventy (Priority: P1)

The solution's markup carries 315 numeric `FontSize` values spread over twenty distinct numbers —
9, 10, 11, 12, 13, 14, 15, 16, 18, 20, 22, 24, 26, 28, 32, 34, 36, 40, 42, 64. Making the app's
secondary text one point larger today means finding every page that happened to use 12 and hoping
none of them meant something else. After this work each page names a ramp rung, and the rung is
defined once in `Module_Core/Themes/TypeRamp.xaml`.

**Why this priority**: typography is the most visible thing the app has, and it is currently the
least controllable. Twenty ad-hoc sizes across 70 files means no one can answer "what size is our
body text" without a search.

**Independent Test**: `rg -n 'FontSize="[0-9]' --glob "*.xaml"` over `Module_*/Views`,
`Module_*/Dialogs`, `Module_Settings.*`, `MainWindow.xaml`, and `MTM_Database_Deployment` returns
no hit outside `Module_Core/Themes/TypeRamp.xaml`.

**Acceptance Scenarios**:

1. **Given** `MainWindow.xaml:163` sets `FontSize="16"`, **When** converted, **Then** it reads
   `FontSize="{StaticResource FontSizeEmphasis}"` and renders at exactly 16.
2. **Given** `TypeRamp.xaml` defines `FontSizeBody` as 14, **When** the value changes to 15,
   **Then** every element naming `FontSizeBody` follows without a page edit.
3. **Given** a page sets a size inside a `Style` `Setter` rather than an attribute, **When**
   converted, **Then** the `Setter` value is the same resource reference.

---

### User Story 2 - The conversion proves itself pixel-identical (Priority: P1)

A reviewer cannot eyeball 315 markup changes. The proof is that every converted value maps to a
rung whose numeric value equals the number that was there before, so the shipped rendering is
byte-identical and the only change is where the number lives.

**Why this priority**: a typography change that also alters rendering would hide real regressions
behind 70 files of noise. Separating "where the number lives" from "what the number is" is what
makes this safe.

**Independent Test**: for every converted attribute, the rung's `x:Double` value equals the
integer that was in the attribute.

**Acceptance Scenarios**:

1. **Given** a file previously setting 12, 14, and 16, **When** converted, **Then** the three
   elements name `FontSizeCaption`, `FontSizeBody`, and `FontSizeEmphasis` whose values are 12, 14,
   and 16.
2. **Given** the pre-change and post-change screenshots of the same page, **When** compared,
   **Then** they are identical.

---

### Edge Cases

- **A size inside a resource dictionary.** `TypeRamp.xaml` is where raw numbers are legitimate;
  the rule's own statement exempts the file that defines the ramp. The scan must be re-run and its
  hits in that file accepted.
- **A size inside a `Style` `Setter`.** Converted the same way; the `Setter` takes the resource
  reference, not a number.
- **A `FontSize` on a glyph.** `FontIcon`, `SymbolIcon`, and `PathIcon` sizes are often tied to a
  control's own metrics. They convert to the same ramp; if a control's icon must track its text,
  it binds to the same rung so the two cannot drift.
- **`GlyphSize` or `FontSize` inside a `TextBlock` in a `ControlTemplate`.** Still a page-level
  raw value; convert it.
- **A size that is genuinely a graphic measurement** (a 40-point glyph in a large icon button) is
  still a ramp rung; it becomes `FontSizeIconLarge` rather than staying a literal.
- **`MTM_Database_Deployment/MainWindow.xaml`** is a second application window in a second
  project. It merges its own resources, so it must merge `TypeRamp.xaml` too — verify the resource
  resolves rather than assuming the app-level dictionary reaches it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A new resource dictionary `Module_Core/Themes/TypeRamp.xaml` defines one `x:Double`
  per distinct value in use, named for its role, plus a named `Style` per rung that a `TextBlock`
  can consume.
- **FR-002**: All 315 numeric `FontSize` values in the 70 files are replaced with a
  `{StaticResource …}` reference to the rung whose value equals the number removed.
- **FR-003**: The rendered size of every element is unchanged. No element moves to a different
  rung than the number it carried.
- **FR-004**: `TypeRamp.xaml` is merged in `App.xaml` next to `MaterialIcons.xaml` and
  `ModuleAccentBrushes.xaml`, and in `MTM_Database_Deployment/MainWindow.xaml`'s own resources if
  that window does not inherit the app dictionary.
- **FR-005**: The ramp's rungs names describe role, not number: no rung is called `FontSize16`.
  A rung is `FontSizeCaption`, `FontSizeBody`, `FontSizeBodyLarge`, `FontSizeSubtitle`,
  `FontSizeTitle`, `FontSizeDisplay`, and similar.
- **FR-006**: A screen-by-screen visual check confirms no regression, and the pre/post comparison
  is recorded in `research.md` per module phase.
- **FR-007**: The rule and the ramp are documented in
  `.github/instructions/architecture/winui3-xaml-converters.instructions.md`'s sibling XAML guidance
  (or a new `xaml-typography` section in `.github/instructions/languages/csharp.instructions.md`'s
  XAML block), plus each touched module's `Documentation/AI-Handoff/Guardrails.md`, so a new page
  names a rung instead of typing a number.

### Key Entities

- **Rung**: a named `x:Double` in `TypeRamp.xaml` with a role name and a numeric value.
- **Raw size**: a numeric `FontSize` in a page, dialog, or window file.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `xaml.no-raw-fontsize` violations outside
  `Module_Core/Themes/TypeRamp.xaml`.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors — in particular
  no `XamlParseException` at runtime for an unresolved `StaticResource`.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the baseline.
- **SC-004**: Every rung value equals the numeric value it replaced; verified by a scripted diff of
  the rule's 315 rows against the ramp table.
- **SC-005**: The app launches and each converted page renders; a pre/post screenshot of at least
  one page per module is identical.

## Assumptions

- `StaticResource` resolves at load time for a value merged into `Application.Resources`; the ramp
  is merged before any page is created, which `App.xaml` already guarantees for
  `MaterialIcons.xaml`.
- No page sets `FontSize` from a binding today, so FR-002 is a pure literal-to-resource swap. The
  rule's statement says a binding is not raw, so a bound size would already be compliant.
- The twenty distinct values are all intentional; this spec does not merge them. A later design
  pass may collapse the ramp — that is a separate, visual change and is explicitly out of scope.

## Verbatim Constraints

- The rule's statement: "A page never sets a `FontSize` to a number — text and glyph alike take
  their size from the type ramp. A value that names a resource or a binding is not raw, and a
  resource dictionary is where the ramp is defined." So `FontSize="{StaticResource FontSizeBody}"`
  satisfies the rule, and `TypeRamp.xaml` is the one file allowed to hold numbers.
- `x:Double` is the correct resource type for a `FontSize`; `x:Int32` will not bind to the
  `double` property without a conversion.
