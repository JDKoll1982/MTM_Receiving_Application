# Implementation Plan: Convention Cleanup 9 — Colours Come From The Theme

## Summary

Three colour families move into dictionaries — overlay scrims, a chart palette, and the two theme
brushes WinUI already provides — and two `PaneDisplayMode` findings become a recorded decision.
Twenty-one colour sites across ten files, plus two attributes that change by documentation only.

## Project Structure

| File | Colours | Kind |
| --- | --- | --- |
| `MainWindow.xaml` | `#26FFFFFF` (`Setter Value` at `:104`), `#3DFFFFFF` (`:110`) | header chrome, in `VisualState.Setters` |
| `Module_Core/Dialogs/View_Shared_ImageLightbox.xaml` | `#CC000000` (`Background` at `:11`) | overlay scrim |
| `Module_Receiving/Views/View_Receiving_LabelOverlayDialog.xaml` | `#99000000` (`Background` at `:843`) | overlay scrim |
| `Module_Reporting/Views/View_Reporting_PreviewPage.xaml` | `#66000000` | overlay scrim |
| `Module_Reprint/Views/View_Reprint_Main.xaml` | `#22000000`, `#40000000` | overlay scrim |
| `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml` | `#FFFFFFFF`, `#33000000` | text-on-colour, overlay |
| `Module_Scanner/Views/View_Scanner_Workbench.xaml` | `#C42B1C` (`Background` at `:405`) | WinUI critical red |
| `Module_ShipRec_Tools/Views/View_Tool_DeliverySchedule.xaml` | `#0D6EFD`, `#D90429`, `#FFC107`, `#28A745` | chart palette |
| `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml` | `#7B1FA2`, `#E91E63`, `#00BCD4` | chart palette |
| `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalyticsTopDays.xaml` | `#3CB371`, `#9370DB`, `#1E90FF` | chart palette |

Out of scope: `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml:393` — spec 010 deletes that
file.

## Target shape

```xml
<!-- Module_Core/Themes/OverlayBrushes.xaml — theme-aware -->
<ResourceDictionary.ThemeDictionaries>
    <ResourceDictionary x:Key="Light">
        <SolidColorBrush x:Key="OverlayScrimLight"   Color="#22000000" />
        <SolidColorBrush x:Key="OverlayScrimMedium"  Color="#66000000" />
        <SolidColorBrush x:Key="OverlayScrimStrong"  Color="#99000000" />
        <SolidColorBrush x:Key="OverlayScrimOpaque"  Color="#CC000000" />
        <SolidColorBrush x:Key="ChromeTranslucent"   Color="#22000000" />
    </ResourceDictionary>
    <ResourceDictionary x:Key="Dark">
        <SolidColorBrush x:Key="OverlayScrimLight"   Color="#33000000" />
        <SolidColorBrush x:Key="OverlayScrimMedium"  Color="#99000000" />
        <SolidColorBrush x:Key="OverlayScrimStrong"  Color="#CC000000" />
        <SolidColorBrush x:Key="OverlayScrimOpaque"  Color="#E6000000" />
        <SolidColorBrush x:Key="ChromeTranslucent"   Color="#26FFFFFF" />
    </ResourceDictionary>
</ResourceDictionary.ThemeDictionaries>
```

```xml
<!-- Module_Core/Themes/ChartPalette.xaml — theme-neutral, exact hexes preserved -->
<SolidColorBrush x:Key="ChartSeriesBlue"   Color="#0D6EFD" />
<SolidColorBrush x:Key="ChartSeriesRed"    Color="#D90429" />
<SolidColorBrush x:Key="ChartSeriesAmber"  Color="#FFC107" />
<SolidColorBrush x:Key="ChartSeriesGreen"  Color="#28A745" />
<SolidColorBrush x:Key="ChartSeriesPurple" Color="#7B1FA2" />
<SolidColorBrush x:Key="ChartSeriesPink"   Color="#E91E63" />
<SolidColorBrush x:Key="ChartSeriesCyan"   Color="#00BCD4" />
<SolidColorBrush x:Key="ChartSeriesSea"    Color="#3CB371" />
<SolidColorBrush x:Key="ChartSeriesViolet" Color="#9370DB" />
<SolidColorBrush x:Key="ChartSeriesAzure"  Color="#1E90FF" />
```

```xml
<!-- a page -->
<Grid Background="{ThemeResource OverlayScrimOpaque}">
<Button Background="{ThemeResource SystemFillColorCriticalBrush}">
<VisualState.Setters>
    <Setter Target="UserCardBorder.Background" Value="{ThemeResource ChromeTranslucent}" />
</VisualState.Setters>
```

## States

| Surface | Before | After |
| --- | --- | --- |
| Overlay scrim | 6 hand-typed alphas | 4 named rungs, Light + Dark |
| Chart series colour | 10 hexes in 3 pages | 10 palette rungs in 1 dictionary |
| Critical red | `#C42B1C` in a page | `{ThemeResource SystemFillColorCriticalBrush}` |
| Header hover chrome | `#26FFFFFF` only | theme-aware, works in both themes |
| `PaneDisplayMode` | `Left`, undocumented | `Left`, documented in markup and `Decisions.md` |

## Screens

| Screen | Why it is checked |
| --- | --- |
| `View_Shared_ImageLightbox` | the heaviest scrim; check in both themes |
| `View_Receiving_LabelOverlayDialog` | scrim over a busy page |
| `View_Reporting_PreviewPage`, `View_Reprint_Main` | overlay rungs that must stay distinct |
| `View_Scanner_Workbench` | the critical-red button must still read as destructive |
| `View_Tool_DeliverySchedule`, `View_Tool_ReceivingAnalytics`, `View_Tool_ReceivingAnalyticsTopDays` | series colours must be pixel-identical |
| `MainWindow` header | hover and pressed states, both themes |
| `View_Volvo_ShipmentEntry` | text-on-colour |

## Constitution Check

- **MVVM flow** — untouched; resources only.
- **`x:Bind` only** — untouched.
- **MySQL / Infor Visual / DAO** — untouched.
- **`ThemeResource` vs `StaticResource`** — a colour that must change with theme takes
  `ThemeResource`; the chart palette must not shift, so it takes `StaticResource`. This is recorded
  per resource so a later "consistency" pass does not switch them all.
- **Existing theme overrides** — `App.xaml` already carries `Light` and `Dark`
  `ThemeDictionaries` for `PersonPictureForegroundThemeBrush`, `PersonPictureEllipseFillThemeBrush`,
  and `CardStrokeColorDefaultBrush`. The new overlay family follows that same pattern rather than
  inventing a second one.
- **Documentation duty** — FR-009 plus the `Decisions.md` record for `PaneDisplayMode`.

### Complexity Tracking

Two new dictionaries and one documented decision. The status quo is six unexplained scrim alphas and
ten unshared chart hexes, so the vocabulary strictly improves.

## Risk register

| Risk | Mitigation |
| --- | --- |
| A `Setter Value` in a `VisualState` does not accept `ThemeResource` | It does; if the build disagrees, fall back to a `StaticResource` from the same family and record it |
| A dark ramp makes a scrim invisible against a dark card | SC-005: screenshot dark theme with a dialog open |
| The chart palette is "normalised" to one hue family by a later pass | The palette is `StaticResource` and documented as series identity, not a theme |
| `PaneDisplayMode` is "fixed" by a later scan run | The decision is in `Decisions.md` and the markup carries the reason |
| `#C42B1C` replacement shifts the hue | `SystemFillColorCriticalBrush` is the same value; verify against the screenshot |
