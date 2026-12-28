<!--
[DOC-META-START]
- File Name: Decisions.md
- Description: Dated record of decisions taken in Module_Shared that a later reader would otherwise relitigate.
- Last Updated: 2026-12-28
- Quick TOC:
  - Line 13-37: ## 2026-12-10 - The print control opens a window, not a flyout
  - Line 39-61: ## 2026-12-01 - Part-number padding rules have one parser, not three
[DOC-META-END]
-->

# Decisions

## 2026-12-28 - A print setup is a printer and one driver Favorite Setting

**Decision**: The application stores and offers only a printer and one of that printer's Favorite
Settings. The driver's own favorite record supplies orientation, tray, media type and duplex when a
job is built; favorite names are read from the driver store, never hardcoded.

**Why**: parsing tray names, media types and driver blocks produced settings that did not match what
the printer actually used, and users already configure the combinations they need as driver favorites.

**Why not by favorite name**: names vary between machines and users, so the list comes from the
selected printer and the stored choice is validated against that list, falling back to `Default Setting`.

**Orientation source**: an explicit `Portrait` or `Landscape` line in the favorite's driver comment
wins over the record's `nOrientation` field when they disagree. The comment matches the driver's own
summary and preferences UI, while some KONICA records (such as `Tray1 Plain`) carry a stale or
different `nOrientation` value.

**Recorded by**: the 2026-12-28 change-log entry, `Helper_PrinterFavoriteSettings` and
`Helper_PrinterDevMode`.

## 2026-12-23 - Rich tooltips stay on the native ToolTip host

**Decision**: Extend the existing `TooltipBehavior`, `Service_SharedTooltip` and
`Module_Core/Themes/Tooltip.xaml` stack to render rich cards, keeping
`Microsoft.UI.Xaml.Controls.ToolTip` as the host.

**Why**: the native host already provides hover, focus, touch, dismissal and placement behavior, so
the application gains the approved card without a second popup manager or custom timing. The
existing help-service keys, fallback order, developer outline and dynamic value echoes remain intact.

**Why metadata is opt-in**: a help record only switches to the rich layout when it has a title or
footer. Legacy records and bound value echoes therefore stay compact instead of showing an invented
heading or icon.

**Rejected**: a standalone tooltip framework or custom `Popup`; a fixed pointer arrow (native
placement moves the card, so an unverified arrow would point at the wrong place); and putting paths
or developer metadata into the operator-facing card.

**Recorded by**: the 2026-12-23 change-log entry and `Documentation/How-To-Guides/Custom-Tooltips.md`.

## 2026-12-10 - The print control opens a window, not a flyout

**Decision**: `Control_Shared_PrintControl` is a button, and everything a job needs — the page it
prints from, the setup it will use, and the result it produced — lives in `View_Shared_PrintWindow`.

**Why**: a flyout borrows the page it belongs to. Its own size, its placement, and the result strip
it opened all moved the controls around it, so a print changed the page the operator was working in.
A window cannot change the surface that asked for it.

**Why a shell with one page per scenario**: a receipt, a mini-label run, a board, a card run and the
setup itself do not offer the same controls. One generic page with swapped strings would grow every
control every scenario might want, and each scenario's wording would be a special case inside it.
`Enum_PrintWindowPage` names the pages, `ViewModel_Shared_PrintWindowPage` holds what they share, and
each scenario's page owns its own words, count and single-page replacement.

**Why the actions and the result share a strip**: `Print` and `Preview` are the same on every page and
sit in the window's footer, so they never move. What a surface adds (`Print Mini Label`, the LABELVIEW
path) and what a job produced stay in the page, in the surface's own order, with the fallbacks that
leave the application demoted below them.

**Rejected**: a modal dialog, which blocks the page it covers and cannot be read beside the job; a
menu-only flyout, which is the defect being corrected; and keeping the result strip on the host page,
which is what moved the page.

**Recorded by**: the 2026-12-10 change-log entry.

## 2026-12-01 - Part-number padding rules have one parser, not three

**Decision**: `Model_SharedLookupPrefixPaddingRule.ParseMany` is the only reader of the stored
padding-rule JSON. The three view-level copies are gone.

**Why**: the rule was implemented three times in three modules with three different contracts —
`JsonSerializer.Deserialize` in Receiving's edit mode, `JsonDocument` walking with case-insensitive
property lookups in Receiving's PO entry, and a second `JsonSerializer` call in Scanner. A change to
how padding rules are read had to be made three times and could silently miss one.

**Why the shared model is the right home**: Scanner must not reference Receiving, and Receiving must
not reference Scanner, so neither module's view model can own the parser. `Module_Shared` is the only
place both already depend on.

**Behaviour**: unchanged for matching. `AppliesTo` compares with `OrdinalIgnoreCase`, so the parser
normalising the stored prefix to upper case cannot change which values match. The parser is a
superset of all three previous readers: it accepts a number written as a number or as a string, and
matches property names in any case.

**Rejected**: merging the two Receiving call sites into a Receiving view model, which Scanner could
not reach; and leaving three copies with a comment, which is the defect.

**Recorded by**: spec `012-convention-codebehind-thinning`.
