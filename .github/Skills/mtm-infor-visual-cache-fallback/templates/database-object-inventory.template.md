# Database object inventory

| Repository/schema | Object name | Type | Definition path | Parameters / columns | Dependencies | Callers | Version constraints | Action |
|---|---|---|---|---|---|---|---|---|
| | | table / procedure / view / function / trigger | | | | | | keep / reuse / adapt / add / retire |

## Deployment dependency order

1. Dedicated database bootstrap (only if approved).
2. Live result/stage table pairs.
3. Get and refresh procedures.
4. Metadata/freshness changes.
5. Optional, reviewed baseline seeds.
6. Regenerate aggregate SQL files.
7. Validate schema/object completeness on a disposable MySQL instance.

## Compatibility checks

- [ ] `mtm_mock` remains separate from `mtm_receiving_application` and `_test`
- [ ] MySQL server and client/provider versions verified
- [ ] `CREATE`/`DROP`/`ALTER` rollback reviewed
- [ ] `DELIMITER` and JSON procedure behavior verified
- [ ] Source/population/get result columns match
- [ ] Collation and case behavior match SQL Server caller semantics
- [ ] Date/time zone and numeric precision verified
- [ ] Indexes match real lookup predicates
- [ ] Freshness branch exists exactly once per shape
- [ ] Generated master lists are current
- [ ] Disposable database deployment and integration tests pass
