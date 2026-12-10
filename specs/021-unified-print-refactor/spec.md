# Unified Print Refactor

Printing has one window now, but it still has nine front doors. Each surface builds its own control, its own
set of actions and its own idea of what a print is, and only some of them carry the records the printer
needs. Nothing can be printed from the application as a whole: an operator has to be on the page that owns
the print to reach it.

This change refactors how print is reached and how a job is described. It does not redraw anything. The
receiving label, the mini label, the dunnage labels, the Volvo label, the lot code cards and every table
document keep the exact layout they print today; only the way an operator arrives at a job, chooses what is
in it, and confirms it changes.

The shape is one global print hub. A single reusable, non-modal window is reachable from the shell and from
every page's print button. A page's button opens the hub already scoped to that page's job. The shell opens
it with no job and lists the sources that can supply one. Either way the hub shows the same thing: the
records in scope, the filters that decide what leaves the machine, and the print actions that are possible
for that kind of output.

## Decisions taken

These were settled before the spec was written and are binding on the plan.

- **One entry point.** The hub is global. It is opened from the shell (action-bar command and `Ctrl+P`) and
  from every page's print button. A page's button passes a preset request, so the hub opens on the right
  page with that job's data and filters already filled in.
- **One window.** A single non-modal window, reused, centred on the main window. It is never a dialog over
  the page that asked, and the page that asked is never rearranged.
- **The source builds the request.** A calling surface hands the hub a print request: source key and name,
  print type, label, records, filters and the print actions that are possible. The hub renders it and runs
  it; it never guesses what a source meant.
- **Sources register themselves.** Each module supplies an `IService_PrintSource`, so the global entry can
  list what the application can print without the hub knowing any module.
- **One footer button per print action.** The footer names each possible print after what it prints
  (`Print Labels`, `Print Mini Labels`, `Print Master Label`, `Print Lot Code Cards`, `Print Document`), with
  the page's own job accented. Fallbacks that leave the application come last.
- **The preview is the last step inside the hub.** It is no longer a window of its own: the job is shown,
  then sent, in the same surface that built it.
- **The outcome is reported in the hub only.** A page that asked for a print does not keep a second status
  line about it.

## Non-goals

- No change to any printed layout, template, renderer or page geometry.
- No change to the stored print setup, the printer capability service or the job log.
- No new module boundaries: the hub lives in `Module_Shared`, sources live in their own modules.

## User Scenarios & Testing

### User Story 1 - Print from anywhere (Priority: P1)

An operator in the middle of a shift needs the dunnage label that was queued an hour ago. They are not on the
dunnage page. They press the shell's print command, the hub opens with no job, they pick the source, and the
hub shows the records that source can offer with the filters that source always uses. They confirm and print.

**Why this priority**: this is the whole point of the refactor. Today print is only reachable from the page
that owns it.

**Independent Test**: from any page, open the hub from the shell command and from `Ctrl+P`, pick each
registered source in turn, and confirm each shows its own records and filters.

**Acceptance Scenarios**:

1. **Given** the operator is on any page, **When** they press the shell print command, **Then** the hub opens
   with the source list and nothing selected.
2. **Given** the source list is open, **When** the operator picks a source, **Then** the hub shows that
   source's records, filters and print actions, on the page that source prints as.
3. **Given** a source cannot offer anything right now, **When** the operator picks it, **Then** the hub says
   why in the source's own words and sends nothing.

---

### User Story 2 - Finish a workflow and print what was just saved (Priority: P1)

An operator finishes a receipt, a dunnage order or a Volvo shipment. The page's print button opens the hub
already scoped to that job: the records are the ones just saved, the filters are filled in from them, and the
footer names every print that job allows, including the mini label and any lot code cards.

**Why this priority**: this is how print is used every day. It must stay one press from the finish page.

**Independent Test**: complete each workflow (including its manual modes), press the page's print button, and
confirm the hub opens on the right page with the saved records already in scope and every possible print
offered.

**Acceptance Scenarios**:

1. **Given** a receipt was just saved, **When** the operator presses Print, **Then** the hub opens on the
   labels page with those loads in scope and the footer offering labels, mini labels, the master label and
   cards when the part needs them.
2. **Given** a receipt was entered through a manual mode, **When** the operator presses Print, **Then** the
   same scope and the same footer are offered as for the guided mode.
3. **Given** a dunnage order or a Volvo shipment was just completed, **When** the operator presses Print,
   **Then** the hub opens on that module's page with that order's or shipment's records in scope.

---

### User Story 3 - Choose what is in the job (Priority: P2)

Before anything is sent, the operator sees which records are in scope and can narrow them: the record picker,
a date range, the printer, the copies, mini or normal, and the label or format. The summary above the
filters states what the current choices add up to.

**Acceptance Scenarios**:

1. **Given** the hub is open on a print that has records, **When** the operator clears a record, **Then** the
   summary and the enabled print actions follow the new scope.
2. **Given** a date range filter is present, **When** the operator changes it, **Then** the record list is
   re-read from the source rather than filtered in the hub.
3. **Given** the operator changes copies or mini or normal, **When** the job is sent, **Then** the job that
   leaves the machine is the one the filters describe.

---

### User Story 4 - Confirm before paper is spent (Priority: P1)

Pressing a print action shows the job — the pages, the printer, the setup — in the hub. The operator confirms;
the job is sent; the hub states the outcome. Closing the confirmation sends nothing.

**Acceptance Scenarios**:

1. **Given** a print action is pressed, **When** the confirmation is shown, **Then** nothing has been sent.
2. **Given** the confirmation is shown, **When** the operator confirms, **Then** the job is sent once and the
   hub states the printer and the count.
3. **Given** the confirmation is shown, **When** the operator closes it, **Then** nothing is sent and the hub
   returns to the job.

## Functional Requirements

- **FR-001**: A single print hub MUST be reachable from the shell (command and `Ctrl+P`) and MUST open with no
  job when reached that way.
- **FR-002**: The hub MUST be one reusable, non-modal window, centred on the main window.
- **FR-003**: Each module that prints MUST register an `IService_PrintSource`; the hub MUST list registered
  sources and MUST NOT know any module by name.
- **FR-004**: A calling surface MUST build a `Model_PrintHubRequest` describing its job; the hub MUST render
  and run that request without inventing data.
- **FR-005**: A preset request MUST select its page, scope and filters before the window is shown.
- **FR-006**: The footer MUST offer one button per print action, named after what it prints, with the page's
  own action accented and the fallbacks last.
- **FR-007**: A print page MUST be able to carry a record picker, a date range, a printer, copies, a mini or
  normal choice, a label or format choice, and a read-only summary of the pre-filled job.
- **FR-008**: The confirmation step MUST show the job inside the hub and MUST send nothing until confirmed.
- **FR-009**: The outcome MUST be stated in the hub only; the calling page MUST NOT keep a second status line.
- **FR-010**: Every workflow MUST pass the print service every field the printed output reads, and MUST write
  the rows that output names to its own database.
- **FR-011**: The manual modes of Receiving, Dunnage and Volvo MUST build the same request as their guided
  modes, from what the operator entered.

## Success Criteria

- **SC-001**: An operator can print any registered output from any page without navigating to the module that
  owns it.
- **SC-002**: A finished workflow is one press from its print, with the job already in scope.
- **SC-003**: No page's print action opens a window other than the hub.
- **SC-004**: Every printed layout is byte-for-byte the page it is today.
- **SC-005**: For every workflow, the fields the output reads are all supplied, and the rows it names are
  present in that module's database.

## Key Entities

- **Print source**: the thing that can supply a job (a module and the scope inside it), registered once.
- **Print request**: source key and name, print type, label, records, filters, and the actions available.
- **Print filters**: record selection, date range, printer, copies, mini or normal, label or format.
- **Print action**: one way to print the job, named by what it prints.
- **Job confirmation**: the step inside the hub that shows the pages before they are sent.

## Assumptions

- The print setup store, the printer capability service and the job log stay as they are.
- The existing printed layouts, templates and renderers are correct and out of scope.
- `Module_Reprint` saving the part description incompletely is a defect this spec must find and fix, not a
  behaviour to preserve.
