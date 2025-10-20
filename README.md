# ShorterUrl

Minimal URL shortener built with .NET 9 minimal APIs, SQL Server persistence, and automated tests. Supports custom aliases, absolute expiration, TTL-based expiry, and redirection.

## Prerequisites

- .NET 9 SDK (preview)
- SQL Server instance (LocalDB, Developer, or Azure SQL)

## Configuration

The API expects a connection string named `ShorterUrl`.

- **appsettings.json (default)** targets LocalDB:

  ```json
  "ConnectionStrings": {
    "ShorterUrl": "Server=(localdb)\\MSSQLLocalDB;Database=ShorterUrl;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;"
  }
  ```

- **Environment override** (recommended for staging/production):

  ```pwsh
  $env:ConnectionStrings__ShorterUrl = "Server=.;Database=ShorterUrl;User Id=...;Password=...;TrustServerCertificate=True;"
  ```

> The application runs pending EF Core migrations at startup. Use the commands below to manage schema changes when promoting to production.

## Build & Run

```pwsh
cd g:\Project\ShorterUrl
pwsh -NoLogo -Command "dotnet build src/ShorterUrl.sln"
pwsh -NoLogo -Command "dotnet run --project src/ShorterUrl.Api/ShorterUrl.Api.csproj"
```

By default the API listens on `http://localhost:5000` and `https://localhost:5001`. Override with `ASPNETCORE_URLS` if needed.

When running locally in `Development`, Swagger UI is available at the root (`/`) so you can explore and trigger endpoints directly from the browser.

### VS Code Tasks

- `build` → `dotnet build src/ShorterUrl.sln`
- `test`  → `dotnet test src/ShorterUrl.sln`
- `run api` → `dotnet run --project src/ShorterUrl.Api/ShorterUrl.Api.csproj`

Run via `Terminal → Run Task...` or `Ctrl+Shift+B`.

### Database Migrations

```pwsh
cd g:\Project\ShorterUrl
pwsh -NoLogo -Command "dotnet ef migrations add <Name> --project src/ShorterUrl.Api/ShorterUrl.Api.csproj"
pwsh -NoLogo -Command "dotnet ef database update --project src/ShorterUrl.Api/ShorterUrl.Api.csproj"
```

The repository includes the initial migration (`InitialCreate`). Apply it with the `database update` command before first launch in each environment.

On first launch (development only) a sample short link with code `sample-code` is created if the database is empty so you can immediately test the GET/DELETE/redirect flows.

## API Reference

Base path: `http[s]://<host>/`

### 1. Create a short URL

- **Endpoint**: `POST /api/short-urls`
- **Body**:

  ```json
  {
    "url": "https://example.com/articles/123",
    "ttlHours": 48,
    "expiresAt": "2025-01-01T03:30:00",
    "customCode": "my-custom-code"
  }
  ```

- **Notes**:
  - **Purpose**: Register a destination URL and receive a short code.
  - `url` *(string, required)* – absolute HTTP/HTTPS URL; normalized before storage.
  - `ttlHours` *(int?, optional)* – relative lifetime in hours (> 0). Defaults to 24 hours when omitted.
  - `expiresAt` *(DateTime?, optional)* – absolute expiration in server-local time; the earlier of TTL or this value wins. UTC inputs are automatically converted to local time.
  - `customCode` *(string?, optional)* – user-supplied alias, regex `^[A-Za-z0-9_-]{4,32}$`.

- **Responses**:
  - `201 Created` with payload:

    ```json
    {
      "code": "abc1234",
      "shortUrl": "https://localhost:5001/r/abc1234",
      "originalUrl": "https://example.com/articles/123",
      "createdAt": "2025-01-01T03:30:00",
      "expiresAt": "2025-01-02T03:30:00",
      "isExpired": false
    }
    ```
  - `400 Bad Request` (validation errors)
  - `409 Conflict` when a custom code is already active

### 2. Retrieve short URL metadata

- **Endpoint**: `GET /api/short-urls/{code}?includeExpired=false`
- **Purpose**: Inspect the stored destination, creation time, and expiration state.
- **Responses**:
  - `200 OK` with the same schema as above
  - `404 Not Found` if the code does not exist
  - `410 Gone` if the link expired and `includeExpired=false`

### 3. Deactivate (expire) a short URL

- **Endpoint**: `DELETE /api/short-urls/{code}`
- **Purpose**: Manually expire a code immediately; idempotent.
- **Responses**:
  - `204 No Content` when the code is now inactive (idempotent)
  - `404 Not Found` if the code never existed

### 4. Resolve a short URL

- **Endpoint**: `GET /r/{code}`
- **Purpose**: Redirect clients to the original destination.
- **Responses**:
  - `302 Found` redirecting to the original URL
  - `404 Not Found` if the code does not exist
  - `410 Gone` if the link expired

## Testing

```pwsh
pwsh -NoLogo -Command "dotnet test src/ShorterUrl.sln"
```

Tests cover service-level behaviors: code generation, custom-code conflicts, expiry handling, and manual deactivation.

## Troubleshooting

- **Duplicate URL keeps old code**: The service reuses an active short link for the same destination, updating the expiry if a longer TTL/expiry is provided.
- **Server restart / cache flush**: Data is persisted in SQL Server, so restarts do not erase mappings.
- **Connection issues**: Verify the `ShorterUrl` connection string and ensure the SQL Server instance is accessible. Set `TrustServerCertificate=True` for self-signed dev certificates.
