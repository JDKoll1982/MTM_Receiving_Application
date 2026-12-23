# Custom Tooltips

Last Updated: 2026-12-23

The application uses one shared custom tooltip built on the native WinUI `ToolTip` control. Views
attach it with `TooltipBehavior`; the tooltip service resolves the text and metadata through the help
service and applies the themed card styles from `Module_Core/Themes/Tooltip.xaml`.

## Attach a tooltip in XAML

Add the namespace to the view:

```xml
xmlns:shared="using:MTM_Receiving_Application.Module_Shared.Services"
```

For authored help, use the help key from `Service_Help.InitializeTooltips`:

```xml
<Button
    Command="{x:Bind ViewModel.RefreshCommand}"
    shared:TooltipBehavior.ResourceKey="Button.Refresh">
    <FontIcon Glyph="&#xE72C;" />
</Button>
```

For a dynamic value echo, bind the value to `FallbackText` instead. Do not use a static help key for
changing text:

```xml
<TextBlock
    Text="{x:Bind PartNumber}"
    TextTrimming="CharacterEllipsis"
    shared:TooltipBehavior.FallbackText="{x:Bind PartNumber}" />
```

A control must have only one tooltip owner. Do not keep `ToolTipService.ToolTip` alongside
`TooltipBehavior`. Keep the control's `AutomationProperties.Name`; a tooltip does not replace it.
`AssociatedFiles` is optional pipe-separated repository metadata for developer tooling and is not
shown to operators.

## Authored help records

Rich tooltips read the structured `Tooltip.<ResourceKey>` record in `Service_Help`:

- `Title` is the sentence-case heading. When it is blank, the tooltip stays in the compact legacy
  layout.
- `Content` is the body sentence shown by `GetTooltip`.
- `Icon` is a `MaterialIconKind` name, rendered in the icon tile.
- `Severity` (`Info`, `Warning`, `Critical`) chooses the accent rail and icon tone.
- `TooltipFooter` is optional; when present, a divider and footer are drawn below the body.

Keep body copy to one or two short sentences and add a footer only for a real prerequisite,
limitation, or consequence. Do not put required actions, errors, or destructive confirmations in a
tooltip; use the existing Help, validation, InfoBar, or dialog surface.

## Rendering

- The native `ToolTip` host keeps hover, focus, touch, dismissal, and placement behavior.
- Rich cards have a rounded border, a 4 px severity accent rail, an icon tile, title, body, and an
  optional divider and footer. They use theme resources so Light, Dark, and High Contrast follow the
  application theme.
- Dynamic value echoes stay compact and show only their bound value.
- The card has no pointer arrow; native placement is used. Use `ToolTipService.Placement` only when a
  specific screen needs it, and verify the result near window and screen edges.
- Developer mode keeps the developer outline while using the same rich layout.

## Lifecycle and tests

`TooltipBehavior` waits for `Loaded` before resolving the service, updates the tooltip when
`ResourceKey` or `FallbackText` changes, and removes its own tooltip when both become blank. It never
removes a tooltip owned by another control.

Run the focused tests after changing tooltip code:

```powershell
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Service_SharedTooltipTests|FullyQualifiedName~View_Receiving_TooltipUsageTests|FullyQualifiedName~ConventionGuardTests"
```
