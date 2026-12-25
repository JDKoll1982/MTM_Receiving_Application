# MTM shared custom tooltip — implementation and usage guide

Last Updated: 2026-12-23

**Repository:** `JDKoll1982/MTM_Receiving_Application`\
**Target branch:** `Module_Receiving-MultiFix-Branch`\
**Inspected commit:** `f7cc68997f05a6966f712834ec947f5196739624` (application version 7.0.1)\
**Audience:** the developer / VS Code coding agent implementing the custom tooltip.

## 1. Goal and implementation decision

Upgrade the existing application-wide tooltip infrastructure to match the approved visual concept: a compact rounded card, thin neutral border, restrained accent strip, contextual icon, prominent optional title, readable body text, and an optional divider and footer. It should look native in the app's Light, Dark, and High Contrast modes.

**Do not create a second tooltip framework or a standalone `MTMToolTip` system.** The target branch already implements a shared custom tooltip ported from MTM Waitlist, and already registers the service and loads its styles. Enhance that implementation. Keep the native `Microsoft.UI.Xaml.Controls.ToolTip` as the host and attach it with the existing `TooltipBehavior` or service. This preserves native hover, focus, touch, dismissal, and placement behavior without custom timing or a parallel popup manager.

The previous visual mockup is a design target, not a pixel specification. Its illustrated inventory table and sample text are not requirements for Receiving. Design for real receiving controls and verified copy.

### Definition of done

- Rich tooltips match the card concept without obscuring important controls unnecessarily.

- Existing standard and Developer-role tooltips keep working.

- Existing help-service keys and data-bound value echoes continue resolving; no duplicated business text in XAML.

- New receiving usage is declarative through the shared behavior, with no new runtime `{Binding}`.

- Existing theme switches, window configurations, and data-grid virtualization work.

- The tooltip does not perform data access, initiate transactions, add packages, or change application settings or workflow behavior.

- A focused build, existing and new tests, and on-device visual/accessibility checks pass.

## 2. Start with actual repository conventions

Before editing, check the working tree and confirm the intended branch. Do not reset, overwrite, or discard local work. Read the current versions of:

1. `AGENTS.md`, `README.md`, `.github/README.md`, and `.github/copilot-instructions.md`.

2. `.github/instructions/architecture/xaml-theme-resources.instructions.md`, `xaml-spacing.instructions.md`, `xaml-typography.instructions.md`, and `module-coupling-constraints.instructions.md`.

3. `docs/development/Application-Conventions.md`, the relevant C# / MVVM instructions, and the applicable module guardrails.

4. `.github/instructions/documentation/module-doc-maintenance.instructions.md` when updating the module documentation.

5. `.github/Skills/winapp-ui-automation/SKILL.md` and its referenced guide when validating the running application with WinApp MCP.

The branch targets .NET 10 / C# 14, `net10.0-windows10.0.22621.0`, Windows App SDK 2.7.0, and includes DevWinUI 11.2.0. Do not change those package versions for this feature. Recheck the current branch if dependencies have changed since the inspected commit.

| Rule | Application to this change |
| - | - |
| MVVM and module boundaries | View uses the behavior; the shared UI service resolves presentation and creates the tooltip. The help service remains the source of static copy. No database or DAO access. |
| XAML binding | Use `x:Bind` for dynamic values; no new runtime `{Binding}`. |
| Code-behind | Keep views presentation-only. Avoid per-view tooltip event handlers or construction code. |
| Typography | Every new explicit XAML FontSize uses a named resource from `TypeRamp.xaml`. |
| Spacing | Spacing, row/column spacing, margin, and padding use the existing 0, 4, 8, 12, 16, 24, 32, 40, 48 ladder; 20 and 28 are not allowed. |
| Color | Use semantic `ThemeResource` brushes. No page-level hex colors or C# hard-coded RGB. |
| Names | File-scoped namespace, private instance fields `_camelCase`, private static fields `s_camelCase`, existing underscore class/file naming. |
| Observable state | If needed, use PascalCase `[ObservableProperty]` partial properties; avoid fields and MVVMTK0045. |
| WinRT collection expressions | When assigning to an interface collection type, use a concrete array cast such as `(string[])[a, b]`; avoid CsWinRT1032. |
| Testing | xUnit, FluentAssertions, Moq where appropriate; name tests `Method_ShouldResult_WhenCondition`. |
| Diagnostics | Clear Problems findings for opened files, per repository rules; stop and report a fix requiring out-of-scope changes. Never conceal warnings or loosen guards. |

Request approval first for a new package, DI host change, new cross-module dependency, database/schema change, or meaningful new architecture. These are not necessary for the recommended implementation.

## 3. Verified existing implementation map

| Existing path | Role / prescribed change |
| - | - |
| `Module_Core/Themes/Tooltip.xaml` | Owns standard and Developer chrome/container/text styles. Extend it with rich card styles; retain existing keys and compact styles. |
| `Module_Core/Themes/TypeRamp.xaml` and `Spacing.xaml` | Source for existing typography and spacing tokens; do not duplicate or globally alter them. |
| `Module_Core/Themes/MaterialIcons.xaml` | Existing Material.Icons.WinUI3 styling; use its icon control if appropriate, rather than new assets or packages. |
| `Module_Shared/Contracts/IService_SharedTooltip.cs` | Existing service contract: ResolvePresentation, CreateTooltip, ApplyToElement. Preserve current signatures and default parameters. |
| `Module_Shared/Services/Service_SharedTooltip.cs` | Resolves help/fallback text, determines Developer mode, applies theme styles, and attaches native ToolTip. Extend here. |
| `Module_Shared/Services/Model_TooltipPresentation.cs` | Existing positional record (Text, AssociatedFiles, IsDeveloperMode). Extend additively with optional metadata; preserve its three existing positional arguments. |
| `Module_Shared/Services/TooltipBehavior.cs` | Existing attached ResourceKey, FallbackText, AssociatedFiles. Resolves service after element load. Reuse this public entry point. |
| `Module_Shared/Services/SharedServiceLocator.cs` | Existing bridge for XAML-created behaviors. Do not add a second service locator. |
| `Module_Core/Contracts/Services/IService_Help.cs` | GetTooltip(key) returns the body text; GetHelpContent(key) returns the structured help record. Both already exist. |
| `Module_Core/Services/Help/Service_Help.cs` | InitializeTooltips() is the canonical static tooltip content catalog. Enrich matching records here. |
| `Module_Core/Models/Core/Model_HelpContent.cs` | Already has Title, Content, Icon, IconKind, Severity and HelpType. Reuse them. |
| `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs` | Existing singleton registration for IService_SharedTooltip; leave it intact. |
| `App.xaml` | Already merges Tooltip.xaml after DevWinUI and the type/spacing/theme dictionaries. Do not merge it again. |
| `App.xaml.cs` | Already publishes the registered service to SharedServiceLocator during application startup. Do not rewire startup. |
| `MainWindow.xaml` | Existing real examples: version-status and Infor Visual source pills use TooltipBehavior.AssociatedFiles and x\:Bind FallbackText. These are regression cases. |
| `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedTooltipTests.cs` | Existing help resolution, fallback, normalization and Developer-role tests. Extend rather than replace. |
| `MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_TooltipUsageTests.cs` | Guards against literal tooltip text and validates static help keys. Adapt it to recognize the existing attached behavior. |

The current service uses `TooltipStandardChromeStyle`, `TooltipStandardContainerStyle`, `TooltipStandardTextStyle`, `TooltipDeveloperChromeStyle`, `TooltipDeveloperContainerStyle`, `TooltipDeveloperRootPanelStyle`, and `TooltipDeveloperTitleStyle`. Do not rename those keys or remove the legacy compact rendering. The Developer variant currently emphasizes its outline; the presentation records association paths, but the renderer does **not** display those paths. Preserve that distinction and do not start exposing developer metadata to ordinary operators.

## 4. Visual design contract

All measurements below are effective XAML pixels (not physical monitor pixels). Use adaptive sizing rather than a fixed height.

| Part | Rich style target |
| - | - |
| Outer card | 8 px corner radius (matches existing tooltip chrome); 1 px border; opaque/lightweight themed surface |
| Width | Aim for 280–360 px for authored help; use a 360 px max as an initial design target, but allow narrower fitting. Compact echoes size to content. |
| Accent | 4 px strip, inset 4 px from card edges if necessary to avoid bleeding through rounded corners |
| Icon tile | 32 × 32, 8 px radius; icon 16–20 px geometry for MaterialIcon; use type ramp if specifying FontSize on FontIcon |
| Internal padding | 12 px; 8 px between title/icon; 8 px vertical group gap |
| Title | FontSizeBodyLarge (16), SemiBold, primary foreground, wrap |
| Body | FontSizeBody (14) or existing FontSizeBodySmall (13) for compact content; wrap, no forced ellipsis |
| Footer | FontSizeCaptionLarge (12) with secondary text brush; optional single divider above; wrap |
| Divider | 1 px, DividerStrokeColorDefaultBrush |
| Elevation | Prefer native tooltip/popup elevation; verify the result before adding another shadow |
| Pointer | Conditional stretch goal, see section 7; never render an incorrectly positioned arrow |
| Interaction | No links, action buttons, keyboard traps, animations that delay reading, or nested popups |

### Semantic variants

Keep the surface and typography uniform. Color is supplementary to icon and text.

| Intent | Suggested resource references (verify in the installed WinUI defaults/current dictionaries) |
| - | - |
| Information (default) | AccentFillColorDefaultBrush / accent or neutral subtle icon-tile fill |
| Warning | SystemFillColorCautionBrush and, where available, matching caution background |
| Critical/error | SystemFillColorCriticalBrush and matching critical background |
| Success | SystemFillColorSuccessBrush and matching success background |
| Help | Default accent or neutral fill with a help icon |

The existing `Enum_HelpSeverity` contains Info, Warning, Critical only. Map those values to information, caution, critical renderers in v1. Use the existing help record's icon to distinguish help. Success and distinct help-colored variants are optional future explicit presentation tones if a real usage demands them; **do not invent enum members in Enum_HelpSeverity**, introduce a purple brush solely for decoration, or infer severity from words in the tooltip. Avoid mapping warning to an error color.

Use framework semantic brushes where verified; for a tooltip-specific custom palette only if needed, define resources centrally with Light, Dark and HighContrast equivalents and add or update the convention-aware dictionary validation rather than whitelisting arbitrary page hex colors. The first implementation can avoid all new literal colors entirely.

## 5. Implement in the existing shared stack

### Phase 1 — Preserve data resolution and enrich the presentation

- [ ] Keep `ResolvePresentation(string? resourceKey, IEnumerable<string>? associatedFiles = null, string? fallbackText = null)` and the other existing public method signatures unchanged.

- [ ] Preserve current fallback order exactly: help text for an existing key, then nonblank fallback text, then the key itself if it is unknown; when both key and fallback are blank, the service returns its existing default text (`More details`). The behavior should not attach such a placeholder to an element that requested no tooltip.

- [ ] Preserve trim, de-duplication (case-insensitive), order and role flag as tested today.

- [ ] For a nonblank resource key, obtain the structured help record using `_helpService?.GetHelpContent($"Tooltip.{resourceKey}")`. Continue to resolve body text through the existing GetTooltip path so its established behavior and unit-test mocks remain valid. Do not double-prefix the key (XAML uses `Button.Refresh`, while the help record uses `Tooltip.Button.Refresh`).

- [ ] In the presentation record, retain existing positional members. Add optional init properties for a title, footer, MaterialIconKind (nullable if no authored icon), and existing Enum_HelpSeverity. Choose names consistent with nearby models. This is an additive change, not a replacement record or ViewModel.

- [ ] Populate structured title/icon/severity from the help record when it exists. Skip a blank title and footer; do not copy the body into the title. The current catalog often has only Content, so support its legacy compact format. A missing structured record must still display the resolved body.

- [ ] Use the existing `Model_HelpContent.IconKind` conversion/validation rather than parsing icon strings in the view. Validate an icon is appropriate for the tooltip and use a safe default; avoid displaying the default HelpCircle on every compact value echo.

- [ ] If rich footer text is needed, add an optional `TooltipFooter` property to the existing help record with an empty default, or an equally small documented tooltip-specific extension. If observable, use the repository's partial-property form and initialize it in the model constructor (as other fields are initialized). Do not assemble a footer by splitting punctuation or guessing from body text.

- [ ] Keep dynamic value echoes (blank key) compact: show exactly the current bound value, wrap on width constraints, and do not invent titles, icons, statuses, or footer copy. Developer mode remains an outline distinction rather than a duplicate renderer with separate layouts.

- [ ] Map the structured metadata into styles, not into arbitrary Brush objects or screen state in the record. No theme lookup or XAML construction in the resolution method.

A backward-compatible record shape (illustrative; integrate with the actual file and namespaces):

```csharp
using System.Collections.Generic;
using Material.Icons;
using MTM_Receiving_Application.Module_Core.Models.Enums;

namespace MTM_Receiving_Application.Module_Shared.Services;

public sealed record Model_TooltipPresentation(
    string Text,
    IReadOnlyList<string> AssociatedFiles,
    bool IsDeveloperMode
)
{
    public string? Title { get; init; }
    public string? Footer { get; init; }
    public MaterialIconKind? IconKind { get; init; }
    public Enum_HelpSeverity Severity { get; init; } = Enum_HelpSeverity.Info;
}
```

Retain the record's existing documentation where applicable. Do not make the model depend on UI objects or on the concrete help service.

### Phase 2 — Extend the canonical stylesheet

Update `Module_Core/Themes/Tooltip.xaml`. Centralize all rich-card styling here. Keep legacy keys, use `BasedOn` where appropriate, and avoid changing unrelated theme files. Styles are consumed through the existing `ApplyStyle` lookup in Service_SharedTooltip; use the exact agreed keys on both sides.

Example additions inside the current ResourceDictionary (not a replacement for its whole contents):

```xml
<Style x:Key="TooltipRichContainerStyle"
       TargetType="Border"
       BasedOn="{StaticResource TooltipStandardContainerStyle}">
    <Setter Property="Padding" Value="0" />
    <Setter Property="MaxWidth" Value="360" />
</Style>

<Style x:Key="TooltipDeveloperRichContainerStyle"
       TargetType="Border"
       BasedOn="{StaticResource TooltipDeveloperContainerStyle}">
    <Setter Property="Padding" Value="0" />
    <Setter Property="MaxWidth" Value="360" />
</Style>

<Style x:Key="TooltipRichTitleStyle" TargetType="TextBlock">
    <Setter Property="Foreground" Value="{ThemeResource ToolTipForeground}" />
    <Setter Property="FontSize" Value="{StaticResource FontSizeBodyLarge}" />
    <Setter Property="FontWeight" Value="SemiBold" />
    <Setter Property="TextWrapping" Value="Wrap" />
    <Setter Property="VerticalAlignment" Value="Center" />
</Style>

<Style x:Key="TooltipRichBodyStyle" TargetType="TextBlock"
       BasedOn="{StaticResource TooltipStandardTextStyle}">
    <Setter Property="FontSize" Value="{StaticResource FontSizeBody}" />
</Style>

<Style x:Key="TooltipRichFooterStyle" TargetType="TextBlock">
    <Setter Property="Foreground" Value="{ThemeResource TextFillColorSecondaryBrush}" />
    <Setter Property="FontSize" Value="{StaticResource FontSizeCaptionLarge}" />
    <Setter Property="TextWrapping" Value="Wrap" />
</Style>

<Style x:Key="TooltipRichPanelStyle" TargetType="StackPanel">
    <Setter Property="Margin" Value="12" />
    <Setter Property="Spacing" Value="{StaticResource SpacingSnug}" />
</Style>

<Style x:Key="TooltipRichAccentStyle" TargetType="Border">
    <Setter Property="Width" Value="4" />
    <Setter Property="Margin" Value="4,4,0,4" />
    <Setter Property="CornerRadius" Value="2" />
    <Setter Property="Background" Value="{ThemeResource AccentFillColorDefaultBrush}" />
</Style>

<Style x:Key="TooltipRichWarningAccentStyle" TargetType="Border"
       BasedOn="{StaticResource TooltipRichAccentStyle}">
    <Setter Property="Background" Value="{ThemeResource SystemFillColorCautionBrush}" />
</Style>

<Style x:Key="TooltipRichCriticalAccentStyle" TargetType="Border"
       BasedOn="{StaticResource TooltipRichAccentStyle}">
    <Setter Property="Background" Value="{ThemeResource SystemFillColorCriticalBrush}" />
</Style>

<Style x:Key="TooltipRichIconTileStyle" TargetType="Border">
    <Setter Property="Width" Value="32" />
    <Setter Property="Height" Value="32" />
    <Setter Property="CornerRadius" Value="8" />
    <Setter Property="Background" Value="{ThemeResource SubtleFillColorSecondaryBrush}" />
</Style>

<Style x:Key="TooltipRichDividerStyle" TargetType="Border">
    <Setter Property="Height" Value="1" />
    <Setter Property="Background" Value="{ThemeResource DividerStrokeColorDefaultBrush}" />
</Style>
```

Verify every key against the installed Windows App SDK templates and runtime XAML parser. If a semantic resource differs in this pinned version, use the repo's verified equivalent, not a guessed brush. For the icon use a style (existing MaterialIcon is non-tab-stop), with a theme-aware foreground that contrasts against the tile. Use 20 × 20 geometry or an appropriate verified type ramp rung for a FontIcon. If severity-specific icon styling is useful, add centralized style keys using the same brush semantics.

### Phase 3 — Build the rich card inside Service_SharedTooltip

Keep the existing service's UI-thread requirement: it constructs WinUI elements after an owner is loaded. No cross-thread access, timers, static visual elements, or new UI service.

Implement a small private method such as `CreateRichTooltip(Model_TooltipPresentation presentation)` alongside the existing methods. Keep it readable by extracting a helper only when it improves a coherent visual group. Layout blueprint:

```text
ToolTip (existing standard or developer chrome style)
└── Border (new rich standard/developer container style)
    └── Grid
        ├── Column 0: Border accent; non-focusable, severity style
        └── Column 1: StackPanel (rich panel style)
            ├── Grid (optional header, auto icon / star title; column spacing 8)
            │   ├── Border icon tile containing MaterialIcon (optional)
            │   └── TextBlock title (optional)
            ├── TextBlock body (rich body style)
            ├── Border divider (only when nonblank footer exists)
            └── TextBlock footer (only when nonblank footer exists)
```

- [ ] Construct a fresh visual tree for each tooltip. A UIElement cannot be reused as the child of more than one owner. The singleton service must not cache or share native ToolTip/Border instances.

- [ ] Select chrome/container style based on the already-resolved `IsDeveloperMode`. Standard chrome and Developer chrome should remain different where they already differ; both use the rich content layout.

- [ ] Lay out the width using Grid columns (auto rail, star content), no hardcoded card height, and wrapping title/body/footer. Make the icon header and accent rail purely decorative, never new tab stops.

- [ ] Use existing `ApplyStyle` and constants for style keys. Use XAML styles with ThemeResource references rather than resolving theme-dependent Brush values once in C#. Validate Light/Dark changes while already-created controls remain mounted.

- [ ] Only create the title/header and footer divider when their corresponding fields are meaningful. If no authored metadata is available, retain the existing compact standard/developer construction. Long rich content remains readable and is not silently truncated.

- [ ] Keep `CreateTooltip` as the one construction entry point: resolve presentation once; choose rich if meaningful authored metadata is present; otherwise use existing standard/developer compact methods. Keep `ApplyToElement` attaching through `ToolTipService.SetToolTip`.

- [ ] Do not force a fixed width or height that would crop expanded system text. If a tooltip must be more than a short explanatory paragraph, move the remainder to the existing contextual Help dialog instead of creating a large scrollable tooltip.

- [ ] Keep the existing no-throw startup guarantee. During development, surface resource failures through the repository's existing diagnostics/logging approach (do not silently claim success if an intended style was never applied). Preserve safe fallback content if resources or DI are unavailable. Do not add service host dependencies without approval.

### Phase 4 — Complete lifecycle and dynamic-value handling in TooltipBehavior

The existing behavior already defers attachment until Loaded and splits AssociatedFiles on `|`. Retain that mechanism. The following are specific lifecycle hardening checks for the upgraded richer renderer:

- [ ] A change to FallbackText or ResourceKey on a loaded element updates the attached tooltip on the owning dispatcher. Do not leave the old value visible when a view-model property changes.

- [ ] If key and fallback both become blank after attachment, remove the tooltip that this behavior owns; the current implementation's early return may otherwise leave a stale tooltip. Do not remove a tooltip installed by another owner/behavior (track or compare ownership). If neither was ever set, no tooltip is created.

- [ ] Avoid repeated subscriptions, duplicate tooltip creation from several initial metadata assignments, and retained references after unload or navigation. Existing pending Loaded handlers must be detached once used.

- [ ] Test a recycled data-template element changing its bound value, including populated to blank to populated transitions. Preserve the existing binding mode; where row models truly change, add OneWay only if the source provides change notification.

- [ ] Preserve the role flag resolution on each new presentation. Confirm sign-in/session transitions and Developer versus non-Developer visibility. If mounted tooltips must refresh on a role change, use a scoped existing notification path rather than a new global subscription; get approval if new cross-cutting wiring is needed.

- [ ] A control must have one tooltip owner. Never leave both `ToolTipService.ToolTip` and `shared:TooltipBehavior` on the same control. Preserve existing ToolTipService.Placement / PlacementTarget if meaningful.

- [ ] Do not introduce a new service locator, register a second service in App.xaml.cs, or use new direct view-to-database code.

## 6. How developers use it in XAML

Add this namespace **once** on the containing view if it is not already present; MainWindow uses this namespace alias today:

```xml
xmlns:shared="using:MTM_Receiving_Application.Module_Shared.Services"
```

### 6.1 Static, authored help: recommended

Existing example from View_Receiving_EditMode.xaml, before:

```xml
<Button
    Width="34"
    Height="34"
    Padding="0"
    Command="{x:Bind ViewModel.LoadFromCurrentLabelsCommand}"
    ToolTipService.ToolTip="{x:Bind ViewModel.GetTooltip('Button.LoadRecentCSV'), Mode=OneWay}">
    <FontIcon Glyph="&#xE8E5;" />
</Button>
```

After (proposed migration, retaining the command and existing button layout):

```xml
<Button
    Width="34"
    Height="34"
    Padding="0"
    Command="{x:Bind ViewModel.LoadFromCurrentLabelsCommand}"
    shared:TooltipBehavior.ResourceKey="Button.LoadRecentCSV"
    shared:TooltipBehavior.AssociatedFiles="Module_Receiving/Views/View_Receiving_EditMode.xaml|Module_Receiving/ViewModels/ViewModel_Receiving_EditMode.cs">
    <FontIcon Glyph="&#xE8E5;" />
</Button>
```

The literal is a *resource key*, not user-facing copy. For an icon-only button, also ensure its AutomationProperties.Name is accessible, meaningful, and sourced through the app's existing text conventions. A tooltip does not replace the button's accessible name.

In `Service_Help.InitializeTooltips()`, enrich the **existing** matching record; don't add a duplicate key. The following is example wording; verify the current command behavior before finalizing any revised sentence:

```csharp
AddHelpContent(
    new Model_HelpContent
    {
        Key = "Tooltip.Button.LoadRecentCSV",
        Title = "Load recent labels",
        Content = "Load the most recent saved label dataset.",
        HelpType = Enum_HelpType.Tip,
        Severity = Enum_HelpSeverity.Info,
        Icon = "HelpCircle",
    }
);
```

The `Icon` default is already present in the model; choose a verified, more specific MaterialIconKind when a matching icon exists. After adding the optional footer property, only add footer copy to a record if it communicates a real prerequisite, limitation, or consequence. For example, do **not** claim that data is saved automatically or that a transaction is read-only unless verified. The shared service reads these fields; the view supplies only the key.

### 6.2 Dynamic text / truncated values

Use the existing FallbackText behavior, not a static help-key string pointing at a changing value. This migration keeps the existing OneWay compiled binding:

```xml
<!-- Attribute on the existing Heat Lot autofill button; omit original ToolTipService.ToolTip. -->
shared:TooltipBehavior.FallbackText="{x:Bind ViewModel.HeatLotAutoFillTooltipText, Mode=OneWay}"
```

Within the existing strongly typed receiver selection DataTemplate:

```xml
<TextBlock
    Text="{x:Bind PartNumber}"
    TextTrimming="CharacterEllipsis"
    shared:TooltipBehavior.FallbackText="{x:Bind PartNumber}" />
```

Retain the real element's existing styles, layout, and template type. Keep these echoes compact; never duplicate the full table contents in a tooltip. The existing MainWindow version and Infor Visual source pills already use the same binding pattern and should still work after the redesign.

### 6.3 Placement (only if necessary)

WinUI supports native placement overrides. Example attributes on an owner:

```xml
shared:TooltipBehavior.ResourceKey="Button.Refresh"
ToolTipService.Placement="Bottom"
```

Use the default native placement unless the card would cover relevant content. Verify each explicit placement near screen edges, in maximized/narrow windows, and with display scaling. A placement preference is not a guarantee of the card's actual pixel position.

### 6.4 Imperative use only when XAML cannot express the owner

For dynamically constructed controls that genuinely need an imperative tooltip, reuse a service instance already provided through the owner’s established DI path:

```csharp
_tooltipService.ApplyToElement(
    element,
    "Button.Refresh",
    (string[])["Module_Receiving/Views/View_Receiving_ReceiverSelection.xaml"]
);
```

This demonstrates the existing contract (use actual associated file paths for the real element). The private injected field is named `_tooltipService`. Call on the UI thread and after the element has the appropriate XAML context. Do not introduce view-level service location or business logic to make static XAML use cases imperative.

### 6.5 Content authoring rules

- Title: sentence case, short, describes the control's purpose; no punctuation needed for a label.

- Body: one or two complete, concise sentences, in terms an operator understands. Explain what the control does or how to use it, not its internal name.

- Footer: optional verified detail; never repeat the title or body. Use a complete sentence.

- Do not guess data values, limits, shortcuts, database behavior, or warning conditions. Use actual state for dynamic copy.

- Do not put required instructions, errors, destructive-action confirmation, or exclusive navigation inside a hover-only tooltip. Use the existing Help, validation, InfoBar, dialog, or visible UI affordance.

- Do not attach a tooltip to every cell or control merely to fill space. Keep useful value echoes for truncation and contextual explanations.

- AssociatedFiles is optional, pipe-separated, repository-relative metadata for developer tooling. Never expose paths, credentials or data irrelevant to an operator.

## 7. Pointer and shadow: visual fidelity without brittle placement

The mockup includes a callout pointer. Native WinUI ToolTip supplies its own placement and lifecycle, but no documented general-purpose pointer property. Do not use WPF-only properties or assume a polygon pointing up will still point at the trigger if the native tooltip moves. The reliable first release is the rich rounded card **without a fixed arrow** while retaining all other design details.

If exact mockup fidelity is mandatory, prototype a small triangle as part of the rich card only for an explicit, verified placement and test alternate/edge positions with the actual app. For every placement where alignment cannot be confirmed, collapse the triangle. Maintain keyboard and touch behavior. If reliable geometry requires replacing native ToolTip with a custom Popup, stop and obtain approval before changing that architecture; a cosmetic arrow is not worth losing native accessibility/behavior.

Likewise, first inspect native tooltip elevation with transparent, zero-padding chrome. Add extra elevation only if it can be achieved with a supported WinUI mechanism without double shadows, clipping, or a High Contrast regression.

## 8. Adoption plan: receiving pilot, then app-wide inventory

At the inspected commit, seven receiving XAML views contained 42 direct `ToolTipService.ToolTip` attribute uses: 30 calling GetTooltip with a static key, and 12 using bound text/value expressions. These counts are a baseline, not a substitute for scanning the current checkout.

| View (under Module_Receiving/Views) | Static keys | Bound values | Total |
| - | -: | -: | -: |
| View_Receiving_EditMode.xaml | 19 | 2 | 21 |
| View_Receiving_HeatLot.xaml | 2 | 1 | 3 |
| View_Receiving_POEntry.xaml | 4 | 0 | 4 |
| View_Receiving_ReceiverSelection.xaml | 0 | 8 | 8 |
| View_Receiving_PackageType.xaml | 0 | 1 | 1 |
| View_Receiving_PartSelection.xaml | 1 | 0 | 1 |
| View_Receiving_ManualEntry.xaml | 4 | 0 | 4 |
| **Total** | **30** | **12** | **42** |

Migration order:

1. [ ] Inventory `ToolTipService.ToolTip`, `ToolTipService.SetToolTip`, `new ToolTip`, `TooltipBehavior`, `GetTooltip`, `ApplyToElement`, and `CreateTooltip` across app source, including styles and data templates, excluding build outputs and archived docs. Use Serena / C# XAML Graph when the repo provides their tools.

2. [ ] Upgrade theme + service and validate existing MainWindow behavior first. Do not alter MainWindow navigation/status logic.

3. [ ] Pilot `View_Receiving_EditMode.xaml` static example and `View_Receiving_HeatLot.xaml` dynamic example. Test the actual buttons, including disabled/hidden control behavior, with no transaction or live database writes.

4. [ ] Migrate the remaining eligible receiving call sites (preserve static help key or dynamic source, command, automation name, visibility, IsEnabled, placement, and data-template context). Avoid changing unrelated edit or batch workflow features. If a control is not a FrameworkElement or the specialized control owns its tooltip internally, retain the supported native path or document the exception instead of forcing the behavior.

5. [ ] Re-run inventory and compare counts. Confirm no accidental duplicate ownership or lost dynamic tooltip.

6. [ ] Audit other modules, including direct shell/code-behind assignments and third-party control tooltips. Existing behavior-based sites gain the updated renderer automatically. Propose incremental migrations for the remaining eligible sites; do not blanket-replace all tooltips or alter unrelated module workflows without scope approval.

7. [ ] Use the shared entry point for all future authored custom tooltip usage.

Example local audit commands (PowerShell, from repo root; adapt if rg is unavailable):

```powershell
git status --short
git branch --show-current
rg -n --glob '*.xaml' 'ToolTipService\.ToolTip|TooltipBehavior\.(ResourceKey|FallbackText|AssociatedFiles)' Module_Receiving Module_Shared MainWindow.xaml
rg -n --glob '*.cs' 'ToolTipService\.SetToolTip|new ToolTip|CreateTooltip\(|ApplyToElement\(' Module_Core Module_Shared Module_Receiving MainWindow.xaml.cs
```

## 9. Testing and acceptance checklist

### Automated coverage

Retain the current `Service_SharedTooltipTests` and extend it with examples using the repository's xUnit, FluentAssertions and Moq patterns:

- `ResolvePresentation_ShouldIncludeAuthoredMetadata_WhenHelpRecordResolves`

- `ResolvePresentation_ShouldKeepCompactContent_WhenOnlyFallbackIsProvided`

- `ResolvePresentation_ShouldRetainResolvedText_WhenStructuredHelpRecordIsMissing`

- `ResolvePresentation_ShouldPreserveWarningSeverity_WhenHelpRecordIsWarning`

- Existing help-key success, unresolved-key fallback, default text, associated-file cleanup and Developer role tests must remain green.

Mock GetHelpContent with a real Model_HelpContent when asserting metadata. Do not change the existing GetTooltip mocks to paper over a resolution regression. Headless presentation tests should not instantiate WinUI ToolTip controls; the real UI renderer needs a Windows XAML host.

**Critical existing guard:** View_Receiving_TooltipUsageTests currently searches for `GetTooltip('...')` and requires at least one result. A migration from direct XAML to ResourceKey would otherwise make that check fail or miss new keys. Extend its scan to also collect literal `TooltipBehavior.ResourceKey="..."` attributes (allow any valid prefix/namespace alias); maintain support for old GetTooltip calls while migrating. Prefer parsing XML with namespace-aware checks where feasible. Tests should:

- [ ] Resolve every static ResourceKey through the real help service; no missing entry.

- [ ] Reject literal operator-facing text in native tooltip attributes, and reject literal FallbackText in Receiving for authored help (a dynamic x\:Bind is fine).

- [ ] Catch double ownership on the same XML element.

- [ ] Include bound FallbackText and any retained native dynamic binding in inventory so value echoes aren't mistaken for missing help keys.

- [ ] Require nonzero discovered static keys and nonzero inspected files; preserve existing assertions, do not weaken the test to make migration pass.

- [ ] Use accurately named tests and retain existing convention guards.

Suggested focused validation commands from the repository root on the normal Windows development workstation:

```powershell
dotnet build MTM_Receiving_Application.csproj
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Service_SharedTooltipTests|FullyQualifiedName~View_Receiving_TooltipUsageTests|FullyQualifiedName~ConventionGuardTests"
```

Use the branch's documented platform flags/build procedure if required by WinUI or the installed runtime. For broader rollout, perform the repository's application solution build and relevant module tests. The .slnx omits the test project; a solution build alone is not a test result.

### Real Windows UI verification (WinApp MCP / manual)

Use a safe test environment with no write to the live database. Do not "exercise" destructive commands to show a tooltip. Capture actual app screenshots, not screenshots of a recreated HTML approximation.

| Scenario | Expected result |
| - | - |
| Pointer-hover an authored help button | Rich tooltip appears; title, icon, body and optional footer read correctly. |
| Keyboard Tab to a focusable owner | Native tooltip behavior works without focus moving into the tooltip; accessible owner name remains available. |
| Mouse away / focus away / touch hold and release | Native lifecycle dismisses appropriately with no lingering popup. |
| Light and Dark; switch themes with view mounted | The next displayed card (and open card if dynamically supported) uses correct readable theme colors and consistent border/rail. |
| Windows High Contrast and enlarged system text | No color-only encoding, unreadable label, clipping, or forced fixed height. |
| 100%, 125%, 150% and 200% display scale; narrow/maximized windows; multi-monitor if available | Readable layout, no cutoff near screen edge; pointer not misleading. |
| Long part/receiver number or lengthy dynamic value | Value echo wraps appropriately and is not replaced by a generic title or stale value. |
| Change selection, auto-fill state or data-grid recycled row | Tooltip updates to the current bound value; blank clears prior behavior-owned tooltip. |
| Developer and normal operator sessions | Correct variant, no internal paths exposed to operator; no stale role-specific presentation. |
| Navigation away/back, rapid repeated hover | No accumulating event subscriptions or orphaned tooltip. |
| Existing version-status / Infor Visual status pills | Existing dynamic tooltip detail remains correct, with no changes to version/cache logic. |
| Missing help metadata or service/resources during startup | Safe fallback and no crash/XamlParseException; a diagnostic is recorded during development as appropriate. |

Use the repository WinApp skill for live interaction, screenshot capture and inspection. Compare both themes with the visual concept and fix layout issues before calling the work done. Keep the operator's accessible labels intact and verify the UIA tree where possible.

### Rollback

Use narrowly scoped commits (style/presentation, behavior and tests, then pilot/migration). Keep the old compact styles and method signatures so that a problematic rich renderer can fall back to existing compact construction. If a migrated owner is incompatible, restore its original tooltip binding and document the reason without reverting unrelated work.

## 10. Documentation after implementation

- [ ] Document the new usage pattern (resource key, fallback, optional metadata, developer roles, placement limitations) in the Shared module. Suggested destination for this guide after adaptation: `Module_Shared/Documentation/How-To-Guides/Custom-Tooltips.md` (create the missing parent only if appropriate).

- [ ] Update the appropriate Shared and Receiving `Documentation/Changes-and-Decisions/Change-Log.md` entries; record meaningful decisions in the owning module's Decisions.md per current instructions.

- [ ] Refresh existing docs that describe older tooltip usage; preserve unrelated text and accepted deviations. Include `Last Updated: YYYY-MM-DD` within the first five lines for touched module documents.

- [ ] At handoff, list modified files, which tests actually ran and their results, screenshot examples, deferred call sites/exceptions, and any limitations. Report anything not tested explicitly.

## 11. Primary references

Repository source inspected at the pinned commit (use the working branch's newer code if it changed):

- [Repository instructions](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/.github/copilot-instructions.md)

- [Convention guide](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/docs/development/Application-Conventions.md)

- [Tooltip stylesheet](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Core/Themes/Tooltip.xaml)

- [Tooltip service](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Shared/Services/Service_SharedTooltip.cs)

- [Tooltip behavior](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Shared/Services/TooltipBehavior.cs)

- [Presentation model](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Shared/Services/Model_TooltipPresentation.cs)

- [Help catalog](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Core/Services/Help/Service_Help.cs)

- [Help content model](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/Module_Core/Models/Core/Model_HelpContent.cs)

- [Receiving tooltip guard tests](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/MTM_Receiving_Application.Tests/Unit/Module_Receiving/Views/View_Receiving_TooltipUsageTests.cs)

- [Shared tooltip tests](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/f7cc68997f05a6966f712834ec947f5196739624/MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedTooltipTests.cs)

Microsoft references for supported API behavior:

- [ToolTip class (Windows App SDK)](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.tooltip)

- [ToolTipService and placement](https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.controls.tooltipservice)

- [XAML theme resources](https://learn.microsoft.com/en-us/windows/apps/develop/platform/xaml/xaml-theme-resources)

## 12. Handoff note

This is a branch-specific implementation guide, not a committed patch or a compiled XAML implementation. Repository files and their existing contracts were inspected through GitHub; the Windows app was not launched or built in this session. The style/record snippets are proposed changes that must be integrated and validated against the actual installed Windows SDK and branch. The pointer and optional additional semantic variants are explicitly deferred until their behavior and need are verified.

**Agent instruction:** implement the smallest safe upgrade, follow the phases in order, preserve existing contracts and workflow state, and report concrete validation evidence. Do not introduce a new toolkit or replace the native tooltip lifecycle just to reproduce the illustration.
