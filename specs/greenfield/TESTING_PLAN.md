# Automated Test Verification Suite Plan

Mandatory tests and the agent loop for Gate 4. From `backend/`, the suite must pass at **100%** and line coverage **>= 80%** of assembly `UrlShortener.Api`. Never use `[Fact(Skip = …)]`, `[Theory(Skip = …)]`, or a comment-out to make a suite pass.

Coverage is enforced by coverlet in `TECH_STACK.md`. Do not invent a percentage in `specs/scenarios/01-greenfield.md` or `SDLC_METRICS.json`.

Test sources live under `backend/UrlShortener.Api.Tests/`. The assembly under test is `UrlShortener.Api`.

Gate 4 command, from `backend/`:

```powershell
dotnet test UrlShortener.Api.Tests/UrlShortener.Api.Tests.csproj --collect:"XPlat Code Coverage" --settings UrlShortener.Api.Tests/coverlet.runsettings --results-directory TestResults
```

`--collect:"XPlat Code Coverage"` is required so coverlet writes `coverage.json`. coverlet.collector 6.0.4 does not apply `Threshold` to the process exit code (its VSTest guide says threshold validation is a gap). `UrlShortener.Api.Tests.csproj` target `EnforceApiLineCoverage` runs at the end of `dotnet test` and fails the command when covered lines divided by coverable lines in that JSON are under 0.80. Keep `Threshold` at 80 in `coverlet.runsettings`.

After that command, `coverage_line_ratio` is covered lines divided by coverable lines for `UrlShortener.Api` in the coverlet JSON. Leave the metric null until this command has actually run.

## 1. Unit Testing Matrix

### 1.1 `Encoding/Base62Tests.cs`

No web host and no database. Assert:

* **Pivot:** `Encode(56800235)` is alphanumeric `[0-9A-Za-z]+` and length **>= 5** (and **<= 7** for this pivot).
* **Alphabet:** encoded forms contain no `+` or `/`.
* **Max:** `Encode` of the maximum signed 64-bit value completes; `Decode(Encode(that value))` returns the same value.
* **Round-trip:** for a set of random positive longs, `Decode(Encode(id)) == id`.

### 1.2 `Services/UrlShortenerServiceTests.cs`

Mock the repository. No listening socket.

| Case | Setup | Expect |
|:-----|:------|:-------|
| Missing resource | Repo empty for short code | `ResourceNotFoundException` |
| Expired mapping | `expires_at` in the past | `ResourceNotFoundException` |
| Idempotent create | Active row for same `longUrl` | No second insert; return existing code |
| Default TTL | `ttlInDays` omitted | `expires_at` ≈ now + **730** days |
| Self-loop | `longUrl` host equals `APP_BASE_URL` host | validation failure / 400-path exception |
| Oversize URL | length > 2048 | validation failure |

### 1.3 `Scheduling/ExpiredMappingCleanupTests.cs`

The scheduled delete uses a parameterized EF Core statement. Assert a cutoff instant is passed and the statement is not built with an interpolated string or concatenated SQL.

## 2. Web Layer Integration Testing (`Web/UrlShortenerApiTests.cs`)

Use `WebApplicationFactory<Program>` with **`APP_ENV=test`** so the datasource is **SQLite** from `TECH_STACK.md`, and the next id starts at **56800235**. `Program` is a `public partial class` so the factory can construct the app. Seed data with the repository or a real POST — **not** a mock of the service.

Exception handlers must serialize the error JSON from `PRD.md` / `SYSTEM_DESIGN.md` for `POST /api/v1/shorten`. Redirect misses use HTML.

### 2.1 `POST /api/v1/shorten`

| Case | Assert |
|:-----|:-------|
| Valid HTTP(S) URL | **201**; body has `shortUrl`, `shortCode`, `expiresAt`; `shortCode` length 5–7; `shortUrl` starts with `{APP_BASE_URL}/short/` |
| Second POST of the same `longUrl` | **201** with the identical `shortCode` |
| `"longUrl": "not-a-valid-url"` | **400** and error JSON `status`/`message` |
| Self-loop to `APP_BASE_URL` | **400** |

### 2.2 `GET /short/{shortCode}`

| Case | Setup | Assert |
|:-----|:------|:-------|
| Active mapping | Persist unexpired row (or create via POST) | **302** and `Location` equals `longUrl` |
| Unknown code | GET a code that was never inserted | **404** friendly HTML (not JSON, not ProblemDetails) |
| Expired mapping | Persist row with `expires_at` in the past | **404** friendly HTML (HTTP layer, not only service unit) |

## 3. Automated Agent Workflow Cycle

Coverage fails inside the `dotnet test` command above. Do not pass `--collect:"XPlat Code Coverage"` with the threshold removed, and do not skip tests except inside the Docker **image build** of a tree already verified at Gate 4.

```
[ Build check ] ──> [ dotnet test  (tests + line coverage 80%) ]
                      │
         ┌────────────┴────────────┐
         ▼                         ▼
[ All tests pass + coverage ]   [ Failures or coverage < 80% ]
         │                         │
         ▼                         ▼
[ Gate 5: container phase ]   [ Read the failure ]
         (Stage 6)                 │
                                   ▼
                          [ Patch failing project ]
                                   │
                                   ▼
                          [ Retry; max 3 times ]
                                   │
                    exhausted ──> [ Safe-Stop / rollback to Gate 2 ]
```

This loop **is** the Bounded Retry in `ORCHESTRATION_MANIFEST.md`. Passing tests do **not** rewrite projects. Gate 4C (secrets / parameterized SQL) is a compliance review of the same tree, not an xUnit case — still must pass before Stage 6.
