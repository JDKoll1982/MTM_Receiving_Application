# Implementation Plan: Convention Cleanup 10 — Guardrails and Documentation

## Summary

Turn nine written rules into nine failing tests, write the 180 false findings down once, and give
every touched module a `Guardrails.md` that a newcomer can read. This is the spec that keeps specs
008–016 from being undone.

## Project Structure

| Area | Files |
| --- | --- |
| Guard tests | `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs` (new), plus a `ConventionGuardExemptions.cs` beside it |
| False-findings report | `csharp-xaml-graph.false-findings.md` at the workspace root |
| Agent rules | `.github/copilot-instructions.md` |
| Convention guide | `docs/development/Application-Conventions.md` (new) |
| Module docs | `Documentation/Guardrails.md`, `Change-Log.md`, `Decisions.md` for every touched module |
| Instruction files | the eight files specs 008–016 already edited, verified for consistency |

## Target shape

```csharp
public sealed class ConventionGuardTests
{
    [Fact]
    public void PageMarkup_ShouldNameATypeRampRung_InsteadOfANumericSize()
    {
        var offenders = XamlFiles()
            .Where(f => !IsThemeDictionary(f))
            .SelectMany(f => RawFontSizeMatches(f))
            .ToList();

        offenders.Should().BeEmpty(
            "a page names a rung from Module_Core/Themes/TypeRamp.xaml; {0}", Describe(offenders));
    }
}
```

Every guard follows the same four lines: enumerate the files that rule applies to, filter out the
exemption list, collect offenders as `file:line`, assert empty with a message that prints them.

## Call paths

The guard reads files, not objects. It locates the repo root by walking up from
`AppContext.BaseDirectory` until `MTM_Receiving_Application.slnx` is found — the same approach the
existing `StoredProcedureCoverageTests` uses to read `Database/`.

## States

| Surface | Before | After |
| --- | --- | --- |
| A new raw `FontSize` | passes the build | fails `PageMarkup_ShouldNameATypeRampRung_…` |
| A new `Spacing="6"` | passes the build | fails `PageMarkup_ShouldUseTheFourEpixelScale_…` |
| A new hex in a page | passes the build | fails `PageMarkup_ShouldNameAThemeBrush_…` |
| A block-scoped namespace | passes the build | fails `SourceFiles_ShouldDeclareFileScopedNamespaces` |
| A `_cache` static | passes the build | fails `PrivateStaticFields_ShouldBePrefixedWithS` |
| An `async void` in a view model | passes the build | fails `ViewModelMethods_ShouldNotBeAsyncVoid_…` |
| The 180 false findings | re-investigated every scan | one report, one row each |

## Screens

No screen changes. The visual outcome of the series is verified in specs 014, 015, and 016; this
spec adds nothing a user sees.

## Constitution Check

- **MVVM flow** — the guard for `async void` in a view model actively protects it.
- **`x:Bind` only** — no binding changes.
- **`.xaml.cs` rule** — spec 012 enforces it; a guard for it is listed as a follow-up rather than
  built here, because the rule needs an AST-shaped check (count statements per handler) that a
  regex would get wrong. Recorded in `research.md` as deliberate scope.
- **MySQL / Infor Visual / DAO** — untouched.
- **Testing rules** — the guard tests are xUnit + FluentAssertions, named
  `MethodName_ShouldResult_WhenCondition`-adjacent (a repo-wide invariant takes the scope form
  `_ForEveryX`, per spec 013). `IAsyncLifetime` is not needed; the scans are synchronous.
- **Documentation duty** — this spec is the documentation duty for the whole series.

### Complexity Tracking

Nine new tests and one new report. The alternative is a written rule with no enforcement, which the
last 1,940 rows demonstrate does not hold.

## Sequencing

1. Re-run both scans and reconcile the counts, because specs 008–016 changed the tree.
2. Write `csharp-xaml-graph.false-findings.md` first — it is the input a future agent needs most.
3. Write the guard tests, one at a time, proving each catches an injected violation.
4. Update `.github/copilot-instructions.md`.
5. Write `docs/development/Application-Conventions.md`.
6. Complete module documentation.
7. Verify the whole series with a final scan.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A guard produces noise and gets disabled | Each guard has an exemption list and is proven on an injected violation before it is committed |
| A guard makes the test run slow | Measure it; the file scan is seconds. If it exceeds 15 s, narrow the glob rather than dropping the guard |
| A module without a `Documentation/` folder is skipped | FR-008 requires the mandatory set per `module-doc-maintenance.instructions.md`; list the modules and tick them |
| The false-findings report drifts from the scan | It is regenerated from the final scan in T0xx, not from this plan's transcription |
| A later agent "fixes" a MediatR `Handle` | The report says why it cannot be, and the guard's `Async` rule skips interface implementations |
