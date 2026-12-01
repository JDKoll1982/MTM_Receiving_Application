# Feature Specification: Convention Cleanup 10 — Guardrails and Documentation

**Spec series**: 10 of 10 in the `convention-violations.json` remediation run
**Source findings**: the 190 **false** findings from both JSON files (189 conventions + 1 dependency),
the 2 accepted `PaneDisplayMode` deviations, and the absence of any automated guard against the nine
real rules
**Run order**: last. After [016-theme-resources](../016-convention-theme-resources/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The nine rules are enforced by the build, not by memory (Priority: P1)

Specs 008 through 016 fix 1,760 violations. Nothing stops the next feature from reintroducing
them: a developer types `FontSize="15"`, spreads a stack by `Spacing="6"`, writes a hex into a
`Background`, or adds a block-scoped namespace, and the convention scan is a manual tool nobody runs
on a Tuesday. After this work a test in
`MTM_Receiving_Application.Tests/Integration/Database/StoredProcedureCoverage`'s sibling folder
fails the build for each of those, naming the file and the line.

**Why this priority**: without a guard the other nine specs are a one-time cleanup that decays.
This is the only item in the series that changes what happens *next*.

**Independent Test**: add `FontSize="15"` to a page, run the test project, and see a failing
`ConventionGuardTests` member naming the file and line; remove it and the test passes.

**Acceptance Scenarios**:

1. **Given** a page sets `FontSize="15"`, **When** the test project runs, **Then**
   `PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize` fails with the file and line.
2. **Given** a page sets `Spacing="6"`, **When** the test project runs, **Then**
   `PageMarkup_ShouldUseTheFourEpixelScale_ForEverySpacingValue` fails.
3. **Given** a page sets `Background="#123456"`, **When** the test project runs, **Then**
   `PageMarkup_ShouldNameAThemeBrush_InsteadOfAColourLiteral` fails.
4. **Given** a new `.cs` file declares a block-scoped namespace, **When** the test project runs,
   **Then** `SourceFiles_ShouldDeclareFileScopedNamespaces` fails.
5. **Given** a private static field is named `_cache`, **When** the test project runs, **Then**
   `PrivateStaticFields_ShouldBePrefixedWithS` fails.
6. **Given** a test method is named `Thing_ShouldWork`, **When** the test project runs, **Then**
   `TestMethods_ShouldStateMethodScenarioAndExpectation` fails.
7. **Given** an `async void` method is not attached to an event, **When** the test project runs,
   **Then** the guard reports it — scoped to the six names fixed by spec 011 plus any new one.

---

### User Story 2 - The 190 false findings are written down so nobody re-investigates them (Priority: P1)

`naming.async-suffix` reports 67 rows: 32 are MediatR `Handle` overrides that cannot be renamed, and
35 are test methods. `naming.acronym-casing` reports `MySQL` fourteen times and four Win32 interop
structs. `data.no-credentials` reports 89 test fakes and one interpolated connection string that
holds no credential. `async.no-async-void` reports ten genuine event handlers. Each of those costs an
hour to re-derive. After this work `csharp-xaml-graph.false-findings.md` at the workspace root records
every one with the evidence that proves it false.

**Why this priority**: the scan will run again. Without a recorded verdict, the same 180 rows look
like 180 open items and a future agent will either "fix" a MediatR override (impossible) or delete a
live handler.

**Independent Test**: the file exists, one section per feature, one row per false finding, with the
`rg` evidence.

**Acceptance Scenarios**:

1. **Given** the next scan reports `Handle` as "not Async", **When** the reader opens the report,
   **Then** they find the row with the MediatR interface reason.
2. **Given** the next scan reports `RemovePartFromShipmentCommandHandler` as unused, **When** the
   reader opens the report, **Then** they find the `IMediator.Send` call site at
   `ViewModel_Volvo_ShipmentEntry.cs:664`.

---

### User Story 3 - Every module says what its conventions are (Priority: P2)

A developer opening `Module_Dunnage` for the first time finds, in
`Module_Dunnage/Documentation/AI-Handoff/Guardrails.md`, the eight rules that module's markup and
code now follow. They do not have to read nine specs.

**Why this priority**: the specs are the record of the work; the module docs are what a person
reads when they arrive. Without them the work is invisible.

**Independent Test**: every touched module's `Guardrails.md` lists the rules that apply to it, and
its `Change-Log.md` has a dated entry per spec that touched it.

**Acceptance Scenarios**:

1. **Given** a new page is added to `Module_Settings.Core`, **When** the developer reads its
   `Guardrails.md`, **Then** they learn the type ramp, spacing scale, colour, namespace, naming, and
   code-behind rules in under a minute.

---

### Edge Cases

- **A guard test that scans the whole repo is slow.** Reading ~1,100 files with a regex is seconds,
  not minutes, which is acceptable in the integration test project. Scope each guard to the
  extension that matters (`*.xaml` for markup rules, `*.cs` for source rules) and record the
  measured runtime.
- **A guard test needs a stable root.** The test project can locate the repo root by walking up
  from `AppContext.BaseDirectory` until `MTM_Receiving_Application.slnx` is found; the existing
  `StoredProcedureCoverageTests` already reads files from the tree, so follow that pattern.
- **The `async void` guard cannot see `+=` across partial classes perfectly.** Scope it to
  *view-model* files (`Module_*/ViewModels/**/*.cs`) where `async void` is unambiguously wrong, and
  exempt any name in a recorded allow-list.
- **A false positive in the guard is worse than no guard.** Every guard gets an explicit exemption
  list, kept beside the test, so a legitimate exception is a one-line change with a comment rather
  than a disabled test.
- **Documentation files must carry `Last Updated:` in the first five lines** per
  `module-doc-maintenance.instructions.md`; a module with no `Documentation/` folder gets the full
  mandatory set.
- **`csharp-xaml-graph.false-findings.md` sits at the workspace root** because the validate skill
  specifies that path. It is a report, not a module doc, so it keeps its own format.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A new
  `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs` (or an
  `Integration/Conventions` location if a repo-wide file scan is judged integration) asserts the
  nine rules, one test per rule, each naming the offending file and line on failure.
- **FR-002**: The nine rules, exactly: no raw `FontSize` in a page; spacing on the 4-epx scale; no
  colour literal in a page; file-scoped namespaces; `s_` for a private static field; `_` for a
  private instance field; `Method_Should_When` for a test method; `Async` suffix for a
  `Task`-returning method outside a handler override; `async void` only for an event handler.
- **FR-003**: Each guard carries an explicit exemption list beside it, with a comment per entry.
- **FR-004**: `csharp-xaml-graph.false-findings.md` exists at the workspace root, with one section
  per feature (`Dependency`, `Conventions`, `Workflow Logic`), a summary table of checked vs false,
  and one row per false finding carrying the file, line, the claim, and what the code actually says.
- **FR-005**: The false-findings report covers all 190 rows: 67 `naming.async-suffix`, 18
  `naming.acronym-casing`, 3 `naming.banned-abbreviation`, 90 `data.no-credentials`, 10
  `async.no-async-void`, 1 `di.centralised-registration`, and 1 `unused-type`.
- **FR-006**: The two `xaml.pane-display-auto` rows are recorded as accepted deviations in the
  report and in `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`.
- **FR-007**: `.github/copilot-instructions.md` gains one short section listing the nine rules with
  a pointer to the guard test, so an agent reads the rule before writing the code.
- **FR-008**: Every module touched by specs 008–016 has a `Documentation/` folder with the mandatory
  files from `module-doc-maintenance.instructions.md`, a `Guardrails.md` listing the rules that
  apply to it, and a `Change-Log.md` with one dated entry per spec that touched it.
- **FR-009**: `docs/development/` gains a single convention guide that states each rule, the file
  that defines its tokens, and the guard test that enforces it.
- **FR-010**: The run order and result of the whole series is recorded so a reader can see that the
  1,940 convention rows and 16 dependency rows are accounted for: 1,749 + 14 fixed, 189 + 1 reported
  false, 2 accepted deviations, 1 triaged cycle.

### Key Entities

- **Guard test**: a repo-wide file scan that fails the build on a new violation.
- **Exemption list**: a literal list beside a guard, with a comment per entry.
- **False finding**: a reported row that the codebase contradicts.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Introducing one violation of each of the nine rules, one at a time, fails the guard
  test; removing it passes. Verified for all nine before the spec closes.
- **SC-002**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes on the clean tree, and the guard tests add less than 15 seconds to the run.
- **SC-003**: `csharp-xaml-graph.false-findings.md` accounts for 190 false rows plus 2 accepted
  deviations, and every row carries evidence the reader can re-run.
- **SC-004**: Every module touched by the series has the mandatory documentation files with
  `Last Updated:` in the first five lines.
- **SC-005**: `.github/copilot-instructions.md` lists the nine rules in one place.
- **SC-006**: A full re-run of both scans at the end of the series reports, in total, only the 190
  false rows, the 2 accepted deviations, and the 1 triaged cycle.

## Assumptions

- The convention scan is not part of CI today; if it is, the guard test and the scan agree by
  construction because the guard re-implements each rule in a test.
- A repo-wide file-scanning test is acceptable here; the test project already contains
  `StoredProcedureCoverageTests`, which walks `Database/` and parses `.sql`.
- The 180 false rows are stable; re-run both scans at the end of the series and adjust the report if
  the counts moved because specs 008–016 changed the code.

## Verbatim Constraints

- `module-doc-maintenance.instructions.md`: "Every documentation file must include a
  `Last Updated: YYYY-MM-DD` line within the first five lines."
- `csharp-xaml-graph-validate`: report **where** a finding is false and what the code says; do not
  investigate why the scanner produced it.
- `.github/copilot-instructions.md` rules this spec must not break: MVVM flow, `x:Bind` only, no
  business logic in `.xaml.cs`, stored procedures only for MySQL writes, Infor Visual read-only,
  `Model_Dao_Result` for DAOs, `Async` suffix.
