# Data Ingestion Service (.NET 8)

Web API for ingesting customer transactions in two modes: **batch CSV** and **single JSON**, with validation, cryptographic fingerprint deduplication, persistence in **Microsoft SQL Server**, and query/aggregate endpoints.

## Quick start (Docker)

You need **Docker Desktop** (or a compatible engine) and **docker compose**.

```bash
docker compose up --build
```

- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- SQL Server: `localhost:1433`, database `ingest`, login `sa`, password as in `docker-compose.yml` (`MSSQL_SA_PASSWORD` / connection string on the `api` service).

EF Core migrations run automatically when the API starts.

## Local run (API without Docker)

1. Run SQL Server (locally or only the `mssql` container: `docker compose up mssql`).
2. Set the connection string in `appsettings.Development.json` or `ConnectionStrings__DefaultConnection`.
3. From the repository root:

```bash
dotnet restore
dotnet ef database update   # optional; migrations also run on `dotnet run`
dotnet run --project DataIngestionService.csproj
```

## Endpoints

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/ingest/batch` | `multipart/form-data`, form field: `file`. CSV with a header row. |
| `POST` | `/ingest/transaction` | Single transaction JSON. Duplicate → **409 Conflict** with response body. |
| `GET` | `/customers/{id}/transactions` | Pagination (`page`, `pageSize`), filters: `from`, `to`, `currency`, `sourceChannel`, `minAmount`, `maxAmount`. |
| `GET` | `/stats/summary` | Aggregate statistics over stored data. |

### CSV format

Required columns (header casing is ignored):

`CustomerId`, `TransactionDate`, `Amount`, `Currency`, `SourceChannel`

- `TransactionDate`: ISO 8601 or any format parseable by `DateTimeOffset` (invariant culture).
- `Amount`: decimal separator `.` (invariant culture).
- `Currency`: three-letter ISO 4217 code.

### Deduplication

**Fingerprint** = SHA-256 over normalized fields: `CustomerId` (trim, upper), time in **UTC to second precision**, amount with 4 decimal places, currency (upper), channel (trim, upper). The database has a unique index on `Fingerprint`.

- Batch: the first valid row with a given fingerprint is accepted; later rows in the file or already in the DB are marked **Duplicate**.
- Single JSON: repeat → **409** and `isDuplicate: true` with the existing row `id`.

## Architecture

```text
Controllers  →  Services (validation, fingerprint, batch CSV, queries)
                      ↓
                 EF Core + SQL Server (indexes: unique fingerprint, CustomerId + time)
```

- **Batch import**: streaming CSV (`CsvHelper`), in-memory validation; chunked inserts via EF (`AddRange` + transaction) with a prior fingerprint check and limited retries on rare unique-index races.
- **Errors**: `IExceptionHandler` + RFC 7807 **ProblemDetails** for unexpected failures; domain validation → `DomainValidationException` → 400.
- **Tests**: separate `Tests/` project (xUnit), coverage for fingerprint rules, validation, single ingest, and queries using EF InMemory.

## Trade-offs

1. **Fingerprint without an external idempotency key**: convenient for CSV without an extra key, but two business-distinct payments with identical normalized fields within the same second collapse to one; production systems often add `ExternalReference`.
2. **Batch duplicate check**: pre-`SELECT` of fingerprints per chunk reduces conflicts; under concurrency a `DbUpdateException` may occur—a bounded number of retries re-reads the DB.
3. **Migrations on startup**: simple for compose/demo; larger clusters usually run migrations from a dedicated job/CI.

## If there were more time

- Dedicated **worker/queue** for batch (S3 → process → email/webhook report).
- **Idempotency** via `Idempotency-Key` header or explicit `ExternalId`.
- **Integration tests** with Testcontainers SQL Server for the batch path.
- **Observability**: OpenTelemetry, metrics for ingest volume, duplicates, validation failures.

## Tests

```bash
dotnet test DataIngestionService.sln
```

The `Tests/` folder is excluded from the main web project compile in `DataIngestionService.csproj` so the SDK does not pick up test sources as part of the web app.
