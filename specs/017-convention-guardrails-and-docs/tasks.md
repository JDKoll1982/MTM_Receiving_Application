# Tasks: Convention Cleanup 10 — Guardrails and Documentation

**Feature**: `017-convention-guardrails-and-docs` | **Spec**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Research**: [research.md](./research.md)
**Size**: normal

## How the files are owned

The report comes first because it is the input a future agent needs. The guard tests come next, one
rule at a time, each proven by an injected violation before it is committed. Documentation is last
so it describes the finished tree.

## Phase 1: Setup — reconcile the counts

- [x] **T001** Re-run both scans against the post-008–016 tree. Record the new totals and reconcile
  them against `research.md`: 1,749 + 14 fixed, 189 + 1 false, 2 accepted deviations, 1 triaged
  cycle. Any delta is investigated and explained, not silently absorbed.
- [x] **T002** Record the baseline test count and the test-run duration, so SC-002 can be measured.

## Phase 2: User Story 2 — the false-findings report

- [x] **T003** Write `csharp-xaml-graph.false-findings.md` at the workspace root. Sections:
  `## Dependency`, `## Conventions`, `## Workflow Logic`. A summary table at the top with counts
  checked vs false per feature.
- [x] **T004** Populate `## Conventions` with one row per false finding across the six rules —
  `naming.async-suffix` (67), `naming.acronym-casing` (18), `naming.banned-abbreviation` (3),
  `data.no-credentials` (90), `async.no-async-void` (10), `di.centralised-registration` (1). Each row
  carries the rule, the symbol, `file:line`, the claim, and what the code says.
- [x] **T005** Populate `## Dependency` with `RemovePartFromShipmentCommandHandler`, citing
  `ViewModel_Volvo_ShipmentEntry.cs:664`, and with the triaged 101-type cycle.
- [x] **T006** Add an `## Accepted Deviations` section for the two `PaneDisplayMode` rows, with the
  product reason and the reversal condition.
- [x] **T007** Re-verify three sampled rows by re-running the `rg` in the report, so the evidence is
  current rather than copied from this spec's research.

## Phase 3: User Story 1 — the guard tests

- [x] **T008** Create `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`
  and `ConventionGuardExemptions.cs` beside it. Include a repo-root locator that walks up to
  `MTM_Receiving_Application.slnx`, mirroring `StoredProcedureCoverageTests`.
- [x] **T009** `PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize` — assert no
  `FontSize="<number>"` in `Module_*/**/*.xaml`, `MainWindow.xaml`, or
  `MTM_Database_Deployment/**/*.xaml`; exempt `Module_Core/Themes/**`.
- [x] **T010** `PageMarkup_ShouldUseTheFourEpixelScale_ForEverySpacingValue` — assert every
  `Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin`, `Padding` component is 0 or one of
  4/8/12/16/24/32/40/48 (or its negative); exempt `Module_Core/Themes/**`.
- [x] **T011** `PageMarkup_ShouldNameAThemeBrush_InsteadOfAColourLiteral` — assert no `#RRGGBB` or
  `Colors.X` on a colour-bearing attribute in a page; exempt `App.xaml`, `Module_Core/Themes/**`,
  and a `Text=` attribute.
- [x] **T012** `SourceFiles_ShouldDeclareFileScopedNamespaces` — assert no `namespace X {` block
  form in `**/*.cs` outside `obj/`; exemption list for a file that legitimately needs two blocks.
- [x] **T013** `PrivateStaticFields_ShouldBePrefixedWithS` — assert no `private static` field
  outside `s_`; skip `const`.
- [x] **T014** `PrivateInstanceFields_ShouldBePrefixedWithUnderscore` — assert no `private` (non
  `static`, non `const`) field outside `_camelCase`.
- [x] **T015** `TestMethods_ShouldStateMethodScenarioAndExpectation` — assert every `[Fact]` /
  `[Theory]` method name has three non-empty underscore parts.
- [x] **T016** `TaskReturningMethods_ShouldEndWithAsync` — scope to `Module_*/Services`,
  `Module_*/Data`, `Module_*/Helpers`, `Module_*/ViewModels`; skip interface implementations and
  test files.
- [x] **T017** `ViewModelMethods_ShouldNotBeAsyncVoid_OutsideAnEventHandler` — scope to
  `Module_*/ViewModels/**/*.cs`; exemption list seeded empty, because a view model has no event.
- [x] **T018** Prove all nine: for each rule, inject one violation, run
  `dotnet test --filter "FullyQualifiedName~ConventionGuardTests"`, confirm the named test fails
  with the file and line, revert, confirm green. Record the nine results.

## Phase 4: User Story 3 — the rule in the place an agent reads it

- [x] **T019** Add a `## Convention Guardrails` section to `.github/copilot-instructions.md` listing
  the nine rules in one short list, with the token files
  (`TypeRamp.xaml`, `Spacing.xaml`, `OverlayBrushes.xaml`, `ChartPalette.xaml`) and a pointer to
  `ConventionGuardTests`.
- [x] **T020** Refresh the `DOC-META-START` block in `.github/copilot-instructions.md`: new
  `Last Updated` and a Quick TOC line for the new section.
- [x] **T021** Create `docs/development/Application-Conventions.md`: one section per rule, each
  stating the rule, the token dictionary that serves it, the guard test that enforces it, and the
  spec that introduced it. Include a short "why" per rule drawn from that spec's user story.

## Phase 5: User Story 3 — module documentation

- [x] **T022** List every module touched by specs 008–016 and, for each, check
  `Documentation/` against the mandatory set in `module-doc-maintenance.instructions.md`.
- [x] **T023** For each touched module, write or update `Documentation/AI-Handoff/Guardrails.md`
  with the rules that apply to it and the files that define its tokens.
- [x] **T024** For each touched module, append one dated entry per spec that touched it to
  `Documentation/Changes-and-Decisions/Change-Log.md`.
- [x] **T025** For each touched module, add a `Decisions.md` entry where a decision was made —
  `Module_Core` (cycle triage, tie rule for spacing, rejected ramp collapse), `Module_Settings.Core`
  (`PaneDisplayMode`), `Module_Volvo` (awaited shipment mutations).
- [x] **T026** Create any missing folder or file from the mandatory set for a module that had none,
  and set `Last Updated:` in the first five lines of every file created.

## Phase 6: Close the series

- [x] **T027** Run both scans one final time. Confirm the only remaining rows are the 190 false and
  the 2 accepted deviations (plus the 1 triaged cycle). Record the totals in this spec's
  `research.md` under `## Final scan result`.
- [x] **T028** Run `dotnet build MTM_Receiving_Application.slnx` and
  `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`; confirm
  green and record the guard-test duration against SC-002.
- [x] **T029** Update `.spec-context.json` for specs 008–016 to `completed` with their verification
  notes, so the board reflects the series.
- [x] **T030** Add a `## Series Result` section to
  `specs/CONVENTION-REMEDIATION-RUN-ORDER.md` recording, per spec, the findings fixed and the
  verification evidence.

## Validation

- Nine guards, each proven by an injected violation and a reverted clean run.
- Clean tree passes the full test project; guard tests add < 15 s.
- `csharp-xaml-graph.false-findings.md` accounts for 180 rows plus 2 accepted deviations, each with
  re-run evidence.
- `.github/copilot-instructions.md` lists the nine rules and carries a refreshed `DOC-META-START`.
- Every touched module has `Guardrails.md`, an updated `Change-Log.md`, and where relevant a
  `Decisions.md` entry, with `Last Updated:` in the first five lines.
- Final scan reports only the false and accepted rows.

## Guardrails

- Never weaken a guard to make it pass; narrow its scope with a documented exemption instead.
- Never record a false finding without the `rg` evidence that proves it.
- Never investigate why the scanner produced a false row — record where it is wrong and what the
  code says.
- Never set `PaneDisplayMode` to `Auto`; the outcome is documentation.
- Never delete or disable an existing test to make the suite green.
- Do not mark this spec complete while any of the nine guards is unproven.

## Completion Criteria

- Nine guard tests enforce nine rules and are proven on injected violations.
- The false-findings report exists with 182 accounted rows (180 false + 2 accepted) and re-runnable
  evidence.
- `.github/copilot-instructions.md` and `docs/development/Application-Conventions.md` state the
  rules.
- Every touched module's documentation is complete and fresh.
- The final scan shows only the documented rows, and the series result is recorded.
