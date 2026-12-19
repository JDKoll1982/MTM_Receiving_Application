# Infor VISUAL cache fallback architecture map

## Repository revisions

| Repository | Branch | Commit SHA | Working tree | Evidence |
|---|---|---|---|---|
| MTM_Waitlist | | | | |
| MTM_Receiving_Application | `024-database-full-snapshot-clone` | | | |
| MTM_WIP | | | | |

## Integration boundary decision

- Selected boundary: direct `mtm_mock` procedure reads / HTTP query surface / extracted shared library / other
- Reason:
- Rejected alternatives:
- Project and package dependency evidence:
- User approval:

## Service and module topology

| Concern | Waitlist path + symbol | WIP path + symbol | Receiving path + symbol | Verified behavior / gap |
|---|---|---|---|---|
| Service host | | | | |
| Refresh scheduler | | | | |
| Source query executor | | | | |
| Reachability detector | | | | |
| Mirror writer | | | | |
| Mock client | | | | |
| Module status UI | | | | |
| Infor abstraction | | | | |
| Receiving caller | | | | |
| Cache get procedure | | | | |
| Configuration/connection | | | | |

## Receiving operation coverage

| Operation | Receiving caller | Live DAO/query | Shape key | Cache get procedure | Freshness policy | Tests | Evidence |
|---|---|---|---|---|---|---|---|
| | | | | | | | |

## Unverified questions / user decisions

| Question | Why it matters | Evidence needed | Decision |
|---|---|---|---|
| | | | |
