---
description: 'Type ramp rules for MTM WinUI 3 markup: every FontSize names a rung in TypeRamp.xaml, how to add or change a rung, and why a page never holds a number.'
applyTo: '**/*.xaml'
---

<!-- 
[DOC-META-START]
- File Name: xaml-typography.instructions.md
- Description: Type ramp rules for MTM WinUI 3 markup — every FontSize names a rung in TypeRamp.xaml, how to add or change a rung, and why a page never holds a number.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 24-25: # XAML Typography — The Type Ramp
  - Line 26-50: ## The Rule
  - Line 51-77: ## The Rungs
  - Line 78-85: ## Changing a Size
  - Line 86-91: ## Adding a Rung
  - Line 92-102: ## What Not To Do
  - Line 103-115: ## Standalone Projects
  - Line 116-121: ## Why This Exists
- Critical Notes: A page never sets FontSize to a number. FontSize="{StaticResource FontSizeBody}" is correct; FontSize="14" is the violation.
[DOC-META-END]
-->

# XAML Typography — The Type Ramp

## The Rule

A page never sets a `FontSize` to a number. Text and glyph alike take their size from the type ramp:

```xml
<!-- Correct -->
<TextBlock FontSize="{StaticResource FontSizeBody}" Text="Part number" />
<FontIcon FontSize="{StaticResource FontSizeIcon}" Glyph="&#xE77B;" />

<!-- Wrong — the number belongs in TypeRamp.xaml, not here -->
<TextBlock FontSize="14" Text="Part number" />
<FontIcon FontSize="40" Glyph="&#xE77B;" />
```

A value that names a resource or a binding is not raw. `Module_Core/Themes/TypeRamp.xaml` is the
only file in the solution allowed to hold a numeric size, and it is merged into
`Application.Resources` in `App.xaml` alongside `MaterialIcons.xaml` and
`ModuleAccentBrushes.xaml`.

The same rule applies inside a `Style` `Setter`:

```xml
<Setter Property="FontSize" Value="{StaticResource FontSizeBodyLarge}" />
```

## The Rungs

Twenty rungs, named for role and ordered by size. Read the role column, not the number.

| Rung | Value | Use for |
| --- | --- | --- |
| `FontSizeCaptionMicro` | 9 | The smallest metadata |
| `FontSizeCaptionSmall` | 10 | Footnotes, dense hint text |
| `FontSizeCaption` | 11 | Grid cell metadata |
| `FontSizeCaptionLarge` | 12 | The common secondary label |
| `FontSizeBodySmall` | 13 | Compact body text |
| `FontSizeBody` | 14 | Default body |
| `FontSizeBodyMedium` | 15 | Body, one step up |
| `FontSizeBodyLarge` | 16 | Emphasis, form values, the most used rung |
| `FontSizeSubtitle` | 18 | Card and section subheads |
| `FontSizeSubtitleLarge` | 20 | Larger subheads |
| `FontSizeTitleSmall` | 22 | Dialog titles |
| `FontSizeTitle` | 24 | Page titles |
| `FontSizeTitleLarge` | 26 | Window and hero titles |
| `FontSizeHeading` | 28 | Landing headings |
| `FontSizeDisplaySmall` | 32 | Display text |
| `FontSizeDisplay` | 34 | Display text |
| `FontSizeDisplayLarge` | 36 | The largest text |
| `FontSizeIcon` | 40 | Standard glyph |
| `FontSizeIconLarge` | 42 | Prominent glyph |
| `FontSizeIconDisplay` | 64 | Hero glyph |

## Changing a Size

Change the number in `TypeRamp.xaml`, once. Every page naming that rung follows, which is the whole
point — before the ramp existed the same change meant editing up to 93 markup sites.

If a change would move only *some* of a rung's users, do not edit the rung. That is a design
decision about those pages, not a typography fix; add a rung or give the outlier its own role name.

## Adding a Rung

1. Add the `x:Double` to `TypeRamp.xaml` with a role name. Never name it `FontSize18` or `FontSize14`.
2. Place it in the ordering comment block it belongs to (caption, body, title, display, glyph).
3. Use it. A rung nothing references is dead weight — the ramp currently has zero unused rungs.

## What Not To Do

- Do not write `FontSize="16"`. The convention scan reports it as `xaml.no-raw-fontsize`.
- Do not name a rung after its number.
- Do not add a per-page `Style` whose only purpose is a font size. Use the attribute with a
  resource reference; a `Style` sets more than `FontSize` and will fight an existing `Style`
  assignment.
- Do not copy the ramp into a second file. If a standalone project needs it, link the source (see
  below).
- Do not convert a bound size. `FontSize="{x:Bind ...}"` is already compliant.

## Standalone Projects

`MTM_Database_Deployment` is a separate `WinExe` with no reference to the main application, so it
cannot see the app-level dictionary. It compiles the same source file under its own logical path:

```xml
<Page Include="..\Module_Core\Themes\TypeRamp.xaml">
  <Link>Themes\TypeRamp.xaml</Link>
</Page>
```

and merges it as `ms-appx:///Themes/TypeRamp.xaml`. One ramp in the repository, no copy to drift.

## Why This Exists

`convention-violations.json` reported 315 numeric `FontSize` values across 70 files in twenty
distinct sizes. The consequence was not aesthetic: nobody could answer "what size is our body
text", because fourteen different pages answered it differently. The ramp converts that question
into a single lookup.
