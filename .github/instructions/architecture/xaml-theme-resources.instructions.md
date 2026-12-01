---
description: 'Theme resource rules for MTM WinUI 3 markup: no colour literals in pages, the overlay scrim family, the theme-neutral chart palette, and when to use ThemeResource versus StaticResource.'
applyTo: '**/*.xaml'
---

<!-- 
[DOC-META-START]
- File Name: xaml-theme-resources.instructions.md
- Description: Theme resource rules for MTM WinUI 3 markup — no colour literals in pages, the overlay scrim family, the theme-neutral chart palette, and when to use ThemeResource versus StaticResource.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 22-23: # XAML Colours — Theme Resources
  - Line 24-35: ## The Rule
  - Line 36-54: ## The Overlay Family
  - Line 55-67: ## The Chart Palette
  - Line 68-78: ## ThemeResource or StaticResource
  - Line 79-94: ## What Not To Do
- Critical Notes: A page never holds a colour literal. Theme-aware colours use ThemeResource; a chart series palette uses StaticResource from ChartPalette.xaml.
[DOC-META-END]
-->

# XAML Colours — Theme Resources

## The Rule

A page, dialog, or window never sets a colour to a literal hex. The convention scan reports
`#RRGGBB` and `#AARRGGBB` in markup as `xaml.themeresource-colours`:

```
`#26FFFFFF` is a literal colour; the theme resource is used instead.
```

A brush **defined inside a `ResourceDictionary`** is where the theme lives — those definitions are
the destination, not a violation. A hex shown to the user as text is also exempt.

## The Overlay Family

`Module_Core/Themes/OverlayScrims.xaml`, merged in `App.xaml`. Use `ThemeResource`.

| Token | Value | Use for |
| --- | --- | --- |
| `OverlayScrimStrongBrush` | `#CC000000` | The image lightbox backdrop |
| `OverlayScrimModalBrush` | `#99000000` | A dialog backdrop over a page |
| `OverlayScrimSubtleBrush` | `#66000000` | A lighter in-page dim |
| `OverlayHoverBrush` | `#22000000` | A hover overlay on a static surface |
| `OverlayPressedBrush` | `#40000000` | The pressed state of the same overlay |
| `OverlayStrokeBrush` | `#33000000` | A hairline border over content |
| `HeaderChromeRestBrush` | `#26FFFFFF` | The shell user card at rest |
| `HeaderChromeHoverBrush` | `#3DFFFFFF` | The shell user card on hover |

These are alpha-composited over whatever is behind them, and the surface behind already changes with
the theme, so one alpha reads correctly in both. The Light and Dark dictionaries hold the same values
and exist separately so a theme-specific tweak has an obvious home if one is ever needed.

## The Chart Palette

`Module_Core/Themes/ChartPalette.xaml`, merged in `App.xaml`. Use `StaticResource` — a series must
keep its colour when the user switches theme, or a chart is unreadable across a screenshot.

| Token | Value | Use for |
| --- | --- | --- |
| `ChartStatusInfoBrush` | `#0D6EFD` | Delivery schedule: informational |
| `ChartStatusAlertBrush` | `#D90429` | Delivery schedule: late or alerting |
| `ChartStatusWarningBrush` | `#FFC107` | Delivery schedule: warning |
| `ChartStatusPositiveBrush` | `#28A745` | Delivery schedule: on time |
| `ChartCategoryOneBrush` … `SixBrush` | ten-set | Categorical series in the analytics views |

## ThemeResource or StaticResource

- A colour that **should change with the theme** → `{ThemeResource …}`, from a dictionary whose
  brushes live in `ThemeDictionaries`, or from WinUI's own theme resources
  (`SystemFillColorCriticalBrush`, `TextOnAccentFillColorPrimaryBrush`, …).
- A colour that **must not change with the theme** → `{StaticResource …}` from a theme-neutral
  dictionary such as `ChartPalette.xaml`, and say why in a comment.

Prefer a WinUI theme resource over a new one when one already means the right thing. The scanner's
own examples: the critical red is `SystemFillColorCriticalBrush`, not a brand colour.

## What Not To Do

- Do not write `Background="#CC000000"` in a page. Name `OverlayScrimStrongBrush`.
- Do not invent a new brush for a colour WinUI already names.
- Do not put a chart series colour in `ThemeDictionaries`, and do not read one with `ThemeResource`.
- Do not add a colour literal to a page "just for this one badge". If the palette needs a seventh
  category, extend `ChartPalette.xaml`.
- Do not treat an accepted deviation as permission. The two `PaneDisplayMode="Left"` sites are
  recorded in `Module_Settings.Core/Documentation/Changes-and-Decisions/Decisions.md`; a colour
  literal has no such allowance.
