# WinUI 3 implementation guide

Open index.html in a browser. Select the moon or sun in the title bar to compare themes. Use the six destinations on the left. At smaller widths use the menu button to expand their labels. The final destination demonstrates an error in the originating workflow. The preview simulates draft fields in memory, review, an optional sample screenshot and the error handoff. Lists and filters show sample records. Actions send nothing. Reload to reset.

## Shell and page structure

Reuse the host's title bar, system caption controls, NavigationView, keyboard handling and Frame. The mock title bar, avatar, sample-data label, sample records, theme shortcut and error-demo destination serve the preview only. Never draw a second set of window buttons. In an existing shell, map Feedback Center to an expandable navigation group with children. Keep unrelated application destinations present. Where the host requires tabs, preserve those outer tabs and adapt the feedback destinations inside the designated content region.

- **Window**. Approximate a 44 effective pixel title bar with a small app icon and 12-point-style caption text (12 effective pixels in XAML). Reuse native backdrop settings. The preview uses a tinted gradient to suggest Mica.
- **NavigationView**. Use left display, 254 open and 52 compact at a window width of 1130 or less. NavigationViewItemHeader groups are New feedback, Activity and Management. Add accessible names and tooltips to compact icons. Use a selected item indicator 3 wide and 16 tall. Bind the selected route to the existing navigation service. Restrict the reviewer destination at both UI and service boundaries. No second NavigationView when the host already provides one.
- **Content**. Use a layer background with an 8-radius top-left corner, maximum width 1256, 36 horizontal padding and 26 top padding. Use a 28/36 semibold title line with muted parent, chevron and current destination. Render as a real BreadcrumbBar only when the parent is navigable. The preview label is static. Allow wrapping. Under 611 window width show just the page title.
- **Body**. Inside the content area use a star column, 16 gap and 292-wide details rail. When the available inner body width is below 850 use a 268 rail. Below 780 stack the details below the form and let them stretch. These are container thresholds for integration. The preview approximates them using the shell breakpoints at 1130 and 880. Never use window width alone when a persistent host pane changes available space. Use a single ScrollViewer per form. Put virtualized lists in a bounded row with independent scrolling.
- **Theme**. Use native theme resources in light, dark, system and high contrast. Preview accents are #0067C0 and #60CDFF. Use the actual system accent in production. Use Segoe UI Variable with Segoe UI fallback. Use the host icon convention, for example SymbolIcon, FontIcon or PathIcon. Inline SVG in the prototype represents the intended icon semantics.

| Preview element | Implementation contract |
|---|---|
| Problem, improvement, history, community, administration, error | Bug, lightbulb, document, people, shield, warning outline icons. Use existing icon resources or PathIcon geometry. |
| Cards | Border with CardBackgroundFillColorDefaultBrush and CardStrokeColorDefaultBrush, 1 stroke, 8 radius, 20 padding. Separate right cards with 12 gap and 16 padding. |
| Typography | Native TitleTextBlockStyle for the page, 16 semibold section headings, 14 body and 12 secondary text. Wrap long labels. |
| Inputs | TextBox and ComboBox with Header above, 4 radius, minimum 32 high, 6 header gap. Multiline field minimum 108. Let the native focused underline and selection respond to the system accent. |
| Actions | Default secondary button, AccentButtonStyle for review and confirm. Use a lightly tinted footer with top separator. Wrap to full-width actions at small sizes. |
| Diagnostics | Unchecked CheckBox, two-line context summary, camera icon button and review dialog. |
| Lists | Single-select ListView with selected background and accent indicator. Keep status text readable without color. Use HyperlinkButton for navigation and InfoBar for transient results. |
| Dialogs | Host dialog service, 448 preferred width, 24 padding, 20 semibold title, separated lower action band and equal-width buttons. Restore focus on close. WIP uses the existing IDialogService wrapper. |

The XAML examples in the kit are fragments. Set DataContext through the repository convention and use its title bar, shell and dialog infrastructure. Adapt the sample route tags and commands. Never hardcode mock values into the shipped app.

## Screen-by-screen bindings

1. **Report a problem**. Capture origin before navigation. Bind Title (140), Detail, Category, Frequency and Impact. Map the four impact labels in preview order to Workaround, Blocked, Slow and Visual. Accept expected result as an optional expansion. Rail binds origin app, page, version, optional diagnostic consent, window preview and related approved reports. Start optional data unchecked in production. Save draft persists only for the signed-in employee. Review shows every field and attachment before send.
2. **Suggest an improvement**. Reuse form with Kind=Suggestion, Impact=null. Replace impact with Benefit and allow additional benefits. Include current process, requested change and expected outcome in Detail. Preserve input when viewing related results. Return restores selection. Search approved summaries only, debounce typing, cancel stale requests and show results without blocking submission.
3. **My submissions**. Bind an accessible single-selection ListView to Mine. Template puts reference, kind and state above the title and localized update time below. SelectedTicket drives the rail, timeline and reply box. Compact layout navigates to detail and restores scroll on Back. Distinguish a pending local draft from a confirmed FB number. Empty state offers New feedback.
4. **Community**. Use the approved projection only. Show counts as distinct authenticated actors. Bugs use I’m affected too and suggestions use Upvote. Bind SupportCommand to selected ID. Disable during save, then refresh the count. Allow following independently. Handle withdrawn items by clearing the selection. Never show private descriptions, reporter names or attachments.
5. **Administration**. Application and state filters sit above an inbox. Apply role scope on the server before filtering. Keep selection by app plus ID. Show impact, current revision, new state and required employee reply. Put internal notes in a separately labeled private editor. On -4 reload, keep the draft reply and request a fresh review. Expanders can hold diagnostics, assignment, merge, moderation and export. A dedicated summary view uses winui3_totals behind an authorized procedure.
6. **Error dialog**. Show a short action-specific message, what was saved, an error reference and a report action. Add Retry only for safe operations. Close before opening the feedback form. Attach the reference, original route and a sanitized context snapshot. Never recurse on feedback errors. After a crash offer recovery once on next launch.

## Verification handoff

Capture the reference and native app at 1280×960, 1024×768 and the smallest supported window. Repeat light, dark, high contrast and 100/125/150/200% scaling. Compare card edges, wrapping, order, focus and button reachability. Verify keyboard-only navigation, Narrator labels, 140-character titles, long localized labels, empty, loading, denied, offline, retry and conflict states. Save paired evidence and explain deviations. Use synthetic data throughout.

## One card per record

Use the FeedbackCard.xaml.txt template in the kit as the starting point for Community, My submissions and Administration. Replace the enclosing list panel with a transparent list surface. Keep section headings and filters outside the repeated template. Each record owns a separate rounded Border, including its status, description and any action. Leave visible canvas between cards. Do not add a divider between a description and its button.

| Screen | Card contents | Interaction |
|---|---|---|
| Community | Kind icon, distinct supporter count, status, approved title and public summary | Place “I’m affected too” or “Upvote” inside the relevant card below its description. Bind the command to that ticket. |
| My submissions | Reference, kind, state, title and update time or release | Show an accent border and selection indicator for the active ticket. Show its history and reply editor in the detail area. |
| Administration | Reference, source application, status, title, impact and count | Keep filters in a separate card. Bind the reviewer panel to the selected record only. |

Use 8 corner radius, 1 stroke, 18 horizontal and 16 vertical padding, and a 12 gap between cards. On compact layouts reduce padding to 14 and gap to 10. Allow metadata and status to wrap onto separate lines as needed. Use one spacing mechanism, either item margin or layout spacing. Stretch the item content and suppress duplicate container padding. Keep the selected border at the same thickness as unselected cards. The preview shows the first record selected on the two private lists.

Scope the accessible action name to the title, for example “Upvote Keep the last work center”. Use an accessible text equivalent for the kind icon. Verify long titles, text scaling, high contrast and keyboard focus. Confirm that activating a button affects only its own item, even after sorting or filtering.
