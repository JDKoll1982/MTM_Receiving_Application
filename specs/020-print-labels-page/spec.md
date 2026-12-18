# Print Labels Directory Page

## User Scenarios & Testing

### User Story 1 - Find and open any label or document from one directory page (Priority: P1)

An operator opens the main navigation item **Print Labels** and sees eight collapsible category panels, all collapsed at start. Expanding a panel shows one button per label or printable document. Pressing a button opens the right page, window, dialog, or print preview without hunting through the navigation pane.

**Why this priority**: The single entry point is the point of the feature; every other story depends on it.

**Independent Test**: Open the Print Labels page and verify the eight panels and their items exist, that every panel starts collapsed, and that pressing each enabled item reaches its destination.

**Acceptance Scenarios**:

1. **Given** the user is on the main window, **When** they read the navigation pane, **Then** the button reads `Print Labels` and opens the directory page.
2. **Given** the Print Labels page has loaded, **When** the user views it, **Then** eight panels are listed (Receiving Labels, Non-Inventoried Labels, Volvo Labels, Location Labels, Saved & Reprint, Reporting, Analysis, Utilities), all collapsed, with no Lookup panel.
3. **Given** a panel is expanded, **When** the user presses an item button, **Then** the matching page, dialog, window, or print preview opens as specified in the panel catalog.

### User Story 2 - Print label families and saved labels with the existing gates honored (Priority: P1)

Buttons that depend on a signed-in operator or on queued label data are enabled or disabled exactly as the existing workflow pages gate them, with a tooltip explaining why a disabled button cannot be used.

**Why this priority**: Opening a master label or saved-label window without an operator or queue rows fails inside the existing windows; gating at the directory prevents dead ends.

**Independent Test**: Load the page with no signed-in user and empty queues, then with a signed-in user and queued rows, and verify the disabled state and tooltips.

**Acceptance Scenarios**:

1. **Given** nobody is signed in, **When** the page finishes loading, **Then** Master Receiving Label, Master Non-Inventoried Label, Master Volvo Label, Mini Part Labels, and Volvo Label are disabled with a tooltip explaining that a signed-in operator is required.
2. **Given** the receiving queue has no row that needs a lot code card, **When** the page finishes loading, **Then** Lot Code Cards is disabled with a tooltip; when at least one saved receiving row carries a heat/lot and shape code for an enabled lot-marking part, **Then** it is enabled.
3. **Given** the receiving active label queue is empty, **When** the page finishes loading, **Then** Print Saved Labels (Receiving) is disabled with a tooltip; the same holds for Print Saved Labels (Non-Inventoried) against the dunnage queue.
4. **Given** a queue or lot-marking read fails, **When** gates are evaluated, **Then** the page still loads and the affected button shows a disabled state that names the problem without crashing.

### User Story 3 - Open location label pages inside the directory (Priority: P2)

The Rack Label, Home Location Label, and Die Location Label buttons show the location label pages inside the Print Labels page, with a header back action returning to the panels.

**Why this priority**: The location labels were the original hub content and must keep working inside the redesigned page.

**Independent Test**: Open each location item, verify the hosted page is shown, the correct tab is selected for Home/Die, and Back returns to the panels.

**Acceptance Scenarios**:

1. **Given** the Print Labels page, **When** the user presses Rack Label, **Then** the Rack Label page is hosted inside the page with a back tooltip `Back to Print Labels`.
2. **Given** the Print Labels page, **When** the user presses Home Location Label, **Then** the Home Location page is hosted with the Home Location tab selected; pressing Die Location Label hosts the same page with the Die Location tab selected.

### User Story 4 - Print Reporting documents from a simple modal (Priority: P1)

The End of Day Report button opens a modal where the operator picks a Start/End date range and area checkboxes (Receiving, Non-Inventoried Labels, Volvo). Pressing Print builds the report using the saved Reporting preview settings (row display mode and per-module column/sort preferences) and opens the shared print preview window with no Save PDF action.

**Why this priority**: Reporting is a daily task that previously required navigating into the Reporting module and manipulating preview controls.

**Independent Test**: Open the modal, see validation block an empty area selection or backwards date range, then print a valid selection and verify the preview opens with the reporting document.

**Acceptance Scenarios**:

1. **Given** the modal is open with no area ticked or with Start after End, **When** the user attempts to print, **Then** printing is refused and the modal explains what to fix.
2. **Given** a valid date range and at least one area, **When** the user presses Print, **Then** the report is built with the saved row display mode and per-module column/sort preferences applied and the shared print preview opens.

### User Story 5 - Print Analysis documents from simple modals (Priority: P1)

Four Analysis buttons open modal dialogs exposing the same filters as the full tools. Pressing Print runs the existing query and opens the shared print preview of the same document the tool prints.

**Why this priority**: Operators need to print these documents without leaving the directory page.

**Independent Test**: For each of the four modals, enter valid inputs, press Print, and verify the existing document builder is used and the preview opens.

**Acceptance Scenarios**:

1. **Given** the Delivery Schedule modal, **When** the user fills the date range, searches, scopes, near-filled and state toggles and presses Print, **Then** the schedule search runs and the schedule document opens in the shared preview.
2. **Given** the Receiving Analytics modal, **When** the user picks dates, history/incoming mode, day/week/month period, and category scopes and presses Print, **Then** analytics load and the report document with its rendered chart opens in the shared preview.
3. **Given** the Stock & Supply Report modal, **When** the user picks a search mode, enters the search input(s), picks the highlight window and presses Print, **Then** the board cards load and the part dossier document opens in the shared preview.
4. **Given** the Stock & Supply Transaction Sheet modal, **When** the user enters a location range and receipt dates and presses Print, **Then** the board cards load for the range and the transaction sheet document opens in the shared preview.

### User Story 6 - Print Utility documents from simple modals (Priority: P2)

The Heat / Lot Management Report and Non-Inventoried Book buttons open modals exposing the tool's print inputs. Pressing Print loads the data and opens the shared print preview.

**Why this priority**: Same printing convenience for the utility documents.

**Independent Test**: Open each modal, enter valid inputs, press Print, and verify the document opens in the shared preview.

**Acceptance Scenarios**:

1. **Given** the Heat / Lot Management Report modal, **When** all inputs are blank and Print is pressed, **Then** the ledger is loaded for all enabled lots using the saved column/sort preferences and the lot marking report opens in the shared preview.
2. **Given** the Non-Inventoried Book modal, **When** the user sets the cover title, inclusion options, type filter, search text and ticks one or more parts and presses Print, **Then** the book is built and opens in the shared preview.

### Edge Cases

- Service or factory unavailable when a button is pressed: show a status message and do nothing else.
- Queue or lot-marking read failure while evaluating gates: page loads, affected button disabled with a reason.
- Unreadable lot-marking enabled list: treated the same as the Receiving workflow (all rows with a lot and shape code count as needing cards).
- Modal date range backwards or missing required inputs: Print stays disabled or refuses with a clear message.
- Empty search results in a document modal: status message instead of opening a blank preview.
- Navigating to a top-level page must still run the main window's scanner allow-list and leave-confirmation path.
- Location range with no locations or a part not found: clear status without an exception.

## Requirements

### Functional Requirements

- **FR-001**: The main navigation button text, Print Labels page title, header back tooltip, search catalog label/aliases, and Module_LabelPrinting docs MUST say `Print Labels`; the route tag `OtherLabelsPage` and existing internal class names are kept.
- **FR-002**: The Print Labels page MUST show eight collapsed Expander panels (Receiving Labels, Non-Inventoried Labels, Volvo Labels, Location Labels, Saved & Reprint, Reporting, Analysis, Utilities), each holding one button per label or document.
- **FR-003**: Receiving Labels items MUST open: Receiving Label and Mini Receiving Label -> Receiving workflow route; Master Receiving Label -> shared Master Label dialog initialized for Receiving (operator's receiving rows, history/suggestions loaders, welded coil loader, receiving label path, redirect to receiving label path settings when requested); Lot Code Cards -> lot code cards window for saved receiving rows carrying a lot marking; Blank Labels -> blank label dialog, printing confirmed type/count through the existing preview path.
- **FR-004**: Non-Inventoried Labels items MUST open: Non-Inventoried Label and Mini Non-Inventoried Label -> Non-Inventoried workflow route; Master Non-Inventoried Label -> shared Master Label dialog initialized for Dunnage (operator's dunnage rows, history/suggestions loaders, dunnage label path, redirect to dunnage label path settings); Mini Part Labels -> Mini Part Labels window.
- **FR-005**: Volvo Labels items MUST open: Volvo Label -> Volvo shipment entry route; Master Volvo Label -> shared Master Label dialog initialized for Volvo (operator's queued rows via MediatR queries, Volvo history/suggestion loaders, Volvo label path, redirect to Volvo label path settings).
- **FR-006**: Location Labels items MUST host Rack Label, Home Location Label (Home Location tab selected), and Die Location Label (Die Location tab selected) inside the Print Labels page with back navigation to the panels and back tooltip `Back to Print Labels`.
- **FR-007**: Saved & Reprint items MUST open: Print Saved Labels (Receiving) -> saved labels window configured for Receiving with normal + mini labels and lot code cards; Print Saved Labels (Non-Inventoried) -> saved labels window configured for Dunnage; Reprint Labels -> Reprint route.
- **FR-008**: The Reporting panel MUST open an End of Day Report modal with Start/End date range and Receiving, Non-Inventoried Labels, and Volvo area checkboxes; Print builds the report using saved Reporting preview settings (row display mode, per-module columns and sort) and opens the shared print preview.
- **FR-009**: The Analysis panel MUST open four modals with the specified filter sets for Delivery Schedule, Receiving Analytics, Stock & Supply Report (Part Dossier), and Stock & Supply Transaction Sheet; Print runs the matching tool query and opens the shared print preview of the same document the tool produces.
- **FR-010**: The Utilities panel MUST open two modals for Heat / Lot Management Report and Non-Inventoried Book; Print loads data using saved column/sort preferences where applicable and opens the shared print preview.
- **FR-011**: No Lookup panel; Outside Service History and PO Line Spec Search MUST NOT appear.
- **FR-012**: Every document modal MUST open the shared print preview via `IService_SharedPrintPreviewLauncher.ShowAsync` with `PrintTypeCatalog.NormalPrintPaperKey` and the main-window owner handle; no Save PDF.
- **FR-013**: Master Receiving, Master Non-Inventoried, Master Volvo, Mini Part Labels, and Volvo Label MUST be disabled when no operator is signed in (`IService_UserSessionManager.CurrentSession?.User?.EmployeeNumber` is null or <= 0).
- **FR-014**: Lot Code Cards MUST be disabled when no saved receiving label row needs a lot code card, using the same rule as the Receiving workflow (non-empty heat/lot and shape code and part in the enabled lot-marking list; an unreadable list is handled as the workflow handles it). Gate refreshes on page load.
- **FR-015**: Print Saved Labels (Receiving) MUST be disabled when the receiving active label queue has no rows; Print Saved Labels (Non-Inventoried) MUST be disabled when the dunnage active label queue has no rows.
- **FR-016**: Every other item MUST be always enabled unless a required service or factory is unavailable.
- **FR-017**: A disabled item MUST show a tooltip stating why it is disabled.
- **FR-018**: Gate evaluation MUST run asynchronously on page load and MUST NOT crash on service failures.
- **FR-019**: Top-level navigation (Receiving, Non-Inventoried, Volvo, Reprint) MUST go through the main window's route navigation (a safe service method), preserving nav selection, header, scanner allow-list, and leave confirmation.
- **FR-020**: Master Label and Saved Labels windows/dialogs MUST be opened fresh per use.
- **FR-021**: The feature MUST follow repository conventions (MVVM, x:Bind, partial observable properties, naming, spacing, type ramp, theme resources, no async void in view models).
- **FR-022**: Focused unit tests MUST cover the panel catalog, the gating logic, and the new document modal input validation.
- **FR-023**: Module_LabelPrinting documentation MUST be updated for the new name and feature.

### Key Entities

- **Print Labels panel catalog** *(new)*: eight categories, each with an id, title, and ordered items (key, title, optional description). Stable item keys identify each action.
- **Gate state** *(new)*: signed-in boolean, receiving queue availability, dunnage queue availability, lot code card availability, and service availability, evaluated asynchronously.
- **Document modal input models** *(new)*: one per document modal capturing exactly the filters listed in FR-008 through FR-010, with validation.

### Success Criteria

- **SC-001**: All eight panels and their specified items are present and reachable from the Print Labels page; zero items from the excluded panels appear.
- **SC-002**: Disabled-state rules match the existing workflow pages in all four gating cases, verified by unit tests.
- **SC-003**: Every document modal opens the shared print preview with the normal print paper type and the main window owner handle, verified by tests.
- **SC-004**: `dotnet build MTM_Receiving_Application.slnx`, the test project build, and the test suite pass.

### Non-goals

- No changes to label templates, stored procedures, database schema, or Infor Visual queries.
- No Save PDF action in any new modal.
- No Lookup panel, Outside Service History, or PO Line Spec Search entries.
- No rework of the underlying Reporting or ShipRec Tools pages; they keep their existing controls.

### Change-level rules

- All new feature code lives in Module_LabelPrinting; only DI registration in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, MainWindow nav/search text, and existing shared route navigation service are touched outside it.
- No new NuGet packages.
- Do not commit unless the pipeline's own hooks do.

### Verification plan

1. Build the solution and test project.
2. Run the unit tests; confirm the new catalog, gate, and modal validation tests pass and ConventionGuardTests stay green.
3. Manual check: open Print Labels, expand panels, open a hosted location page and return; open each modal and verify validation; confirm disabled tooltips with no session.

### Assumptions

- The Reporting print preview uses the user's saved Reporting preview settings applied to the report sections/rows; no new preview controls are added to the End of Day modal.
- Stock & Supply documents use the existing document builders and the shared print preview launcher as specified in FR-012.
- Route tags and internal class names (`View_LabelPrinting_OtherLabels`, `ViewModel_LabelPrinting_OtherLabels`) stay unchanged.

### Verbatim Constraints

- Navigation label and hub title: `Print Labels`
- Header back tooltip: `Back to Print Labels`
- Route tag kept: `OtherLabelsPage`
- Routes: `ReceivingWorkflowView`, `DunnageLabelPage`, `VolvoShipmentEntry`, `ReprintLabelsPage`
- Panel titles: `Receiving Labels`, `Non-Inventoried Labels`, `Volvo Labels`, `Location Labels`, `Saved & Reprint`, `Reporting`, `Analysis`, `Utilities`
- Item titles: `Receiving Label`, `Mini Receiving Label`, `Master Receiving Label`, `Lot Code Cards`, `Blank Labels`, `Non-Inventoried Label`, `Mini Non-Inventoried Label`, `Master Non-Inventoried Label`, `Mini Part Labels`, `Volvo Label`, `Master Volvo Label`, `Rack Label`, `Home Location Label`, `Die Location Label`, `Print Saved Labels (Receiving)`, `Print Saved Labels (Non-Inventoried)`, `Reprint Labels`, `End of Day Report`, `Delivery Schedule`, `Receiving Analytics`, `Stock & Supply Report (Part Dossier)`, `Stock & Supply Transaction Sheet`, `Heat / Lot Management Report`, `Non-Inventoried Book`
- Print type key: `PrintTypeCatalog.NormalPrintPaperKey`
