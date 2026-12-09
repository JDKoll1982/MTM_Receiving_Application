# Infor Visual Receiver Integration Tests

Last Updated: 2026-12-09

These checks read the live Infor Visual (`MTMFG`) database on the `VISUAL` server through
`Dao_InforVisualReceiver`. They are **read only**: the harness forces
`ApplicationIntent=ReadOnly` onto whatever connection string it is given, and every query it issues is a
`SELECT`. Nothing in this folder writes to Infor Visual.

## Running

`InforVisualReceiverTestConnection` looks for `MTM_INFORVISUAL_TEST_CONNECTION`. Without it every test
in this folder skips with the reason, so a machine with no access to the ERP still runs the rest of the
suite.

```powershell
# The account and password are the ones the application itself uses; see
# appsettings.json -> ConnectionStrings:InforVisual for the current values.
$env:MTM_INFORVISUAL_TEST_CONNECTION='Server=VISUAL;Database=MTMFG;User Id=<user>;Password=<password>;TrustServerCertificate=True;ApplicationIntent=ReadOnly;'
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj `
  --filter "FullyQualifiedName~Integration.InforVisual"
```

- The server is `VISUAL`, not the MySQL host: MySQL and Infor Visual are separate machines here.
- SQL Server compares passwords case-sensitively, so `SHOP` works where `shop` returns
  "Login failed for user 'SHOP2'". Copy the value from `appsettings.json` rather than retyping it in
  lower case, and note that a rejected login means the account or password moved on — not that the
  server is unreachable.
- A configured connection that cannot be used **fails** rather than skips, because a configured check
  that silently passes proves nothing. Unset the variable to skip instead.
- The MySQL-side integration tests are configured separately, with
  `MTM_TEST_MYSQL_CONNECTION_STRING`; see `../Database/StoredProcedureCoverage/README.md`.

## Notes For Whoever Runs This Next

- The read window is the newest `1000` receivers, which is the same window the receiver list itself
  reads, so the checks inspect the rows an operator would see.
- A part or receiver that exists in one environment and not another makes a quantity cross-check
  meaningless; the checks read both sides from the same connection for that reason.
