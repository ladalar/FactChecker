# FactChecker API

FactChecker is an ASP.NET Core Web API project for submitting claims and attaching evidence sources. It is being developed toward an evidence-based fact-checking workflow based on [EVAFACT](https://evafact.com/).


The project currently provides claim submission and retrieval with SQL Server persistence, request validation, response DTOs, and integration tests.

## Technology

- C# and .NET 10
- ASP.NET Core Minimal APIs
- Entity Framework Core
- SQL Server
- SQLite for isolated integration tests
- xUnit and `WebApplicationFactory`
- OpenAPI in development

## API Endpoints

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/health` | Reports API health |
| `POST` | `/api/claims` | Creates a claim and optional evidence sources |
| `GET` | `/api/claims` | Returns persisted claims and their evidence |

Example claim payload:

```json
{
  "title": "Example public policy claim",
  "description": "A new policy reduced unemployment by 15%.",
  "evidenceSources": [
    {
      "title": "Employment report",
      "publisher": "Example Publisher",
      "url": "https://example.com/report",
      "publishedAt": "2025-01-15T00:00:00Z",
      "excerpt": "Report excerpt",
      "position": "Supporting"
    }
  ]
}
```

Claim status, IDs, claim foreign keys, and submission timestamps are assigned by the server.

## Local SQL Server Setup

SQL Server configuration is not committed to source control. For local development, use SQL Server LocalDB or another SQL Server instance and store the connection string in User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:FactChecker" "Server=(localdb)\MSSQLLocalDB;Database=FactChecker;Trusted_Connection=True;TrustServerCertificate=True"
```

You can also use the `ConnectionStrings__FactChecker` environment variable.

## Database Migration

Restore the project and generate or update migrations using the EF Core CLI:

```powershell
dotnet restore
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

The initial migration is in `Migrations/`. Migrations are not applied automatically at application startup.

## Running the API

```powershell
dotnet run
```

The HTTP profile listens on `http://localhost:5209`. The HTTPS profile listens on `https://localhost:7298` and `http://localhost:5209`.

The `.http` file in the project contains sample requests that can be run with the REST Client or VS Code HTTP request tooling.

## Running Tests

```powershell
dotnet build
dotnet test .\tests\FactChecker.Api.Tests\FactChecker.Api.Tests.csproj
```

Integration tests use a separate in-memory SQLite database. SQL Server is not required to run the test suite.

## Project Structure

```text
Data/
  FactCheckerDbContext.cs
Dtos/
  ClaimDtos.cs
  EvidenceSourceDtos.cs
Migrations/
Models/
Validation/
tests/FactChecker.Api.Tests/
Program.cs
```
