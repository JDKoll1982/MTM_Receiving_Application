# [Workflow name]

## Identity

- Workflow ID:
- Module:
- Purpose:
- Priority:
- Implementation status:
- Source-trace status:
- Automation status:
- Execution status:
- Applicable roles:

## User goal

Describe the task in the user's language.

## Preconditions

- App state:
- Required settings:
- Permissions:
- Required records / test-value references:
- External or hardware dependencies:

## Navigation

Exact navigation path from application startup or the module entry point.

## Steps

| # | UI element / control | Action | Exact test value or reference | Expected UI state | Verification | Screenshot |
|---|---|---|---|---|---|---|

## Business and database effects

- Read operations:
- MySQL stored procedures:
- Expected inserts/updates/deletes in the test database:
- Infor Visual reads (read-only):
- File or print outputs:

## Validation and error paths

Document only source-traced and/or execution-verified behavior. Distinguish expected validation from unexpected faults.

## Expected completion

- UI result:
- Database result:
- Generated output:

## Screenshot plan

| Filename | Step | Verified visible state | What it teaches |
|---|---|---|---|

## Automation instructions

Exact WinApp MCP control identification, action, wait condition, assertion, error detection, and recovery steps. Use actual installed tool names and schemas.

## Cleanup and reset

State which records are synthetic, which can be reused, and the suite baseline restore boundary. Never delete production-derived records outside the test database.

## Source references

List exact source files, classes, methods, XAML controls, services, DAOs, stored procedures, and read-only ERP queries.

## Execution record

- Date/run ID:
- Result:
- Screenshots captured:
- Generated print PDFs:
- How-To PDF:
- Failures / blockers:
