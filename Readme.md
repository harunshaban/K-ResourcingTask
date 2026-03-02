# Insurance Claims API

A RESTful API for managing marine insurance **Covers** and **Claims**. Built with ASP.NET Core (.NET 10), MongoDB, and SQL Server.

## Summary

The application allows users to:

- **Create, read and delete insurance Covers** with automatic premium calculation
- **Create, read and delete insurance Claims** linked to existing Covers
- **Audit** all create/delete operations asynchronously without blocking HTTP requests

Cover types supported: Yacht, Passenger Ship, Container Ship, Bulk Carrier, Tanker.

## Architecture

```
Controllers  -->  Services  -->  Repositories  -->  MongoDB (Claims & Covers)
                    |
                    +--> Auditer --> Channel<T> --> BackgroundService --> SQL Server (Audit logs)
```

- **Controller layer** - Thin REST controllers, responsible only for HTTP concerns
- **Service layer** - Business logic, validation rules, orchestration
- **Repository layer** - Data access abstraction via interfaces
- **Auditing** - Non-blocking, in-memory channel-based pattern. Audit events are enqueued by the service layer and persisted to SQL Server by a hosted background service

### Tech Stack

| Component | Technology |
|---|---|
| Framework | ASP.NET Core / .NET 10 |
| Claims & Covers DB | MongoDB (via EF Core MongoDB provider) |
| Audit DB | SQL Server (via EF Core) |
| Local dev containers | Testcontainers |
| Containerisation | Docker / Docker Compose |
| Testing | xUnit v3, Moq |
| API docs | Swagger / OpenAPI |

## Validation Rules

**Cover**
- `StartDate` cannot be in the past
- Total insurance period cannot exceed 1 year (365 days)

**Claim**
- `DamageCost` cannot exceed 100,000
- `Created` date must fall within the related Cover's start/end period

## Premium Calculation

Premium is computed per-day based on cover type and insurance length:

- **Base day rate**: 1,250
- **Type multipliers**: Yacht 1.1x, Passenger Ship 1.2x, Tanker 1.5x, Others 1.3x
- **Progressive discounts by period**:
  - Days 1-30: full rate (no discount)
  - Days 31-180: 5% discount for Yacht, 2% for others
  - Days 181-365: additional 3% discount for Yacht, additional 1% for others (cumulative: 8% / 3%)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or any Docker daemon)

## Getting Started

### Option 1: Local development (Testcontainers)

No configuration needed. The application automatically starts MongoDB and SQL Server containers via Testcontainers.

```bash
dotnet run --project Claims
```

The API starts at `https://localhost:7052` (and `http://localhost:5052`).

### Option 2: Docker Compose

Starts all services (SQL Server, MongoDB, API) in containers.

```bash
docker-compose up --build
```

The API starts at `http://localhost:5050`.

### Swagger UI

Once running, open the interactive API documentation:

- **Local dev**: https://localhost:7052/swagger
- **Docker Compose**: http://localhost:5050/swagger

## API Endpoints

### Covers

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/Covers` | List all covers |
| `GET` | `/Covers/{id}` | Get a cover by ID |
| `POST` | `/Covers` | Create a new cover |
| `DELETE` | `/Covers/{id}` | Delete a cover |
| `POST` | `/Covers/compute` | Compute premium for given parameters |

**Create Cover** - `POST /Covers`
```json
{
  "startDate": "2026-03-05",
  "endDate": "2026-06-05",
  "type": "Yacht"
}
```

**Compute Premium** - `POST /Covers/compute?startDate=2026-03-05&endDate=2026-06-05&coverType=Yacht`

### Claims

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/Claims` | List all claims |
| `GET` | `/Claims/{id}` | Get a claim by ID |
| `POST` | `/Claims` | Create a new claim |
| `DELETE` | `/Claims/{id}` | Delete a claim |

**Create Claim** - `POST /Claims`
```json
{
  "coverId": "<cover-id>",
  "created": "2026-04-01",
  "name": "Storm damage",
  "type": "BadWeather",
  "damageCost": 50000
}
```

**Enum values**
- Cover types: `Yacht`, `PassengerShip`, `ContainerShip`, `BulkCarrier`, `Tanker`
- Claim types: `Collision`, `Grounding`, `BadWeather`, `Fire`

## Running Tests

```bash
dotnet test
```

The test suite includes:

- **PremiumCalculatorTests** - All type multipliers, progressive discount tiers, edge cases
- **ClaimServiceTests** - Validation rules, CRUD operations, audit verification
- **CoverServiceTests** - Validation rules, premium computation, audit verification
- **Integration tests** - End-to-end HTTP tests using `WebApplicationFactory` with Testcontainers

## Project Structure

```
Claims/
  Controllers/       Thin API controllers
  Services/          Business logic and validation
  Data/              Repository interfaces and implementations
  Models/            Domain entities (Claim, Cover)
  Auditing/          Audit context, models, channel-based async auditing
  Migrations/        EF Core migrations for the audit database
  Program.cs         Application entry point and DI configuration

Claims.Tests/        Unit and integration tests
```
