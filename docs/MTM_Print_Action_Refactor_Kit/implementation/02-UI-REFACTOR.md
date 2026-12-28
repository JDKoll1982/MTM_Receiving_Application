# Native WinUI 3 design system

A compact, polished industrial workstation interface: card-like form groups, legible title/description, 1:1 existing artwork, accessible states, emphasis on the next legitimate action. Match the implemented dashboard without copying browser CSS into XAML. Use app theme resources and existing controls/styles; support Light, Dark, High Contrast and theme switches. No second windowing system.

| Role | Starting point (DIP, adapt to app resources) |
|---|---|
| Dialog outer padding | 24, reduce to 16 at constrained width |
| Between groups | 16 |
| Inner group padding | 16 |
| Between paired fields | 12–16 |
| Label-to-control gap | 6 |
| Group radius | Existing Card/ControlCornerRadius (~8) |
| Title | App TitleTextBlockStyle or equivalent; wrap |
| Group title / label | Existing subtitle/body strong and caption styles |
| Icon | 56×56 or 64×64, Uniform; same artwork proportions |
| Button targets | Existing heights, prefer 40–44 in larger workflow |
| Wide forms | 2 columns if adequate, 1 at constrained width |
| Footer | Native dialog buttons or existing window/footer row |

Use logical Grid Star/Auto sizing and MinWidth carefully; no fixed pixel coordinates or exact screenshot dimensions. Existing modal widths vary (End of Day around 460–560; Delivery and Book around 620–760; four medium dialogs around 520–620; Message around 820–900). Increase only when work area allows. Preserve native ContentDialog XamlRoot sizing, title, PrimaryButtonText, SecondaryButtonText, close and DefaultButton, existing show/owner helper. Constrained ScrollViewer inside tall dialog, not overlapping footer. Message preview moves below input at narrow widths. Respect max/restored Windows state, taskbar, DPI and native window controls. Dedicated workflows stretch available width; keep list/table scroll and headers stable. Real preview must use existing bitmap/preview pipeline, not mockup iframe.

Use distinct enabled, disabled, hover, pressed, loading and focused styles with theme resources; don't add “Unavailable” text to disabled actions. Disabled commands remain non-invokable, including keyboard/automation. Preserve CanExecute binding and current tooltip. Do not rely on color alone for validation or selection. Use labels, not placeholder-only input.

## UI hierarchy
- Header: meaningful title plus one short useful line; small existing artwork optional (remove if it displaces content on small dialog). If host already has title/header, avoid duplication.
- Body: semantic groups in task order. Persistent labels, optional values explicitly optional, units and format where useful, existing inline status/error. Promote actual data-derived summary if already present or trivial from current selections; do not invent totals or fetch new data.
- Action bar: preserve all existing commands. “Preview & Print” only for existing paths that open preview; exact current actions otherwise. Standard Cancel/Close/Back; no duplicate navigation.
- Queue & tables: existing controls/virtualization. Align quantities right, text left. Preserve dynamic columns/sorting, select-all/none, expand/collapse and keyboard selection. No truncated IDs without full text access. No invented filters.
- Empty/loading: existing IsBusy, error and result paths, contextual message and existing recovery. Never block UI on image load.

## Conventions
- Read AGENTS.md, Copilot and local instructions. WinUI uses x:Bind, not runtime Binding. Preserve binding modes and DateChanged handlers; don't turn dates TwoWay without proof. Preserve observable property generation, CanExecute, conversion, async naming, DI and style conventions.
- Create small shared header/group/summary styles only if genuinely reused; prefer existing resources. Grid, StackPanel, ScrollViewer, Border and native controls. Don't assume WPF triggers, HTML/CSS, arbitrary responsive breakpoints or nonexistent toolkit properties. Prefer existing adaptive mechanisms, VisualStateManager/AdaptiveTrigger when valid, else measured code-behind for layout only.
- Keep DatePicker and error messages visible. Preserve validation args.Cancel = true and Message asynchronous PO lookup deferral/cancellation; never close invalid input. Avoid blocking UI thread.
- Native accessibility: AutomationProperties.Name/HelpText for icon-only actions and controls needing explicit label, logical keyboard order, visible focus, Escape cancel, Enter only with existing default behavior. Meaningful names, screen-reader selection/busy states, no icon-only primary.
- Use current app icon assets and package URIs. The kit asset copies are visual references, not new production assets. No invented logo or duplicated assets.
- Verify text/display scaling and narrow windows on Windows; inspect focus, scroll, clipping, tab order. Use approved repo automation.
