# Application Conventions

Last Updated: 2026-12-19

The rules the convention scanner enforces, why each one exists, and where the canonical home for
each is. Nine of them are now guarded by tests in
`MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`, so breaking one fails the
build instead of accumulating silently until the next audit. The compiler and SonarQube guard the
remaining conventions listed under "Compiler-enforced conventions".

## Why this file exists

A scan in late 2026 found **1,940 convention violations** across fifteen rules. None of them were
caught when they were introduced, because no instruction file stated most of them and nothing
failed. Twenty different text sizes had accumulated over 70 files; nobody could answer "what size is
our body text" without a search.

The remediation ran as ten specs (008–016) and closed 1,656 findings. The rest were false findings
(254), accepted deviations (8), or rows whose file was deleted first (22). The full accounting is in
`csharp-xaml-graph.false-findings-RECEIVING.md`.

## The guarded rules

### 1. A text size is a ramp rung, never a number

`FontSize="{StaticResource FontSizeBody}"`, never `FontSize="14"`.

- Canonical home: `Module_Core/Themes/TypeRamp.xaml` — 20 role-named rungs.
- Guidance: `.github/instructions/architecture/xaml-typography.instructions.md`.
- Guard: `PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize`.

### 2. Spacing comes from one ladder

`0, 4, 8, 12, 16, 24, 32, 40, 48`. **20 and 28 are multiples of four but off-scale** — the easiest
mistake in the repository.

- Canonical home: `Module_Core/Themes/Spacing.xaml` — 6 spacing doubles, 3 thickness tokens.
- Guidance: `.github/instructions/architecture/xaml-spacing.instructions.md`.
- Guard: `PageMarkup_ShouldUseTheFourEpixelScale_ForEverySpacingValue`.

### 3. A colour is a theme resource or a palette rung

- Canonical homes: `OverlayScrims.xaml` (theme-aware, use `ThemeResource`),
  `ChartPalette.xaml` and `LabelArtworkPalette.xaml` (theme-neutral, use `StaticResource`).
- Guidance: `.github/instructions/architecture/xaml-theme-resources.instructions.md`.
- Guard: `PageMarkup_ShouldNameAThemeBrush_InsteadOfAColourLiteral`.

### 4. Namespaces are file-scoped

`namespace X.Y.Z;` on one line, no braces, no extra indent level.

- Guidance: `.github/instructions/languages/csharp.instructions.md`.
- Guard: `SourceFiles_ShouldDeclareFileScopedNamespaces_ForEverySourceFile`.

### 5. A private static field is `s_camelCase`, a private instance field is `_camelCase`

- Guidance: `.github/instructions/languages/csharp.instructions.md`.
- Guards: `PrivateStaticFields_ShouldBePrefixedWithS_ForEveryStaticField`,
  `PrivateInstanceFields_ShouldBePrefixedWithUnderscore_ForEveryInstanceField`.
- Note: the static guard's regex must require a type token. Without it the pattern silently matches
  nothing and reads green — that exact bug was found and fixed while writing the guard.
- This rule describes **fields only**. An `[ObservableProperty]` member is not a field; see rule 10.

### 6. A test name has three underscore parts

`Method_ShouldResult_WhenCondition`. Two alternatives are accepted when a condition would have to be
invented: a scope form (`_ForEachTwoSegmentLocation`) or a theory form (`_ForEachExpression`).

- Guidance: `.github/instructions/testing/testing-strategy.instructions.md` and the test project's
  `README.md`. The README previously documented the wrong order, which is how 455 names went wrong.
- Guard: `TestMethods_ShouldStateMethodScenarioAndExpectation_ForEveryTestMethod`.
- The guard identifies a test by its `[Fact]`/`[Theory]` attribute, not by an exemption list. A
  Task-returning helper in a test class is not a test.
- No part may be empty: `Method__ShouldResult_Condition` is not a three-part name. The rename in
  spec 013 produced 293 of them, and they passed until the guard rejected a doubled underscore
  (2026-12-03).

### 7. A Task-returning method ends with `Async`

- Guard: `TaskReturningMethods_ShouldEndWithAsync_ForEveryTaskReturningMethod`.
- Exemption: MediatR's `IRequestHandler<T>.Handle`. Renaming it would break the interface.
- Enforced by the convention guard above; SonarQube reports the same deviation as `S4261`.

### 8. A view model method is never `async void`

A view model has no event handler, so there is nowhere for the exception to go.

- Guard: `ViewModelMethods_ShouldNotBeAsyncVoid_OutsideAnEventHandler`.

### 9. An observable member is a partial property, not a field

```csharp
[ObservableProperty]
public partial bool IsBusy { get; set; } = true;
```

- Why: the toolkit's field-based generation raises `MVVMTK0045` in this WinUI project — the generated
  code is not AOT compatible across the WinRT boundary, and it is the single largest warning family in
  the repository (1,375 fields across 160 files when the migration started).
- A partial property is PascalCase with no prefix, because it *is* a property; the `_camelCase` rule in
  rule 5 does not apply to it. The generated property keeps the name the field produced, so call sites
  and `{x:Bind}` paths are unchanged.
- An initializer stays on the declaration; the generator moves it into the constructor. Defaults do not
  need to be re-homed in a hand-written constructor.
- An `OnXChanged` / `OnXChanging` hook must repeat the property's type *exactly*, nullability included.
  The generator declares `partial void OnXChanged(T oldValue, T newValue)` from the property type, so a
  hand-written `T? oldValue` on a non-nullable property is `CS8826`.
- A constructor assignment now runs the hooks, where a field assignment was silent. When a hook starts
  async work or resets state, gate it behind an `_isInitialising` flag cleared at the end of the
  constructor.
- A view model never re-declares a member `ViewModel_Shared_Base` already offers (`StatusMessage`,
  `Title`, `IsBusy`, `StatusSeverity`, `IsStatusOpen`). The duplicate hides the base property
  (`CS0108`) and silently breaks `ShowStatus(...)`, which writes the base member. Set the initial value
  in the constructor instead.
- Guidance: `.github/instructions/languages/csharp.instructions.md` and
  `.github/instructions/architecture/mvvm-pattern.instructions.md`.

## Compiler-enforced conventions

These are not guarded by `ConventionGuardTests`; the C# compiler or a WinRT source generator already
fails or warns on the shape, so no separate test is needed.

### A collection expression converted to a read-only interface is cast to an array

```csharp
IReadOnlyList<string> keys = (string[])[ThemeLightOption, ThemeDarkOption];
```

- Why: `CsWinRT1032`. A collection expression targeting `IEnumerable<T>`, `IReadOnlyCollection<T>` or
  `IReadOnlyList<T>` has no defined concrete type, which the WinRT generator refuses for AOT and
  trimming. The array cast pins the concrete type, and an array satisfies all three interfaces.
- The cast goes on the collection expression, never on the interface:
  `(IReadOnlyList<string>)[...]` is the same warning with extra noise.
- Applies to property initializers, method arguments, constructor arguments and return values alike.

### An observable hook repeats its property type exactly

Covered by rule 9. The generated declaration uses the property type verbatim, so `T` and `T?` are not
interchangeable there.

## Accepted deviations

Recorded, not silently ignored. Each has a rationale at the site and an entry below.

| Rule | Site | Why |
| --- | --- | --- |
| `xaml.pane-display-auto` | `MainWindow.xaml` `NavigationView` | The shell pane carries the mode chips; `Auto` collapses it to a top strip on a narrow window and drops the labels the workflow needs |
| `xaml.pane-display-auto` | `View_Settings_CoreWindow.xaml` | Mirrors the shell pane so moving between the two does not shift navigation |
| `xaml.spacing-scale` | 6 pane-gutter margins (260 ×3, 220 ×2, 80 ×1) | Structural geometry beside a column chooser, not rhythm. No on-scale value can express them |

The `PaneDisplayMode` decision is in
`Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`.

## Known false findings

Rules that are wrong for this codebase. Do not "fix" them. Full justification per rule is in
`csharp-xaml-graph.false-findings-RECEIVING.md`.

Counts below are from the 0.8.2 build reinstalled on 2026-12-07 06:16. That build removed five
of these rules altogether (`async.no-async-void`, `naming.async-suffix`, `naming.acronym-casing`,
`data.no-credentials`, `di.centralised-registration`) and cut `mvvm.thin-codebehind` to the view
mechanics below. The build also reports 0 workflow risk spots, so the `workflow.*` rows are gone.

| Rule | False rows | Why the rule is wrong here |
| --- | --- | --- |
| `mvvm.thin-codebehind` | 44 | Control-tree construction, layout measurement, focus and sort state, control population — the view model owns the workflow |
| `xaml.pane-display-auto` | 2 | The two recorded `PaneDisplayMode` deviations above |
| `naming.constant-pascal` | 1 | `GWLP_HWNDPARENT` is the Win32 `GetWindowLongPtr` index name and must match the Windows header |

## SonarQube false findings

| Rule | Site | Why the rule is wrong here |
| --- | --- | --- |
| `csharpsquid:S2325` | `ViewModel_Receiving_BatchEdit` label properties (`CancelText`, `TitleText`, `FindingsPaneText`, `PreviewText`, `AcknowledgementText`, `ChangedOnlyText`, `RetryText`) | The rule sees a property whose body only calls the static `Text(...)` helper and asks for a static property. These are read through `{x:Bind ViewModel.X, Mode=OneWay}` in `Dialog_Receiving_BatchEdit.xaml`, and `TitleText`/`CancelText` are read from the dialog's code-behind. A static property would remove the instance binding path, so the finding is marked false positive on the server rather than "fixed". |

The 44 `mvvm.thin-codebehind` rows and the two `PaneDisplayMode` rows are now recorded in
`csharp-xaml-graph.profile.json` under `findings.exemptions`, so the extension still lists them
with their reason instead of dropping them. The remaining 6 `mvvm.thin-codebehind` rows are
genuine: a view holds a MySQL, quality-hold, settings or privileges service and does the work
in code-behind instead of the view model. The other 2 `naming.constant-pascal` rows
(`PAGE_SIZE`, `ICONS_PER_PAGE`) are genuine too.

## Running the guards

```powershell
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~ConventionGuardTests"
```

Nine tests, about one second. Each failure names the offending file and line, so the fix does not
need a scanner run.

## Adding a new convention

1. Write the rule in the matching file under `.github/instructions/`.
2. Add a guard test that scans for it and names file and line on failure.
3. **Prove the guard works**: inject one violation, confirm it fails, revert, confirm it passes. A
   guard that has never failed is not a guard — the static-field regex above read green for weeks
   while matching nothing.
4. Record any accepted deviation here and in the owning module's `Decisions.md`.
