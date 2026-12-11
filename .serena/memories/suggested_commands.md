<!-- 
[DOC-META-START]
- File Name: suggested_commands.md
- Description: Build, test, run, deploy, and architecture-validation commands.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 16-19: # Suggested Commands
  - Line 20-38: ## Build & Test
  - Line 39-42: ## Run the Application
  - Line 43-50: ## Database Deployment
  - Line 51-64: ## Architecture Validation Searches
- Critical Notes: Tests run via the test csproj, not the .slnx.
[DOC-META-END]
-->

# Suggested Commands

Last Updated: 2026-12-10

## Build & Test

```powershell
# Build the solution
dotnet build MTM_Receiving_Application.slnx

# Build full release
dotnet build MTM_Receiving_Application.slnx -c Release /p:Platform=x64

# Run all tests
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj

# Run only unit tests
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Unit"

# Run only integration tests
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Integration"
```

## Run the Application

- VS Code: F5 with the "MTM Receiving Application (Debug x64)" launch configuration in
  `.vscode/launch.json` (it runs the `build-app-debug` task first).
- The debugger attaches to `bin/x64/Debug/net10.0-windows10.0.22621.0/MTM_Receiving_Application.exe`.

## Database Deployment

Deployment runs through the `MTM_Database_Deployment` app, and the scripts it deploys are the
committed source of truth under `Database/Database_Deployment/Sql_Files/` (`Schemas/`,
`StoredProcedures/`, `Views/`, `Triggers/`, `SeedData/`).

```powershell
# Build and launch the deployer (Debug x64)
dotnet build MTM_Database_Deployment/MTM_Database_Deployment.csproj -c Debug

# Apply a single script by hand only when the deployer cannot be used
mysql -h 127.0.0.1 -P 3306 -u root -p mtm_receiving_application_test `
  < Database/Database_Deployment/Sql_Files/StoredProcedures/sp_example.sql
```

## Architecture Validation Searches

Run these to check for forbidden patterns after changes:

```powershell
# Find ViewModels calling DAOs directly (should be 0 results)
Select-String -Path "Module_*/ViewModels/**/*.cs" -Pattern "Dao_" -Recurse

# Find static DAO classes (should be 0 results)
Select-String -Path "**/*.cs" -Pattern "static class Dao_" -Recurse

# Find runtime Binding in XAML (should be 0 results)
Select-String -Path "**/*.xaml" -Pattern "{Binding " -Recurse
```
