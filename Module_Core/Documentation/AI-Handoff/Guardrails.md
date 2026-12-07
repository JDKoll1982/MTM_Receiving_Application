# Guardrails

Last Updated: 2026-12-01

Conventions this module was found breaking, and what to do instead. The full reasoning for each
rule is in `docs/development/Application-Conventions.md`.

## What the convention scan found here

| Rule | What it means | Findings |
| --- | --- | --- |
| `layout.file-scoped-namespace` | Namespaces are file-scoped | 52 |
| `naming.static-field-s` | Private static fields are `s_camelCase` | 41 |
| `naming.async-suffix` | Task-returning methods end with `Async` | 3 |
| `naming.banned-abbreviation` | naming.banned-abbreviation | 2 |
| `xaml.spacing-scale` | Spacing comes from the 4-epx ladder | 2 |
| `mvvm.thin-codebehind` | mvvm.thin-codebehind | 2 |
| `xaml.themeresource-colours` | A colour is a theme resource or a palette rung | 1 |
| `data.no-credentials` | data.no-credentials | 1 |
| `async.no-async-void` | A view model method is never `async void` | 1 |

All of these are resolved. The counts are kept so a regression in this module is recognisable
as the same mistake rather than a new one.

## Do

- Name a type ramp rung for every text or glyph size: `FontSize="{StaticResource FontSizeBody}"`.
  Never write `FontSize="14"`. The ramp is `Module_Core/Themes/TypeRamp.xaml`.
- Keep every `Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin` and `Padding` component on the
  ladder `0, 4, 8, 12, 16, 24, 32, 40, 48`. 20 and 28 are off-scale. Tokens live in
  `Module_Core/Themes/Spacing.xaml`.
- Name a brush, never a hex: `OverlayScrims.xaml` for theme-aware colours (read with
  `ThemeResource`), `ChartPalette.xaml` or `LabelArtworkPalette.xaml` for fixed palettes (read with
  `StaticResource`).
- Declare `namespace X.Y.Z;` on one line.
- Prefix a private static field with `s_` and a private instance field with `_`.
- Write test names as `Method_ShouldResult_WhenCondition`.

## Do not

- Do not add a numeric `FontSize`, an off-scale spacing value, or a colour literal to this module.
- Do not copy a theme dictionary into this module. Reference the one in `Module_Core/Themes/`.
- Do not invent a `_When…` suffix on a test name. Read the arrange block, or use a scope form.
- Do not "fix" a rule listed as a false finding in `csharp-xaml-graph.false-findings-RECEIVING.md`.

## Validation

```powershell
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~ConventionGuardTests"
```

Nine guards, about one second. A failure names the offending file and line.
