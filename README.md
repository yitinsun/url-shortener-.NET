# URL shortener

.NET 10 URL shortener. The HTTP API is an ASP.NET Core service in `backend/UrlShortener.Api`. The browser UI is an ASP.NET Core Razor Pages app in `frontend/UrlShortener.Web`. Specs live in `specs/greenfield/`, `specs/brownfield/`, and `specs/frontend/`.

Gate 2 is approved. The signature file is `GATE2_APPROVAL.txt`.

## Prerequisites

- .NET SDK 10.0.404 (`global.json`)
- Docker is optional. The lab stack is `backend/UrlShortener.Api/Dockerfile` and the root `docker-compose.yml`.
- MySQL 8 for the dev profile on localhost. Database `shortener_dev`, user `root`. The lab default for `DB_PASSWORD` is `Tiger`. Compose uses that same lab password for `shortener_prod` and does not publish MySQL on host port 3306.

## Tests

From `backend/`:

```powershell
dotnet test UrlShortener.Api.Tests/UrlShortener.Api.Tests.csproj --collect:"XPlat Code Coverage" --settings UrlShortener.Api.Tests/coverlet.runsettings --results-directory TestResults
```

The run fails below 80% line coverage of `UrlShortener.Api`. Copy covered lines divided by coverable lines from the coverlet JSON into `SDLC_METRICS.json`.

From `frontend/`:

```powershell
dotnet test UrlShortener.Web.Tests/UrlShortener.Web.Tests.csproj
```

That plan has no coverage percentage.

## Start and stop

Run these from the repo root in PowerShell. The API listens on **8080**. The Razor UI listens on **5173**. Compose and `dotnet run` both bind port 8080, so run only one API at a time.

### API with Compose

Lab stack: `APP_ENV=prod`, `DOCS_ENABLED=true`. MySQL runs in Compose and is not published on host port 3306.

Start, including a rebuild after code changes:

```powershell
docker compose up --build -d
```

Stop, and keep the database volume:

```powershell
docker compose stop
```

Start again after `docker compose stop`:

```powershell
docker compose start
```

Restart the running containers without a rebuild:

```powershell
docker compose restart
```

`docker compose down` removes the containers. `docker compose down -v` also deletes the database volume.

### API with dotnet run

Dev profile. Docs are on. MySQL 8 must already be listening on `localhost:3306` (database `shortener_dev`, user `root`, lab password `Tiger`). Stop Compose first so port 8080 is free.

Start:

```powershell
dotnet run --project backend/UrlShortener.Api/UrlShortener.Api.csproj --urls http://localhost:8080
```

Stop with Ctrl+C in that terminal. When the terminal is already closed:

```powershell
Get-NetTCPConnection -LocalPort 8080 -State Listen | ForEach-Object { Stop-Process -Id $_.OwningProcess }
```

That port command is for the `dotnet run` process. While Compose owns 8080, stop it with `docker compose stop`. Listeners named `wslrelay` and `com.docker.backend` belong to Docker.

Restart by stopping it, then running the same `dotnet run` command.

### Razor UI

Start after the API is listening on 8080:

```powershell
dotnet run --project frontend/UrlShortener.Web/UrlShortener.Web.csproj --urls http://localhost:5173
```

Stop with Ctrl+C in that terminal. When the terminal is already closed:

```powershell
Get-NetTCPConnection -LocalPort 5173 -State Listen | ForEach-Object { Stop-Process -Id $_.OwningProcess }
```

Restart by stopping it, then running the same `dotnet run` command.

Open `http://localhost:5173`. The form posts to the UI process, which calls `POST /api/v1/shorten`. Opening a short link uses the absolute short URL from the API.

## URLs

- `POST /api/v1/shorten` — public JSON create, no token
- `GET /short/{code}` — **302**, or an HTML **404** when the code is missing or expired
- `http://localhost:8080/docs`
- `http://localhost:8080/openapi.json`

Any other path on the API returns the HTML 404. A `longUrl` that contains HTML returns **400** JSON.

## Specs and lineage

- `specs/greenfield/` — first build
- `specs/brownfield/` — OpenAPI docs, legal paths, HTML rejection, this docs pass
- `specs/contracts/openapi.yaml` — paths and status codes
- `GATE2_APPROVAL.txt`
- `SDLC_AUDIT_LOG.json`
- `SDLC_METRICS.json`

## Limits

- Lab password defaults belong in settings defaults and Compose `environment:` only.
- Short codes are sequential Base62 of the numeric id and can be guessed.
- The create API is public. There is no login.
- Click counts, a stats API, and a metrics exporter are not in this build.
