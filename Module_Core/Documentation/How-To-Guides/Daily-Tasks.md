# Module_Core Daily Tasks — Design Tokens and Shared Themes

Last Updated: 2026-12-01

This guide covers the two dictionaries in `Module_Core/Themes/` that every page reads, and how to use
them instead of typing numbers into markup.

## The two dictionaries

| File | Holds | Merged by |
| --- | --- | --- |
| `TypeRamp.xaml` | 20 named text and glyph sizes | `App.xaml`, and `MTM_Database_Deployment/App.xaml` via a linked page |
| `Spacing.xaml` | 6 spacing doubles and 3 thickness tokens | `App.xaml`, and `MTM_Database_Deployment/App.xaml` via a linked page |

Both are merged next to `MaterialIcons.xaml` and `ModuleAccentBrushes.xaml`, before any page is
created, so a `StaticResource` reference in a page always resolves.

## Picking a text size

Read the role, not the number. The common ones:

- `FontSizeBody` (14) for ordinary labels and values.
- `FontSizeBodyLarge` (16) for emphasis and form values — the most used rung in the app.
- `FontSizeCaptionLarge` (12) for secondary labels and grid metadata.
- `FontSizeIcon` (40) for a standard glyph.
- `FontSizeTitle` (24) for a page title.

The full table with all 20 rungs is in
`.github/instructions/architecture/xaml-typography.instructions.md`.

## Picking a gap

Allowed values are `0, 4, 8, 12, 16, 24, 32, 40, 48`. **20 and 28 are off-scale** even though they
are multiples of four; they are the easiest mistake to make here.

- `SpacingSnug` (8) is the default `StackPanel` gap.
- `SpacingDefault` (12) separates related items inside a group.
- `SpacingSection` (24) separates sections.
- `PaddingCard` (24) is a card's inner padding.

The full table and the rounding rules are in
`.github/instructions/architecture/xaml-spacing.instructions.md`.

## Changing a size or a gap everywhere

Change the number once, in the dictionary. Every page naming that token follows. Before these
dictionaries existed, the same change meant editing up to 93 markup sites for a text size and 146
component values for a spacing rung.

If a change would move only *some* of a token's users, that is a design decision about those pages
rather than a token edit. Add a token or leave the outlier alone — do not edit the shared value and
accept the collateral movement.

## A page that cannot use the shared dictionary

`MTM_Database_Deployment` is a separate executable with no reference to the main application. It
compiles the same source files under its own logical paths:

```xml
<Page Include="..\Module_Core\Themes\TypeRamp.xaml">
  <Link>Themes\TypeRamp.xaml</Link>
</Page>
```

so there is one ramp and one scale in the repository, never a copy that can drift. Follow the same
pattern for any other standalone project rather than copying a dictionary.

## Checks before you finish

- No numeric `FontSize` anywhere except `TypeRamp.xaml`.
- No off-scale `Spacing`, `RowSpacing`, `ColumnSpacing`, `Margin`, or `Padding` component
  (`BorderThickness` is exempt).
- New tokens have a role name and at least one user.
- `dotnet build MTM_Receiving_Application.slnx` is clean.
