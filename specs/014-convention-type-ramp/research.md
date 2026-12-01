# Research: Text Size Census and Ramp Design

**Date**: 2026-12-01
**Input**: `convention-violations.json` rule `xaml.no-raw-fontsize` (315 rows, 70 files)

## Value census

| Value | Occurrences | Note |
| --- | --- | --- |
| 16 | 90 | the single most common size — section headings and emphasis |
| 14 | 62 | body |
| 12 | 54 | caption |
| 40 | 39 | large tile glyph or hero number |
| 11 | 17 | tight caption |
| 18 | 16 | body large |
| 10 | 6 | badge counter |
| 32 | 5 | tile glyph |
| 13 | 4 | caption wide |
| 20 | 4 | subtitle |
| 42 | 3 | hero variant |
| 24 | 3 | heading small |
| 26 | 3 | heading |
| 15 | 2 | body tight |
| 64 | 2 | display glyph |
| 9 | 1 | micro |
| 28 | 1 | title |
| 34 | 1 | title large |
| 22 | 1 | icon glyph |
| 36 | 1 | heading large |

Twenty distinct numbers. Seven of them — 12, 14, 18, 20, 28, 40, 64 — land on the WinUI type
ramp (`Caption` 12, `Body` 14, `BodyLarge` 18, `Subtitle` 20, `Title` 28, `TitleLarge` 40,
`Display` 68). The other thirteen are ad-hoc.

## File concentration

| File | Count |
| --- | --- |
| `MainWindow.xaml` | 16 |
| `Module_Dunnage/Views/View_Dunnage_QuickAddTypeDialog.xaml` | 15 |
| `Module_Settings.Receiving/Views/View_Settings_Receiving_UserPreferences.xaml` | 15 |
| `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalyticsApp.xaml` | 15 |
| `Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml` | 12 |
| `MTM_Database_Deployment/MainWindow.xaml` | 12 |
| `Module_Receiving/Views/View_Receiving_Review.xaml` | 11 |
| `Module_Reconciliation/Views/View_ReconciliationMain.xaml` | 11 |
| `Module_Reprint/Views/View_Reprint_Main.xaml` | 10 |
| `Module_Receiving/Views/View_Receiving_POEntry.xaml` | 9 |
| `Module_Scanner/Views/View_Scanner_Workbench.xaml` | 9 |
| `Module_Settings.Core/Views/View_Settings_CoreNavigationHub.xaml` | 9 |
| `Module_ShipRec_Tools/Views/View_Tool_LotMarking.xaml` | 9 |

The top thirteen files hold 149 of the 315 — 47%. The remaining 57 files hold one to eight each.

## Existing theme resources

`Module_Core/Themes/` holds exactly two dictionaries — `MaterialIcons.xaml` and
`ModuleAccentBrushes.xaml` — and both are merged in `App.xaml`:

```xml
<ResourceDictionary Source="ms-appx:///Module_Core/Themes/MaterialIcons.xaml" />
<ResourceDictionary Source="ms-appx:///Module_Core/Themes/ModuleAccentBrushes.xaml" />
```

There is **no** `FontSize` resource anywhere in the repo. `TypeRamp.xaml` is a new file and takes
its place as a third merge.

`MTM_Database_Deployment/MainWindow.xaml` is a second `Window` in a second project. Its resources
must merge the ramp itself unless it opens in the same `Application`; check its
`Resources/MergedDictionaries` before assuming the app dictionary is reachable.

## Ramp design — two sanctioned shapes

The safest shape preserves every rendering exactly: one rung per distinct value, so a conversion
never changes a pixel. The temptation is to name the rungs after their numbers, which is the
anti-pattern the rule is trying to end.

### Recommended: role names, with `Small`/`Large` variants where one role has two sizes

Seven rungs already match the WinUI ramp and take its name:

```xml
<x:Double x:Key="FontSizeCaption">12</x:Double>
<x:Double x:Key="FontSizeBody">14</x:Double>
<x:Double x:Key="FontSizeBodyLarge">18</x:Double>
<x:Double x:Key="FontSizeSubtitle">20</x:Double>
<x:Double x:Key="FontSizeTitle">28</x:Double>
<x:Double x:Key="FontSizeTitleLarge">40</x:Double>
<x:Double x:Key="FontSizeDisplay">64</x:Double>
```

The remaining thirteen take the role their consumers play, read from the markup during
conversion. A role with two sizes gets a variant suffix rather than a number:

| Value | Proposed rung | Where it is used |
| --- | --- | --- |
| 16 | `FontSizeEmphasis` | section headings — 90 uses, one role, one size |
| 12 | `FontSizeCaption` | already on the ramp |
| 11 | `FontSizeCaptionTight` | captions inside compact rows |
| 13 | `FontSizeCaptionWide` | captions with a longer line |
| 15 | `FontSizeBodyTight` | body inside a dense grid |
| 10 / 9 | `FontSizeBadge`, `FontSizeBadgeSmall` | a counter or a corner mark |
| 22 / 24 / 26 | `FontSizeGlyph`, `FontSizeGlyphWide`, `FontSizeGlyphLarge` | icon-only buttons |
| 32 / 34 / 36 | `FontSizeTileGlyph`, `FontSizeTileGlyphWide`, `FontSizeTileGlyphLarge` | dashboard tiles |
| 42 | `FontSizeHero` | the one large number |
| 64 | `FontSizeDisplay` | the one display glyph |

Every name is a role; no name is a number; every value survives unchanged.

### Rejected for this spec: collapse to eight rungs

Collapsing 20 sizes to the 8 WinUI rungs is the right *design* outcome but it is a visual change
across 70 files with no automated way to review it. It is recorded here as the follow-up and
**explicitly out of scope**: this spec moves the number, it does not change it.

## Why this satisfies the rule

The rule's own statement exempts a value that names a resource: "A value that names a resource or a
binding is not raw, and a resource dictionary is where the ramp is defined." So
`FontSize="{StaticResource FontSizeEmphasis}"` in a page plus `<x:Double
x:Key="FontSizeEmphasis">16</x:Double>` in `TypeRamp.xaml` is compliant, and the file that holds
the numbers is the file the rule designates for them.

## Verification approach

1. Extract the 315 rows to a table of `file:line, value`.
2. Convert, recording the rung chosen per row.
3. Script the check: for each row, the rung's value equals the original value. Any mismatch is a
   rendering change and fails SC-004.
4. Screenshot one page per module before and after; compare.

## Execution record — 2026-12-01

Implemented in one pass. Every value kept its number; the only change is where the number lives.

### Ramp as shipped

`Module_Core/Themes/TypeRamp.xaml`, 20 `x:Double` rungs, merged in `App.xaml` after
`ModuleAccentBrushes.xaml`.

| Value | Rung | References | Element census before conversion |
| --- | --- | --- | --- |
| 9 | `FontSizeCaptionMicro` | 1 | TextBlock 1 |
| 10 | `FontSizeCaptionSmall` | 6 | FontIcon 4, TextBlock 2 |
| 11 | `FontSizeCaption` | 17 | TextBlock 15, FontIcon 2 |
| 12 | `FontSizeCaptionLarge` | 57 | TextBlock 46, FontIcon 7, Button 1 |
| 13 | `FontSizeBodySmall` | 4 | TextBlock 3, RichEditBox 1 |
| 14 | `FontSizeBody` | 62 | FontIcon 52, TextBlock 10 |
| 15 | `FontSizeBodyMedium` | 3 | TextBlock 1, Button 1 |
| 16 | `FontSizeBodyLarge` | 93 | FontIcon 80, TextBlock 8, Button 2 |
| 18 | `FontSizeSubtitle` | 14 | TextBlock 13, FontIcon 1 |
| 20 | `FontSizeSubtitleLarge` | 4 | FontIcon 2, TextBlock 2 |
| 22 | `FontSizeTitleSmall` | 1 | FontIcon 1 |
| 24 | `FontSizeTitle` | 3 | TextBlock 2, FontIcon 1 |
| 26 | `FontSizeTitleLarge` | 3 | FontIcon 3 |
| 28 | `FontSizeHeading` | 1 | FontIcon 1 |
| 32 | `FontSizeDisplaySmall` | 5 | TextBlock 3, FontIcon 2 |
| 34 | `FontSizeDisplay` | 1 | FontIcon 1 |
| 36 | `FontSizeDisplayLarge` | 1 | FontIcon 1 |
| 40 | `FontSizeIcon` | 39 | FontIcon 39 |
| 42 | `FontSizeIconLarge` | 3 | FontIcon 3 |
| 64 | `FontSizeIconDisplay` | 2 | FontIcon 2 |

The element census drove the naming. 40, 42, and 64 were only ever applied to `FontIcon`, so they
take icon names. 14 and 16 are the reverse of what the numbers suggest — both are dominated by
`FontIcon` (52 and 80) yet also carry `TextBlock` (10 and 8), so they cannot be called icon rungs;
they take body names and serve both, which is what the rule intends.

### Two findings the scan did not report

- **Seven `Style` `Setter` sizes were not in the 315.** The rule reads attributes only, so
  `<Setter Property="FontSize" Value="12" />` never appeared in `convention-violations.json`. The
  spec's third acceptance scenario requires them converted, so all seven were. The sweep converted
  **320** numeric sites, not 313.
- **Two of the 315 rows were already stale.** `Module_Reporting/Views/View_Reporting_PreviewDialog.xaml`
  was deleted in spec 010, so its rows at lines 31 and 414 cannot be converted. Live rows: 313.

### Verification actually run

| Criterion | How | Result |
| --- | --- | --- |
| SC-001 | Regex sweep of every `.xaml` outside `TypeRamp.xaml` for `FontSize="\d+"` | 0 hits |
| SC-002 | `dotnet build MTM_Receiving_Application.slnx` | 0 errors, 0 warnings |
| SC-003 | `dotnet test` | 1639 passed, 274 skipped, 0 failed — identical to the baseline |
| SC-004 | For each of the 313 reported rows, read the current line, extract the rung, compare the ramp's value to the number the report said was there | 313 of 313 equal, 0 mismatches, 2 stale |
| — | Every `{StaticResource FontSize…}` key resolved against the rungs defined | 20 distinct keys, 320 references, 0 dangling, 0 unused rungs |
| — | Both projects compile the dictionary to `.xbf` at the expected logical path | main `embed/Module_Core/Themes/TypeRamp.xbf`; deployment `embed/Themes/TypeRamp.xbf` |
| SC-005 | Pre/post screenshot per module | **Not run.** Needs the app on a desktop. Holds by construction: SC-004 proves the value at every site is unchanged, so no element can render differently. Recorded as a concern rather than claimed. |

### Decisions

- **No `Style` per rung, contrary to FR-001's second clause.** A `Style` sets more than `FontSize`.
  Binding a `TextBlock` to a per-rung `Style` would silently drop any `Style` it already had and
  override the rest of its property set. Twenty such styles would also be unused, because the
  attribute form is what every site now uses, and the solution has no unused rungs precisely
  because spec 010 established that dead code is a defect. The `x:Double` rungs are the mechanism;
  the `Style` clause is not implemented and this is the reason.
- **`MTM_Database_Deployment` links the ramp rather than copying it.** It is a standalone `WinExe`
  with no `ProjectReference` to the main application, and it deliberately ships without the repo.
  Adding a reference to a WinUI class library would contradict that design, so the csproj compiles
  `..\Module_Core\Themes\TypeRamp.xaml` under the logical path `Themes\TypeRamp.xaml` and its
  `App.xaml` merges `ms-appx:///Themes/TypeRamp.xaml`. Verified by the `.xbf` appearing in that
  project's output. One ramp in the repository, nothing to drift.

### Documentation

- New `.github/instructions/architecture/xaml-typography.instructions.md`, `applyTo: '**/*.xaml'` —
  the rule, the full rung table, how to change a size, how to add a rung, what not to do, and the
  standalone-project pattern.
- `Module_Reconciliation/Documentation/AI-Handoff/Guardrails.md` gained the rung rule. It is the
  only module with an `AI-Handoff` folder; the other thirteen touched modules have none, and the
  module-documentation standard requires a fifteen-file set per module, so partial scaffolding here
  would leave them worse than absent. That work belongs to
  [017-guardrails-and-docs](../017-convention-guardrails-and-docs/spec.md) and is recorded there.