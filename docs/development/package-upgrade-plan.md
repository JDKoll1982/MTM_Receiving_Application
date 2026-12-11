# Package Upgrade Plan

Last Updated: 2026-12-10

A supervised plan for the five dependency moves that `dotnet list package --outdated` reports. Research
was verified against official release notes, NuGet pages and Microsoft Learn on 2026-12-10. Nothing in
this document has been applied except where it says so.

## Risk summary

| Package | Installed | Target | Risk | Blocking question |
| --- | --- | --- | --- | --- |
| `Roslynator.Analyzers` | 4.15.0 | 5.0.1 | Low | none |
| `MySql.Data` | 9.7.0 | 26.10.0 | Low | none |
| `MediatR` | 14.1.0 | 15.0.0 | Low technical, medium legal | licensing confirmation |
| `Microsoft.Data.SqlClient` | 7.1.2 | 8.0.0 | Medium | connection behaviour must be tested |
| `CommunityToolkit.WinUI.UI.Controls` | 7.1.2 | split packages | Highest | DataGrid has no 8.x replacement |

## Restore is not broken

`dotnet list package --outdated` reports `CommunityToolkit.WinUI.UI.Controls 7.1.2` as "Not found at the
sources", which reads like a broken restore. It is not: the package is **deprecated and unlisted**, not
removed. A restore into an empty package folder succeeded on 2026-12-10 (12.8 s, exit 0), so exact
version resolution still works and CI can restore the current tree. The entry is a maintenance warning,
not an outage.

## 1. Roslynator.Analyzers 4.15.0 → 5.0.1 — Low

- v5.0.0 moved to a Roslyn 5.0 analyzer flavour (already satisfied: the app compiles with the .NET 10
  SDK), removed the VSIX-bundled analyzers, and deleted obsolete rule implementations.
- Removed rule IDs include RCS0014, RCS0022, RCS0038, RCS0043, RCS0047, RCS1008-RCS1012, RCS1035,
  RCS1036, RCS1038, RCS1040, RCS1041, RCS1063-RCS1066, RCS1072, RCS1091, RCS1100, RCS1101, RCS1106,
  RCS1176, RCS1177 and RCS1237, each with a successor.
- **None of those IDs appear in this repository's `.editorconfig`**, no legacy `roslynator.*` keys are
  used, and all 22 rules promoted to `error` survive v5.
- Steps: bump the version, `dotnet build`, triage any newly reported diagnostics. No config edit is
  expected.
- Source: <https://github.com/dotnet/roslynator/releases/tag/v5.0.0>

## 2. MySql.Data 9.7.0 → 26.10.0 — Low

- The version line was renumbered to follow the MySQL Server numbering (9.7.0 → 26.7.0 → 26.10.0). The
  `CHANGES` file is explicit about the alignment; the year-based rationale for the server numbering
  itself is unverified.
- No ADO.NET change: `MySql.Data.MySqlClient`, `MySqlCommand`, `MySqlParameter` and
  `CommandType.StoredProcedure` are untouched, and `net10.0` is a first-class target.
- Steps: bump, then smoke-test one stored-procedure read and one write against
  `mtm_receiving_application_test`.
- Source: `mysql/mysql-connector-net` `CHANGES`, <https://www.nuget.org/packages/MySql.Data/26.10.0>

## 3. MediatR 14.1.0 → 15.0.0 — Low technical, medium legal

- v15.0.0 changes: documentation moved, `0` disables the generic registration and timeout limits, and
  `.NET 11` added while `net8.0`/`net9.0` assets were dropped. `net10.0` remains a first-class target,
  so this app resolves it directly.
- No change to `IRequest`/`IRequestHandler`, `IPipelineBehavior`, or registration APIs between 14 and 15.
- Licensing is the real question and it is **not** new in 15: the dual commercial/OSS licence and
  `LicenseKey` requirement date from v13.0.0, which this app already runs under. The README states a
  client application does not need a key, but that determination belongs to whoever owns the licence.
- Steps: confirm the licence position, then bump and rebuild. Behaviour must not change.
- Source: <https://github.com/LuckyPennySoftware/MediatR/releases/tag/v15.0.0>

## 4. Microsoft.Data.SqlClient 7.1.2 → 8.0.0 — Medium

Code-compatible, but two runtime defaults change and both touch the read-only Infor Visual connection:

- `MultiSubnetFailover` now defaults to `true` for eligible TCP connections on modern .NET.
- Pool-wait time is now deducted from the `Connect Timeout` budget
  (`Switch.Microsoft.Data.SqlClient.UseOverallConnectTimeoutForPoolWait` defaults on).
- SQL Server 2005 support and the `Type System Version=SQL Server 2005` keyword were removed.
- Encryption defaults did **not** change in 8.0.
- Steps: review the `InforVisual` connection string, bump, then verify open time and first-query latency
  against VISUAL. If the old behaviour is required, set the documented `AppContext` switches at startup
  **before** the first connection.
- Source: <https://github.com/dotnet/SqlClient/releases/tag/v8.0.0>, `doc/networking-defaults.md`

## 5. CommunityToolkit.WinUI.UI.Controls 7.1.2 — Highest

The aggregate package is deprecated and unlisted. It is currently referenced alongside the already
8.x `CommunityToolkit.WinUI.Controls.ImageCropper`, so the migration is partly done.

What the repository actually consumes from it:

| Control | Files | 8.x home |
| --- | --- | --- |
| `DataGrid` and its column types | most module views | **none** - not ported to 8.x |
| `UniformGrid` | `View_Receiving_Review.xaml`, `View_Dunnage_TypeSelectionView.xaml` | `CommunityToolkit.WinUI.Controls.Primitives` 8.x |
| `ImageCropper` | `View_Dunnage_Window_ImageCrop.xaml` | `CommunityToolkit.WinUI.Controls.ImageCropper` 8.x (already referenced) |

21 XAML files declare `xmlns:controls="using:CommunityToolkit.WinUI.UI.Controls"`.

Recommended split, in this order:

1. Add `CommunityToolkit.WinUI.UI.Controls.DataGrid` 7.1.2 explicitly, so the grid is a declared
   dependency instead of a transitive one. It is still published and is the only DataGrid package that
   exists.
2. Add `CommunityToolkit.WinUI.Controls.Primitives` 8.x, then move the two `UniformGrid` files to
   `using:CommunityToolkit.WinUI.Controls`.
3. Point the `ImageCropper` page at the 8.x namespace and drop the aggregate reference.
4. Rebuild, then exercise every screen that shows a grid, the two UniformGrid layouts, and the image
   crop dialog.
5. Only after that, decide the long-term DataGrid strategy (`WinUI.TableView` or a `DataTable`-backed
   view). That is a feature-sized change, not a package bump.

Source: <https://www.nuget.org/packages/CommunityToolkit.WinUI.UI.Controls> (deprecation banner),
archived DataGrid documentation under `learn.microsoft.com/dotnet/communitytoolkit/archive/windows/`,
<https://learn.microsoft.com/dotnet/communitytoolkit/windows/primitives/uniformgrid>,
<https://learn.microsoft.com/dotnet/communitytoolkit/windows/imagecropper/>

## Execution order and gates

1. Roslynator 5.0.1 (independent of everything else) - build must stay at 0 errors.
2. MySql.Data 26.10.0 - stored-procedure smoke test against the test schema.
3. MediatR 15.0.0 - only after the licensing question is answered.
4. Microsoft.Data.SqlClient 8.0.0 - Infor Visual connection timing check.
5. CommunityToolkit split - last, because it is the only one that changes markup.

Each step is its own commit and its own validation run:

```powershell
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~ConventionGuardTests
dotnet list MTM_Receiving_Application.csproj package --vulnerable --include-transitive
```

Two label-geometry probes skip on this machine because its default printer reports A4 geometry for a
Letter page; see [developer-toolchain-compatibility.md](./developer-toolchain-compatibility.md). Treat
them as known skips, not regressions from these upgrades, and do not read a skip count change as a
failure.
