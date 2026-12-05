# Inventory API

REST API for managing products, categories, suppliers and stock movements. Every unit that enters or leaves
the warehouse is written to a ledger; **current stock is never stored, it is calculated from that ledger**.
The API refuses to let stock go negative, even under concurrent requests, and reports products that are
running low. Backend only: use Swagger UI to explore it.

## Features

- Products, categories and suppliers with full CRUD; products support paging, filtering and sorting
- Stock movements (`In`, `Out`, `Adjust`) with an immutable audit history
- Negative stock prevention (409 Conflict) that holds under concurrency
- Low-stock report (`GET /api/products/low-stock`)
- JWT authentication, rotating refresh tokens with reuse detection, role-based authorization
- FluentValidation, global exception handling, uniform `ProblemDetails` errors
- Structured logging with Serilog, health check endpoint
- Swagger with JWT support, Docker Compose setup, GitHub Actions CI, unit and integration tests

## Technology

.NET 8 · ASP.NET Core controllers · EF Core 8 + Npgsql (PostgreSQL 16) · FluentValidation · Serilog ·
Swashbuckle · xUnit · Testcontainers · Docker · GitHub Actions

## Architecture

```
src/
  Inventory.Domain          entities, enums, StockRules (the ledger rules), domain exceptions
  Inventory.Application     services (use cases), DTOs, validators, interfaces
  Inventory.Infrastructure  DbContext, migrations, password hashing, JWT/refresh token service
  Inventory.Api             controllers, auth setup, exception handler, validation filter, Program.cs
tests/
  Inventory.UnitTests         domain rules, validators, security helpers
  Inventory.IntegrationTests  real API + real PostgreSQL via Testcontainers
```

Dependencies point inwards: Domain depends on nothing; Application depends on Domain; Infrastructure and Api
depend on Application. Controllers only receive and return DTOs.

One pragmatic choice: Application talks to EF Core through a small `IInventoryDbContext` interface instead of
wrapping it in repositories. The services stay short and the queries (stock sums, paging) are easy to read.

## ERD

```mermaid
erDiagram
    USER ||--o{ STOCK_MOVEMENT : records
    USER ||--o{ REFRESH_TOKEN : owns
    CATEGORY ||--o{ PRODUCT : groups
    SUPPLIER ||--o{ PRODUCT : supplies
    PRODUCT ||--o{ STOCK_MOVEMENT : has

    USER { int Id PK string Email UK string PasswordHash string Role datetime CreatedAt }
    REFRESH_TOKEN { int Id PK int UserId FK string TokenHash UK datetime ExpiresAt datetime RevokedAt string ReplacedByTokenHash }
    CATEGORY { int Id PK string Name UK }
    SUPPLIER { int Id PK string Name string Phone string Email }
    PRODUCT { int Id PK string Sku UK string Name decimal Price int ReorderLevel int CategoryId FK int SupplierId FK datetime CreatedAt datetime UpdatedAt }
    STOCK_MOVEMENT { int Id PK int ProductId FK string Type int Quantity int Delta string Reason int UserId FK datetime CreatedAt }
```

All foreign keys use `ON DELETE RESTRICT` (except refresh tokens, which cascade with their user).

## Stock calculation rules

Each movement stores the `Quantity` the user sent and a signed `Delta` computed when it is recorded.
**Current stock = `SUM(Delta)`** of the product's movements.

| Type     | Quantity means          | Delta                 | Rejected when                         |
|----------|-------------------------|-----------------------|---------------------------------------|
| `In`     | units received          | `+Quantity`           | Quantity <= 0                         |
| `Out`    | units issued            | `-Quantity`           | Quantity <= 0, or > current stock (409) |
| `Adjust` | the **target balance**  | `Quantity - current`  | Quantity < 0                          |

Example: stock is 70, `Adjust` with Quantity 50 stores Delta -20 and the balance becomes exactly 50.
A product is **low stock** when `stock <= ReorderLevel`.

The rules live in `Inventory.Domain/Rules/StockRules.cs`.

### Concurrency

`StockService.RecordMovementAsync` runs in a transaction and first takes a row lock on the product
(`SELECT ... FOR UPDATE`). Concurrent movements for the same product wait for each other, so the stock is
always read after the previous movement committed. Movements for different products don't block each other.

## Roles

| Capability                                              | Viewer | Staff | Admin |
|---------------------------------------------------------|:------:|:-----:|:-----:|
| Read products, categories, suppliers, movements, report |   ✔    |   ✔   |   ✔   |
| Record stock movements                                  |        |   ✔   |   ✔   |
| Create/update/delete products, categories, suppliers    |        |       |   ✔   |
| Change user roles                                       |        |       |   ✔   |

- `POST /api/auth/register` always creates a **Viewer**; clients cannot choose a role.
- The first Admin is created at startup from `ADMIN_EMAIL` / `ADMIN_PASSWORD` (only if no Admin exists yet,
  password >= 12 chars). There are no default credentials. An Admin then promotes users with
  `PUT /api/users/{id}/role`. Admins can't change their own role.

## Endpoints

| Method | Path | Role | Notes |
|---|---|---|---|
| POST | `/api/auth/register` | public | 201, 400, 409 |
| POST | `/api/auth/login` | public | returns access + refresh token |
| POST | `/api/auth/refresh` | public | rotates the refresh token |
| PUT | `/api/users/{id}/role` | Admin | |
| GET | `/api/products` | any | `search`, `categoryId`, `supplierId`, `sortBy` (name, sku, price, stock, created), `descending`, `page`, `pageSize` |
| GET | `/api/products/low-stock` | any | same query options, most urgent first |
| GET | `/api/products/{id}` | any | includes `currentStock`, `isLowStock` |
| GET | `/api/products/{id}/movements` | any | paged, newest first |
| POST / PUT / DELETE | `/api/products[/{id}]` | Admin | DELETE returns 409 once the product has movements |
| GET / POST / PUT / DELETE | `/api/categories[/{id}]` | read: any, write: Admin | DELETE returns 409 while in use |
| GET / POST / PUT / DELETE | `/api/suppliers[/{id}]` | read: any, write: Admin | DELETE returns 409 while in use |
| POST | `/api/stock/movements` | Staff, Admin | 201, 400, 404, 409 |
| GET | `/health` | public | database check |

Errors use `application/problem+json`: 400 validation (with an `errors` map), 401, 403, 404, 409 (duplicate SKU/email/name,
insufficient stock, record in use), 500 (generic message only, details go to the logs). Every error carries a `traceId`
that also appears in the request log line.

Safe delete behaviour: products with stock history, and categories/suppliers still referenced by products, cannot be deleted.

## Prerequisites

.NET 8 SDK, Docker (for PostgreSQL and for the integration tests), and the EF tool:
`dotnet tool install --global dotnet-ef --version 8.0.11`

## Configuration

| Variable | Purpose |
|---|---|
| `ConnectionStrings__Default` | Npgsql connection string |
| `Jwt__Secret` | signing key, **at least 32 characters** (the app refuses to start otherwise) |
| `Jwt__Issuer`, `Jwt__Audience`, `Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenDays` | optional, defaults in `appsettings.json` |
| `Admin__Email`, `Admin__Password` | bootstrap admin |
| `Swagger__Enabled` | `true` exposes Swagger outside Development |

For Docker Compose these come from `.env` (copy `.env.example`, never commit `.env`).

## Migrations

The EF Core migration is **not committed yet**. Generate it once, then commit the `Persistence/Migrations` folder:

```bash
dotnet ef migrations add InitialCreate \
  --project src/Inventory.Infrastructure --startup-project src/Inventory.Api \
  --output-dir Persistence/Migrations
```

The API applies pending migrations on startup and fails with a clear message if none exist.
Later changes: run the same command with a new name.

## Run with Docker Compose

```bash
cp .env.example .env        # then edit the placeholders
docker compose up --build
```

Swagger: http://localhost:8080/swagger — API health: http://localhost:8080/health

## Run locally

```bash
docker compose up -d db
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=inventory;Username=inventory;Password=<your POSTGRES_PASSWORD>"
export Jwt__Secret="<32+ random characters>"
export Admin__Email="admin@example.com" Admin__Password="<12+ characters>"
dotnet run --project src/Inventory.Api      # http://localhost:5080/swagger
```

## Using Swagger

1. `POST /api/auth/login` with the admin credentials and copy `accessToken`.
2. Click **Authorize** and paste the token (no `Bearer` prefix).
3. Create a category and a supplier, then a product, then record movements.

## Tests

```bash
dotnet test Inventory.sln
```

Unit tests cover the stock rules, validators and security helpers. Integration tests start the real API against a
PostgreSQL container (Docker must be running) and cover CRUD, auth, refresh rotation, authorization, validation, 409
behaviour and concurrent stock operations.

## Design decisions and known limitations

- Stock is derived from the ledger, never cached; the `SUM` is computed in SQL per query. Fine for this scale; a
  materialised balance would be the next step for very large ledgers.
- Refresh tokens are stored hashed; rotation detects reuse and revokes all sessions of that user. Expired tokens are not purged yet.
- Access tokens are valid for 15 minutes and carry the role, so a role change applies at the next refresh/login.
- The Docker image has no container-level health check (the runtime image ships without curl); `/health` is available for orchestrators.
- Login does not equalise timing between unknown emails and wrong passwords.
