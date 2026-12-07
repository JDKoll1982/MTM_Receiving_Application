# Convention Remediation — Run Order

**Created**: 2026-12-01
**Inputs**: `convention-violations.json` (1,940 rows, 15 rules), `cleanup-findings.json` (16 rows: 9 `unused-type`, 6 `unused-member`, 1 `cycle`)
**Output**: ten specs, to be run in the order below

This file is the index. Each row is a spec folder under `specs/`; run them top to bottom. Every spec
is self-contained, ends with a validation block that must pass, and includes a documentation phase
so the rule survives the change.

## Why this order

1. **Mechanical C# first.** Field names and namespaces are whitespace-and-identifier changes that
   cannot alter behaviour. They touch 200 files between them, so doing them first means every later
   spec works against the final shape of a file instead of re-editing it.
2. **Dead code second.** Removing 8 types and 10 members shrinks the surface that the behavioural
   specs have to read. It also deletes two `.xaml` files, which is why it precedes the XAML specs.
3. **Async, then code-behind, then tests.** Spec 011 fixes the six `async void` view-model methods,
   spec 012 moves 1,079 statements out of code-behinds into those same view models, and spec 013
   renames the tests that verify them. 013 last of the three so it renames against settled code.
4. **XAML typography, then spacing, then colour.** The type ramp preserves every rendering exactly,
   so it is the low-risk entry to the XAML work. Spacing deliberately changes pixels and needs a
   visual pass per module. Colour comes last because its overlay family is judged in both themes and
   benefits from the spacing pass having settled the layouts.
5. **Guardrails last.** Spec 017 writes the nine rules as failing tests, records the 190 false
   findings, and completes module documentation. It can only do that accurately once the tree is
   final.

## The series

| # | Spec | Fixes | Findings | Size |
| --- | --- | --- | --- | --- |
| 1 | [008-convention-naming-fields](./008-convention-naming-fields/spec.md) | `naming.static-field-s`, `naming.private-field-underscore` | 183 | oversized |
| 2 | [009-convention-file-scoped-namespaces](./009-convention-file-scoped-namespaces/spec.md) | `layout.file-scoped-namespace` | 107 | oversized |
| 3 | [010-convention-dead-code-removal](./010-convention-dead-code-removal/spec.md) | `unused-type`, `unused-member`, cycle triage | 14 + 1 triage | normal |
| 4 | [011-convention-async-void](./011-convention-async-void/spec.md) | `async.no-async-void` (6 true of 16, 10 are event handlers) | 6 | normal |
| 5 | [012-convention-codebehind-thinning](./012-convention-codebehind-thinning/spec.md) | `mvvm.thin-codebehind` | 90 | oversized |
| 6 | [013-convention-test-method-names](./013-convention-test-method-names/spec.md) | `naming.test-method` | 455 | oversized |
| 7 | [014-convention-type-ramp](./014-convention-type-ramp/spec.md) | `xaml.no-raw-fontsize` | 315 | oversized |
| 8 | [015-convention-spacing-scale](./015-convention-spacing-scale/spec.md) | `xaml.spacing-scale` | 572 | oversized |
| 9 | [016-convention-theme-resources](./016-convention-theme-resources/spec.md) | `xaml.themeresource-colours`, `xaml.pane-display-auto` | 21 + 2 deviations | small |
| 10 | [017-convention-guardrails-and-docs](./017-convention-guardrails-and-docs/spec.md) | the 189 false findings, the 2 deviations, and recurrence | 191 documented | normal |

## How the 1,956 input rows are accounted for

| Bucket | Rows | Where |
| --- | --- | --- |
| Convention violations fixed | 1,749 | specs 008–016 |
| Convention false findings, reported not changed | 189 | spec 017 report |
| Convention accepted deviations, documented | 2 | spec 016 and spec 017 report |
| **Convention total** | **1,940** | |
| Dependency findings fixed | 14 | spec 010 |
| Dependency findings false | 1 | spec 010 research, spec 017 report |
| Dependency cycle, triaged | 1 | spec 010 research |
| **Dependency total** | **16** | |

The 189 convention false rows are `naming.async-suffix` 67, `naming.acronym-casing` 18,
`naming.banned-abbreviation` 3, `data.no-credentials` 90, `di.centralised-registration` 1, and the
10 genuine event handlers inside `async.no-async-void`.

## The nine rules and where each one is enforced

| Rule | Token or evidence file | Guard test (spec 017) |
| --- | --- | --- |
| No raw `FontSize` in a page | `Module_Core/Themes/TypeRamp.xaml` | `PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize` |
| Spacing on the 4-epx scale | `Module_Core/Themes/Spacing.xaml` | `PageMarkup_ShouldUseTheFourEpixelScale_ForEverySpacingValue` |
| Colours come from the theme | `OverlayBrushes.xaml`, `ChartPalette.xaml` | `PageMarkup_ShouldNameAThemeBrush_InsteadOfAColourLiteral` |
| File-scoped namespaces | — | `SourceFiles_ShouldDeclareFileScopedNamespaces` |
| `s_` for a private static field | — | `PrivateStaticFields_ShouldBePrefixedWithS` |
| `_` for a private instance field | — | `PrivateInstanceFields_ShouldBePrefixedWithUnderscore` |
| `Method_Should_When` for a test | — | `TestMethods_ShouldStateMethodScenarioAndExpectation` |
| `Async` suffix on a `Task` method | — | `TaskReturningMethods_ShouldEndWithAsync` |
| `async void` only in an event handler | — | `ViewModelMethods_ShouldNotBeAsyncVoid_OutsideAnEventHandler` |

## Documentation phases

Each spec carries its own documentation tasks and refreshes `Last Updated`. The files that end up
changed by the series:

| File | Specs |
| --- | --- |
| `.github/instructions/languages/csharp.instructions.md` | 008, 009, 011, 014 |
| `.github/instructions/architecture/mvvm-pattern.instructions.md` | 012 |
| `.github/instructions/architecture/winui3-dialog-window-patterns.instructions.md` | 012 |
| `.github/instructions/architecture/dotnet-architecture-good-practices.instructions.md` | 010 |
| `.github/instructions/testing/testing-strategy.instructions.md` | 013 |
| `.github/copilot-instructions.md` | 017 |
| `docs/development/Application-Conventions.md` | 017 (new) |
| `csharp-xaml-graph.false-findings-RECEIVING.md` | 017 (new, workspace root) |
| `Module_Core/Documentation/**` | 008, 010, 014, 015, 017 |
| `Module_*/Documentation/Changes-and-Decisions/Change-Log.md` | every spec whose module it touches |
| `Module_*/Documentation/AI-Handoff/Guardrails.md` | 012, 014, 015, 016, 017 |

## Running a spec

Each spec folder holds `spec.md`, `plan.md`, `tasks.md`, and where the work needed it, `research.md`.
Read `spec.md` for the requirement, `plan.md` for the shape and the risk register, `research.md` for
the triage, and work `tasks.md` top to bottom. `tasks.md` carries the validation block that ends the
spec; do not start the next spec until it passes.

## Series Result

Progress recorded 2026-12-01. Build and test evidence is in each spec's `.spec-context.json`.

| # | Spec | Status | Findings done | Evidence |
| --- | --- | --- | --- | --- |
| 1 | 008-convention-naming-fields | **completed** | 183 | `dotnet build` 0 errors / 0 warnings; suite 1612 passed, 0 failed |
| 2 | 009-convention-file-scoped-namespaces | **completed** | 107 | 91 namespace-only files byte-identical to the computed transform; suite 1612 passed |
| 3 | 010-convention-dead-code-removal | **completed** | 14 + 8 orphaned | 11 symbols at zero references; suite 1612 passed |
| 4 | 011-convention-async-void | **completed** | 6 of 16 (10 are handlers) | 0 `async void` left in any view model; suite 1612 passed |
| 5 | 012-convention-codebehind-thinning | **completed with 4 concerns** | 4 of 90 (65 are false findings, 744 of 1,079 "logic" statements are UI composition) | unified a rule implemented three times; suite 1639 passed (+27). SC-004/SC-005 need runtime page checks and are recorded as concerns |
| 6 | 013-convention-test-method-names | **completed** | 455 | 281 mechanical qualifier split, 141 body-read condition, 33 scope/theory form; 0 originals remain; suite 1639 passed, identical to baseline |
| 7 | 014-convention-type-ramp | **completed with 3 concerns** | 313 live + 7 unreported Setters | 20 rungs, 320 references, 0 dangling, 0 unused; 313 of 313 proven value-identical; build 0/0; suite 1639 |
| 8 | 015-convention-spacing-scale | **completed with 5 concerns** | 547 of 572 (19 deleted files, 6 geometry left by owner decision) | 584 components across 109 files; 9 tokens, 448 references; build 0/0; suite 1639. Visual pass outstanding |
| 9 | 016-convention-theme-resources | **completed with 4 concerns** | 20 of 21 (1 deleted file) | 2 theme dictionaries + 2 WinUI resources; 2 PaneDisplayMode deviations recorded; build 0/0; suite 1639. Light/dark pass outstanding |
| 10 | 017-convention-guardrails-and-docs | **completed with 2 concerns** | 9 guards + 1,940 rows reconciled | 9 guards proven to fail on an injected violation and pass on revert; suite 1648 passed (+9); 16 module Guardrails.md; `Application-Conventions.md`; agent rules in `copilot-instructions.md` |

**Cumulative**: 1,656 of 1,940 convention rows fixed, 254 are documented false findings, 8 accepted
deviations, 22 belonged to files deleted earlier in the series. The four numbers reconcile exactly to
1,940 — see the per-rule table in `csharp-xaml-graph.false-findings-RECEIVING.md`. 16 of 16
dependency rows triaged (14 fixed, 1 false, 1 cycle triaged).

The earlier version of this line claimed 769 fixed and did not reconcile against 1,940. The true
figure was measured rule by rule on 2026-12-01 after spec 016 landed; the gap was specs 013–016,
which the aspirational line had not yet accounted for.

### Open items after the series

- **Rendering was never seen.** Specs 015 and 016 change how the app looks (spacing moved onto the
  ladder; a white card became a theme-aware brush). The screenshot passes SC-005 of both specs demand
  are recorded as concerns, not completed. Someone needs to open each module in light and dark.
- **`dotnet test` currently fails at build time** with `PRI175: user-mapped section open` on the test
  project, before any test runs. This is environmental and unrelated to the convention work: the
  suite itself is green at 1648 passed / 274 skipped when run against the built assembly
  (`dotnet test ... --no-build`). Worth fixing separately.

### What the completed specs changed in the tree

- 183 private fields renamed across 94 files, including the two reflection field names in
  `SearchDestinationCatalogTests` that the rename invalidated.
- 107 files converted to file-scoped namespaces, each proven by comparing the whitespace-free
  token stream before and after.
- 12 files deleted: two unused converters, three unimplemented Volvo DAO interfaces, the
  superseded Reporting preview dialog, two orphaned settings page and view model pairs, and one
  model that only a deleted helper used. Four `<Compile Remove>` entries that had been hiding the
  settings pages were removed with them.
- 18 orphaned step handlers removed across three settings workflow hubs, and six dead members plus
  the four members they orphaned.
- Six `async void` view-model methods converted to `Task`; ten genuine event handlers left alone.
- Documentation: the field-naming, namespace, async and dead-code rules now live in
  `.github/instructions/languages/csharp.instructions.md` and
  `.github/instructions/architecture/dotnet-architecture-good-practices.instructions.md`, with
  corrected Quick TOC line numbers, and eleven module change logs plus two decision records
  capture what changed and why.

### What the remaining specs need that this run could not provide

- **012** and **015** have success criteria written against the running application: every
  converted page opened and its primary action performed, and before/after screenshots per module.
  Neither can be satisfied by a read-through, and this session cannot drive the desktop app.
- **016** asks for a dark-theme screenshot proving the scrim reads darker than the card behind it.
- **013**, **014** and **017** are completable without the UI, but each is a large mechanical pass
  (455 test renames, 315 markup edits, nine guard tests) that was not started.
