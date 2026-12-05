# Technology Stack Profile: ASP.NET Core URL Shortener (.NET 10 & MySQL)

This document is the **only** allowed backend toolchain for v1. Packages not listed here are high-impact (see `ORCHESTRATION_MANIFEST.md` §5.1).

**Explicitly out of v1 (do not add):** Redis, an authentication library, a retry/circuit library, Safe Browsing clients, EF Core migrations or any other migration tool, a metrics exporter. Schema is applied from `schema.sql` plus the DDL in `SYSTEM_DESIGN.md`. EF Core must not create or alter tables in `dev` or `prod`.

`Swashbuckle.AspNetCore` 11.0.1 and `AngleSharp` 1.11.0 are on this list because `[APPROVED: yitin]` covers `specs/brownfield/01-add-swagger.md` and `03-security-html.md`. Swashbuckle serves `/docs` and `/openapi.json`. AngleSharp only detects tags in `longUrl`. Do not add a second OpenAPI UI or a second HTML parser.

**Frontend:** the Razor UI is specified in `specs/frontend/TECH_STACK.md`. It is not a `ProjectReference` of `UrlShortener.Api.csproj`.

## 1. Core Tooling Versions

* **SDK:** .NET SDK 10.0.404 (`global.json`, `rollForward: latestFeature`)
* **Target framework:** `net10.0`
* **Framework:** ASP.NET Core (Kestrel on port **8080**)
* **Project:** `backend/UrlShortener.Api/UrlShortener.Api.csproj`
* **Database provider:** Pomelo.EntityFrameworkCore.MySql 9.0.0. NuGet has no Pomelo build for EF Core 10, so this `net10.0` app references EF Core 9.0.0. MySqlConnector comes in with Pomelo and authenticates to MySQL 8 `caching_sha2_password`
* **ORM:** EF Core 9.0.0
* **Settings:** `IOptions` bound from the environment names in section 3. `APP_ENV` is the profile switch
* **Test DB:** SQLite in memory (`Microsoft.EntityFrameworkCore.Sqlite`, test project only)
* **Tests:** xUnit, `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory`)
* **Coverage:** coverlet, **minimum 80% line coverage** of assembly `UrlShortener.Api`. The `dotnet test` command in `TESTING_PLAN.md` fails below that bar

## 2. Application Dependency Suite (`UrlShortener.Api.csproj`)

Declare versions in this file only. Do not pin the same packages again in a second manifest.

Runtime:

* Framework reference `Microsoft.NET.Sdk.Web`
* `Microsoft.EntityFrameworkCore` 9.0.0
* `Pomelo.EntityFrameworkCore.MySql` 9.0.0
* `Swashbuckle.AspNetCore` 11.0.1
* `AngleSharp` 1.11.0

Test project `backend/UrlShortener.Api.Tests/UrlShortener.Api.Tests.csproj` only:

* `Microsoft.NET.Test.Sdk`
* `xunit`
* `xunit.runner.visualstudio`
* `Microsoft.AspNetCore.Mvc.Testing`
* `Microsoft.EntityFrameworkCore.Sqlite`
* `coverlet.collector`

Configure coverlet so the Gate 4 command measures assembly `UrlShortener.Api` and writes JSON. Measure lines, not branches. coverlet.collector 6.0.4 does not fail the process from `Threshold`. The test project target `EnforceApiLineCoverage` reads the JSON and fails `dotnet test` when the line ratio is under 0.80. Do not add other packages without Gate 2 / high-impact approval.

`backend/UrlShortener.Api.Tests/coverlet.runsettings`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="XPlat code coverage">
        <Configuration>
          <Format>json</Format>
          <Include>[UrlShortener.Api]*</Include>
          <Threshold>80</Threshold>
          <ThresholdType>line</ThresholdType>
          <ThresholdStat>total</ThresholdStat>
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
```

## 3. Configuration

All secrets and hosts come from the environment. `appsettings.json` may repeat the lab defaults below so `dotnet run` works locally. Environment variables override those values. Never commit a literal production password that differs from these documented lab defaults.

`APP_BASE_URL` builds `shortUrl` in API responses. `APP_ENV` selects the profile: `dev` (default), `prod`, or `test`. `APP_ENV` wins over `ASPNETCORE_ENVIRONMENT`.

| Setting | Environment | Lab default |
|:--------|:------------|:------------|
| Profile | `APP_ENV` | `dev` |
| Public origin | `APP_BASE_URL` | `http://localhost:8080` |
| Database host | `DB_HOST` | `localhost` |
| Database port | `DB_PORT` | `3306` |
| Database name | `DB_NAME` | `shortener_dev` in dev, `shortener_prod` in prod |
| Database user | `DB_USER` | `root` |
| Database password | `DB_PASSWORD` | `Tiger` |

Dev connects with Pomelo, UTC, `utf8mb4`, TLS not required. On startup, run `schema.sql` and continue when the database or table already exists. Do not call `EnsureCreated` or `Migrate`.

Prod connects with TLS preferred (`SslMode=Preferred`). Do not run `schema.sql` from the app. Do not call `EnsureCreated` or `Migrate`. Refuse to serve if `url_mappings` is missing the columns in `SYSTEM_DESIGN.md`.

Test (`APP_ENV=test`) uses an in-memory SQLite database. The fixture may call `EnsureCreated`, then set the next id to **56800235**. Integration tests use this profile. Do not point them at production MySQL unless an operator explicitly runs a local MySQL profile.

`docker-compose.yml` (workspace root) must pass `DB_HOST`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`, and `APP_BASE_URL` into the backend service. Compose may set lab passwords in `environment:`. The app still reads only the environment.

Prod schema (including `AUTO_INCREMENT=56800235`) is applied by DBA or a compose init mount of the same `schema.sql`, not by EF Core.

Kestrel listens on port **8080** (`ASPNETCORE_URLS=http://+:8080` in the container).

## 4. Development Constraints & Coding Standards

* **API types:** Request and response bodies on the HTTP boundary are records in `UrlShortener.Api.Web.ShortenDtos`. Do not use `Dictionary<string, object>` as the public response model. Do not return ProblemDetails for **400** or **503**.
* **EF models:** mapped classes in `UrlShortener.Api.Models`. They are not the HTTP models.
* **Database access:** EF Core LINQ, or SQL with bound parameters only. Interpolated strings and concatenation that build SQL are banned. `ExecuteSql` is allowed for batched expiry deletes only when every value is a parameter.
* **Scheduling:** one `BackgroundService` registered from `Program.cs` for expiry cleanup. No Hangfire, no Quartz, no extra scheduler library.
* **Layout:**

```text
backend/
├── UrlShortener.Api/
│   ├── UrlShortener.Api.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Dockerfile
│   ├── Encoding/Base62.cs
│   ├── Data/schema.sql
│   ├── Data/UrlShortenerDbContext.cs
│   ├── Models/UrlMapping.cs
│   ├── Repositories/UrlMappingRepository.cs
│   ├── Services/UrlShortenerService.cs
│   ├── Scheduling/ExpiredMappingCleanupService.cs
│   └── Web/
│       ├── ShortenDtos.cs
│       ├── ShortenEndpoints.cs
│       ├── ApiErrors.cs
│       └── StatusPages.cs
└── UrlShortener.Api.Tests/
    ├── UrlShortener.Api.Tests.csproj
    └── coverlet.runsettings
```

## 5. Container

`backend/UrlShortener.Api/Dockerfile` is a multi-stage build on `mcr.microsoft.com/dotnet/sdk:10.0` and `mcr.microsoft.com/dotnet/aspnet:10.0`. The runtime image sets `APP_ENV=prod` and listens on 8080. Do not copy `appsettings` secrets that differ from the lab defaults into the image.
