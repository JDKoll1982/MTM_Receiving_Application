# Live-first / MySQL mirror fallback contract

This is the behavioral contract verified in Waitlist's current implementation. Apply it to Receiving through a suitable adapter or shared library; do not copy application-specific dependencies blindly.

## Three source outcomes

| Live result | Required action |
|---|---|
| `Ok`, with one or more rows | Return live rows exactly. |
| `Ok`, with zero rows | Return the empty live result. It is a valid answer; never replace it with cached rows. |
| `Unreachable` | Read the matching `sp_visual_<shape>_get` mirror procedure. |
| `Failed` for syntax, permission, configuration, missing script, schema, or other non-connectivity reason | Surface the failure. Do not use cache to hide it. |

Cancellation requested by the caller must propagate as cancellation, not be reclassified as unreachability.

## Probe and state contract

- `Unknown`, `Live`, `Cached` are derived from the independent connectivity probe.
- Two consecutive failed probes move state to `Cached`.
- One successful probe returns state to `Live`.
- When state is already `Cached`, read from mirror directly rather than repeating the live connect timeout.
- A read's own failed query does not set the global state to `Cached`.
- The probe loop detects recovery; do not permanently pin the application to the first source chosen at startup.
- Startup priming may establish the initial state but must not load full mirror snapshots or throw into application startup.

## Structural identity

For each shape, live and mirror responses must preserve:
- the same output column names and compatible types;
- the same DTO/row mapping;
- the same meaningful row ordering;
- the same null/empty semantics;
- the same filter and exact-match/substring semantics;
- the same caller-facing `Model_Dao_Result<T>` contract.

Only the status/diagnostic surface should need to know whether the result came from live or cache. Ordinary workflows should not branch on source provenance.

## Refresh contract

- Source read: parameterized, per-request live query.
- Population read: separate set-based query covering the complete cacheable population, generally no user-specific parameters.
- A source unreachable outcome skips refresh and leaves the old mirror intact.
- A query/schema mismatch is a failed refresh, not a reason to replace the old mirror with partial or mis-shaped data.
- Refresh payload column names must match catalog inputs plus output columns.
- Refresh procedure stages the complete payload, validates expected row count, and atomically swaps the live table.
- A refresh cycle has one gate so two writers cannot truncate/load/swap the same stage table concurrently.

## Cache correctness questions

For each Receiving shape, explicitly document:
- canonicalization of input keys;
- cache key uniqueness;
- driver population and total row bound;
- refresh cadence and expected staleness;
- behavior for missing/partial/NULL rows;
- result order and tie-breakers;
- case/collation semantics;
- date and time zone rules;
- numeric precision/rounding;
- retention and history boundaries;
- whether a seed is safe;
- what happens when the cache service, cache DB, or refresh DB connection fails.

Never add a fallback that simply catches every exception and returns an empty list or stale data.
