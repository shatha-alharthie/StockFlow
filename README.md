# StockFlow

A transactional warehouse inventory management backend built with C#, ASP.NET Core 8, SQL Server 2022, ADO.NET and stored procedures. Designed to maintain stock consistency under concurrent requests and to support warehouse-scoped authorization.

## Features

- Catalog management for cities, warehouses and products.
- Inbound/outbound stock movements, reservations, fulfillment and cancellation.
- Multi-product warehouse transfers with atomic dispatch and partial receiving.
- Idempotent business writes, transactional rollback, append-only audit and movement history.
- JWT access tokens, BCrypt passwords, rotating refresh-token families and role-based access.
- Manager, Operator and Viewer roles; operators are restricted to assigned warehouses.
- Short numeric public IDs, separate from internal relational keys.

## Architecture

![Three-tier architecture](docs/architecture.svg)

| Layer | Responsibility |
|---|---|
| StockFlow.API | REST controllers, JWT authentication, error handling, Swagger, rate limiting |
| StockFlow.BLL | Validation, service orchestration, password and token handling |
| StockFlow.DAL | Repository interfaces, typed ADO.NET parameters, result mapping |
| SQL Server | Business invariants, transactions, locking, authorization and persistence |

The application uses stored procedures rather than an ORM. SQL application locks serialize mutations by product/warehouse and operation reference. Transfer products are processed in a consistent order to reduce deadlocks. A unique operation reference and payload hash support safe retries; replayed operations recheck warehouse authorization.

## Database

![Entity relationship diagram](docs/erd.svg)

13 tables, 31 stored procedures (25 API-facing and 6 internal), 16 explicit indexes, 7 sequences, 2 append-only triggers and 1 view. The diagram is derived from the included v3 schema; arrows point from foreign keys to referenced keys, with dashed arrows for nullable references.

The available quantity is computed as `OnHandQuantity - ReservedQuantity`. A reservation does not reduce physical stock until fulfilled. In-transit quantity is the sent quantity less the received quantity for dispatched transfers.

[Fresh-install SQL baseline](database/StockFlowDB_Fresh_v3.sql) · [HTTP API contracts](docs/API.md)

## Getting started

Requirements: .NET 8 runtime, .NET SDK 9.0.200 or later (for .slnx support), SQL Server 2022, Python 3 (optional HTTP tests).

1. Run the included SQL script in SSMS **only for a fresh development installation**. Do not rerun it against an existing populated database. It seeds the three business roles and creates the `StockFlowApp` database role.
2. As a DBA, provision an application login/user with only `StockFlowApp` membership; do not run the application as `sa`, `sysadmin` or `db_owner`. Use a separate privileged local test identity for isolated SQL integration tests.
3. Configure secrets in the local environment. For a new development installation, use the following PowerShell example. Keep the existing password salt key unchanged on upgrades.

```powershell
function New-StockFlowSecret {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    [Convert]::ToBase64String($bytes)
}
$env:ConnectionStrings__StockFlow = 'Server=YOUR_SERVER;Database=StockFlowDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
$env:Jwt__SigningKey = New-StockFlowSecret
$env:Security__PasswordSaltKey = New-StockFlowSecret
```

Integrated security assumes the process identity is the restricted database user. `TrustServerCertificate=True` is for local development only; use a trusted certificate in production.

4. Generate a BCrypt hash with `dotnet run --project StockFlow.API -- --hash-password`. As DBA, execute `dbo.SP_BootstrapManager` with a name, username `admin` and that hash on an empty Users table. Never commit a real credential or hash. Create other demo accounts through the authenticated API.
5. Start the API:

```powershell
dotnet restore StockFlow.API.slnx
dotnet build StockFlow.API.slnx
dotnet dev-certs https --trust
dotnet run --project StockFlow.API
```

Open `/swagger/index.html` at the HTTPS URL shown in the console. Sign in with your local manager account. Paste the access token into Swagger Authorize. Use a unique `Idempotency-Key` for each business write, reusing it only when retrying the same request.

## Testing

Local results reported on December 8, 2026:

| Suite | Passed |
|---|---:|
| Unit tests (xUnit) | 18/18 |
| SQL integration tests (xUnit) | 9/9 |
| HTTP end-to-end checks (Python) | 85/85 |
| Total checks across suites | 112/112 |

The local dependency audit reported no vulnerable packages from the configured NuGet sources. SQL integration tests used the included fresh v3 script in an isolated database; HTTP checks exercised the manually created development database. The full definitions of the latter have not been independently compared with the baseline. The permissions test verified the application database role, not the actual process identity. These results do not constitute a production security certification.

```powershell
dotnet test StockFlow.UnitTests/StockFlow.UnitTests.csproj
$env:STOCKFLOW_TEST_SQL = 'Server=YOUR_LOCAL_SERVER;Integrated Security=True;TrustServerCertificate=True;'
$env:STOCKFLOW_TEST_SCHEMA = (Resolve-Path 'database/StockFlowDB_Fresh_v3.sql').Path
dotnet test StockFlow.IntegrationTests/StockFlow.IntegrationTests.csproj
dotnet list package --vulnerable --include-transitive
```

The SQL fixture creates and drops its own temporary `StockFlowTest_<guid>` database. Use only trusted scripts and a local test server. For HTTP testing, run the local API and execute:

```powershell
py -3 StockFlow.IntegrationTests/Http/e2e.py
```

Provide the local Swagger URL and manager password when prompted. This creates uniquely named test data and accounts in the development database; it leaves those records in place. Never run it against production. The included GitHub Actions workflow is configured to build the solution and run unit tests; SQL and HTTP suites require local setup.

## Security and trade-offs

- Passwords use BCrypt with work factor 12. A stable secret derives per-operation salts for idempotent user creation; the bootstrap uses a random salt. Legacy PBKDF2 verification is retained.
- Refresh tokens are random and stored as SHA-256 hashes. Rotation reuses the session family ID; old-token reuse revokes that family only. Already-issued access tokens can remain valid until expiration. Serialize refresh requests per session.
- Internal IDs are not exposed in HTTP contracts. Numeric public IDs are identifiers, not security controls; authorization is checked separately.
- Audit logs and movement records are append-only through database triggers and application permissions. Privileged DBAs can bypass these protections.
- Six-digit sequences have 900,000 values each; they do not cycle and may have gaps. Capacity and ID sizing should be reviewed before scaling.
- This portfolio backend does not include a frontend, production deployment, stock-loss settlement, user-list/audit-list endpoints or a transfer-list endpoint.
