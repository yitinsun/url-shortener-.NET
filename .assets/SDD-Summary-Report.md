# SDD summary — url-shortener-.NET

Written 2026-12-05 from the specs and the build that followed them.

This report does not generate code. It is the evaluation of this repository. When a later change moves a number, update this file from the command that produced the new number. Do not leave the first greenfield ratio (307 covered lines of 375) in place after a later Gate 4 run.

## Contents

1. [What Spec-Driven Development meant on this project](#1-what-spec-driven-development-meant-on-this-project)
2. [Every markdown file — key points](#2-every-markdown-file--key-points)
3. [Important considerations](#3-important-considerations)
4. [Naming conventions](#4-naming-conventions-here-and-how-other-projects-name-the-same-ideas)
5. [Common issues and what to do](#5-common-issues-and-what-to-do)
6. [Short reading order](#6-short-reading-order)

## 1. What Spec-Driven Development meant on this project

Spec-Driven Development (SDD) here means the markdown (and one OpenAPI file) is the source of behavior. Code is a later reading of those files. An agent does not invent an endpoint, a package, a status code, or a coverage number that the specs do not already name.

The experience of this repo split SDD into four kinds of document:

| Kind | Where | Role |
| --- | --- | --- |
| Generator specs | `specs/greenfield/` and `specs/frontend/` | These files are allowed to cause code. |
| Change playbooks | `specs/brownfield/NN-*.md` | One signed change after the first test gate is green. |
| Evaluation indexes | `specs/scenarios/` | They record what should be true. They do not create tasks or code. |
| Agent controls | `AGENTS.md`, `INSTRUCTIONS.md`, `ORCHESTRATION_MANIFEST.md`, `.cursor/rules/*.mdc`, `.cursor/skills/.../SKILL.md` | These tell the agent when to stop. They are not the product. |

The layout target is `.assets/SDD-Structure.txt`. That file maps the tree. It does not generate the app.

### What worked

- Gate 2 was a file, not a feeling. C# stayed locked until `GATE2_APPROVAL.txt` contained the line `[APPROVED: yitin]`. The file still has that one line. Swashbuckle and AngleSharp were authorized later by the operator message `[APPROVED: yitin] brownfield\*.md`, which the audit log records. The agent did not add further approval lines.
- Product, design, stack, and tests were separate files. A change to the API had a home (PRD + `openapi.yaml`). A change to a library had a home (`TECH_STACK.md` or a brownfield playbook). A vague idea had a home (`specs/scenarios/03-ambiguous.md`) and was not turned into a task.
- The first API build was small: `POST /api/v1/shorten` and `GET /short/{code}`. Swashbuckle, the path allowlist, and the AngleSharp check arrived as playbooks 01–03 after the first Gate 4 run was green (29 tests, 307/375 lines).
- The Razor UI is a second spec set and a second project. It does not reference `UrlShortener.Api`. The operator asked for both projects in one request after Gate 2, which is wider than the sentence in `AGENTS.md` that says not to generate `frontend/**` during the API stages. The UI still calls `POST /api/v1/shorten` only.
- Lineage was append-only JSON. Coverage was copied from coverlet JSON after a real `dotnet test`. The current Gate 4 result is **512 covered lines of 594** (`coverage_line_ratio` **0.861952861952862**) in `backend/TestResults/b1234c6f-ed1b-415b-b868-7d8f3dc579c1/coverage.json`. The frontend plan has no coverage percentage, so none was invented. The UI suite passed **22** tests on its own run.
- Stage 6 ran. The first `docker compose up --build` failed (`NETSDK1064`, AngleSharp missing) because `COPY . .` replaced the Linux restore with the Windows `obj` folder. `backend/UrlShortener.Api/.dockerignore` excludes `bin/` and `obj/`. The next build produced image `url-shortener-net-application:latest`. On that container: `POST /api/v1/shorten` returned **201** with short code `3QkkP`, `GET /short/3QkkP` returned **302**, `GET /docs` returned **200**, `GET /openapi.json` returned **200**, `GET /` returned HTML **404**, and a `longUrl` containing `<b>` returned **400**. Try-it-out in the browser returned **201** with short code `3QkkQ`.

### Tendency

SDD in this form tends toward small, named artifacts and hard stops.

- One behavior, one file role. A giant design doc was rejected.
- Order is visible in the filename (`01-`, `02-`) when sequence matters, and in the title (`PRD`, `SYSTEM_DESIGN`) when the role matters more than order.
- High-impact moves (a new `UrlShortener.Api.csproj` dependency, a SQL table change, lowering the 80% test bar) wait for a human signature. Low-impact repairs inside an approved playbook do not.
- Ambiguity is written down as a decision (analytics option C: keep 302, no click column, no stats API) instead of being implemented as a guess.
- The agent is governed by files it must re-read (`AGENTS.md`, rules), not by chat memory.
- The risk that grows with SDD is drift: a scenario Outputs section, a README, or an audit sentence that no longer matches the workspace. Gate 6 fails when those claims are ahead of the files on disk.

### Technology the specs actually bound

**Backend.** .NET SDK 10.0.404 (`global.json`), ASP.NET Core on `net10.0`, namespace `UrlShortener.Api`, project `backend/UrlShortener.Api`. EF Core **9.0.0** and Pomelo.EntityFrameworkCore.MySql **9.0.0**, because NuGet had no Pomelo build for EF Core 10 on the day of the build. MySQL 8 (utf8mb4, InnoDB). Tests use SQLite in memory, xUnit, and `WebApplicationFactory`. Coverlet line coverage of assembly `UrlShortener.Api` at least 0.80. Later, only after the brownfield signature: Swashbuckle.AspNetCore **11.0.1**, AngleSharp **1.11.0**. Not in v1: Redis, EF Core migrations, an authentication library, JWT, rate limiting, Safe Browsing, custom aliases, click APIs, a metrics exporter.

**Contract.** `specs/contracts/openapi.yaml`. Same paths and status codes as the PRD. 201 JSON on create, 302 (never 301) on redirect, HTML 404 when a code is missing or expired, JSON `{status, error, message, shortCode}` on 400 and 503. `APP_ENV` wins over `ASPNETCORE_ENVIRONMENT` (`dev` default, `prod`, `test`).

**Frontend (separate project).** .NET 10 Razor Pages, Kestrel on port **5173**, `HttpClient` on the server. No React, no Node toolchain, no UI kit, no YARP. The browser talks to the UI origin. The UI process forwards `/api` to `http://localhost:8080`. The page calls `POST /api/v1/shorten` only. Opening a short link is a browser navigation to the absolute `shortUrl`.

**Evidence files (not markdown).** `GATE2_APPROVAL.txt`, `SDLC_AUDIT_LOG.json`, `SDLC_METRICS.json`, the coverlet JSON named above.

### Measurements copied on 2026-12-05

| Field | Value | Meaning |
| --- | --- | --- |
| API tests | 57 passed, 0 failed, 0 skipped | Gate 4 command from `backend/` after playbooks 01–03 |
| UI tests | 22 passed | `dotnet test` on `UrlShortener.Web.Tests`. No coverage gate |
| `coverage_line_ratio` | 0.861952861952862 | 512 / 594 lines in the coverlet JSON. Supersedes 307 / 375 |
| `retry_rollback_frequency` | 3 | Gate 4 fallbacks that actually failed, then were fixed. Includes the SQLite seed, the cleanup timer, and the docs-route run |
| `syntax_failures` | 6 | Compile failures across the build, counted in `SDLC_METRICS.json` |
| `compiled_ok` | 4 | The four projects in `UrlShortener.sln` build |
| `mttr_ms` | null | Repair loops were not timed |
| `stage1_epoch_ms` | 1796490300000 | Requirements audit entry `2026-12-05T17:05:00Z` |
| `stage7_epoch_ms` | 1796495577617 | Release measurement `2026-12-05T18:32:57Z` |
| `end_to_end_latency_ms` | 5277617 | `stage7` minus `stage1`. That is about 88 minutes of the build, not an HTTP request |

Restore still warns on MySqlConnector 2.4.0 (NU1902, moderate, GHSA-473q-m89c-ghf8) and, in the test project, SQLitePCLRaw.lib.e_sqlite3 2.1.10 (NU1903, high, GHSA-2m69-gcr7-jv3q). Both are transitive. They were left in place. Forcing a newer MySqlConnector was not on the allow-list and might break Pomelo 9.0.0.

## 2. Every markdown file — key points

### Root

#### `README.md`

How to start, stop, and restart the API and the Razor UI from the repo root in PowerShell. Compose (`docker compose up --build -d`, `stop`, `start`, `restart`) and `dotnet run` on port 8080 are alternate API processes. The dev `dotnet run` needs MySQL on `localhost:3306`. Compose MySQL is not published on that port. The UI is `dotnet run` on port 5173, stopped with Ctrl+C or by the listener on that port. While Compose owns 8080, stop it with `docker compose stop`. Points at the spec folders, `GATE2_APPROVAL.txt`, and the lineage files. States the limits: lab passwords, sequential Base62, public create, no click API.

**Consideration.** A README that claims a test count, a coverage ratio, or a running container must be updated only after that command was run. The start/stop section is operational. It is not a second contract.

#### `AGENTS.md`

The halt document the agent reads first. Lists which spec has which role. Gate 2 lock on `backend/**/*.cs`, both `csproj` files, and Razor sources. Stage order 3A schema, 3B Base62, 3C the ASP.NET Core API, then tests. High-impact stop. Out-of-v1 list. The Razor UI is a separate pass and must not be generated during the API stages unless the operator asks for it. Names the opt-in skill.

**Consideration.** If this file and a playbook disagree, stop and re-plan. Do not pick the more complete one in code. The operator request to build both projects did not change the rule for the next chat.

### `specs/greenfield/`

These files generate the first backend.

#### `PRD.md`

The product. `POST /api/v1/shorten` returns 201 with `longUrl`, `shortUrl`, `shortCode`, `expiresAt`. Idempotent for an active exact long URL; a different `ttlInDays` on that request is ignored. Expired rows are not reused. `GET /short/{shortCode}` is 302, never 301. Missing or expired is HTML 404. TTL default 730 days; allowed range 1..3650; 365 is an example, not the default. Self-loop and script payloads are 400. Codes are plain Base62 of the numeric id and can be guessed. No auth. The Razor app is out of this PRD.

**Consideration.** Every functional requirement must name an API that also appears in `openapi.yaml` (Gate 1).

#### `SYSTEM_DESIGN.md`

Single instance, about 100 reads per write, no cache. Write path: validate, find active row by full long URL, else insert, then encode the database id. Table `url_mappings`. `id` starts at 56800235 so the first codes are at least 5 characters. The measured first code on the Compose stack was `3QkkP`. `long_url` is not unique, because an expired URL may be shortened again. Prefix index on `long_url(255)`; the service still compares the full string. Base62 alphabet `0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ`. Error matrix: 400 JSON, 404 HTML, 503 JSON. Swagger, the allowlist, and AngleSharp are named as later playbooks, not this design.

**Consideration.** EF Core must not invent the `AUTO_INCREMENT` seed. `schema.sql` is the source. Dev runs that script and continues when the database or table already exists. Prod does not run it and refuses to serve if the columns are missing. Tests use SQLite. `EnsureCreated` is allowed only then. SQLite does not honor the MySQL seed, so the fixture sets `sqlite_sequence` to 56800234 after enabling `Sqlite:Autoincrement`.

#### `TECH_STACK.md`

The only allowed backend toolchain and the settings shape. Versions, dependency allow-list, profiles (`dev` MySQL with `SslMode=None`, `prod` with `SslMode=Preferred` and no schema apply, `test` SQLite), and environment names for hosts and secrets. Lab defaults belong here and in `appsettings.json`. Production must inject real environment values. `Swashbuckle.AspNetCore` 11.0.1 and `AngleSharp` 1.11.0 are on the list because the brownfield signature covers playbooks 01 and 03. The Razor UI is pointed at `specs/frontend/` and is not a `ProjectReference` of the API.

**Consideration.** A dependency that is not on this list is high impact even if a playbook describes it. The playbook still waits for a signature before `UrlShortener.Api.csproj` changes. coverlet.collector 6.0.4 writes JSON and does not fail the process from `Threshold`. The test project target `EnforceApiLineCoverage` fails `dotnet test` when the line ratio is under 0.80.

#### `TESTING_PLAN.md`

Named test classes and the cases they must cover: Base62 round trip and the 56800235 length pivot, service idempotency and TTL and self-loop, cleanup job, API tests for 201, 302, 400, 404 HTML. Command, from `backend/`:

```powershell
dotnet test UrlShortener.Api.Tests/UrlShortener.Api.Tests.csproj --collect:"XPlat Code Coverage" --settings UrlShortener.Api.Tests/coverlet.runsettings --results-directory TestResults
```

`--collect:"XPlat Code Coverage"` is required so the JSON is written. Line ratio at least 0.80 of `UrlShortener.Api`. No `[Fact(Skip = …)]` or `[Theory(Skip = …)]`. Max 3 repair retries, then Safe-Stop. Parameterized EF Core only. Docker image build may skip tests; the Gate 4 run may not.

**Consideration.** Do not add a case by weakening another. Do not report a ratio that is not covered lines divided by coverable lines in that run's `coverage.json`.

#### `INSTRUCTIONS.md`

How the agent logs work. `SDLC_AUDIT_LOG.json` is an append-only array. Each entry has a stage, an action, a governing markdown path, and the SHA-256 of that file. `n/a` is not allowed when the file exists. `SDLC_METRICS.json` copies real measurements. Secrets are named, not copied. No concatenated SQL. No test bypass. Do not generate `frontend/**` from these instructions.

**Consideration.** Do not rewrite the whole JSON with a tool that reorders keys. Append. If an old entry contains a secret, redact the value and append a note that does not repeat it.

#### `ORCHESTRATION_MANIFEST.md`

The state machine. Stages 1 requirements, 2 architecture, Gate 2 human signature, 3 implementation (3A, 3B, 3C together), 4–5 tests and compliance, 6 containers, 7 release. A product or design change mid-run returns to Stage 1. High-impact list versus low-impact list. After Gate 4, brownfield is one playbook at a time.

**Consideration.** Stage 6 files (`Dockerfile`, compose) may exist before an image is built. Do not claim the image or a healthy stack unless that command's result is in the audit log. This build's release entry is the `2026-12-05T18:32:57Z` `RELEASE` record.

### `specs/domain/`

#### `glossary.md`

Shared words for the API and the Razor UI: long URL, short code, short URL, mapping, active mapping, TTL, expiry, idempotent create, redirect, self-loop, Base62. Paths and status codes stay in the PRD and OpenAPI.

**Consideration.** UI copy and C# names should use these words. Do not invent a second term for the same field (for example "slug" versus short code).

### `specs/brownfield/`

One playbook per change, after Gate 4. All four were applied on 2026-12-05 under the operator signature for `brownfield\*.md`.

#### `01-add-swagger.md`

Swashbuckle.AspNetCore 11.0.1. UI at `/docs`, spec at `/openapi.json`. Title **URL Shortener API**, version `0.1.0`, server URL from `APP_BASE_URL`. Publishes `POST /api/v1/shorten` with 201, 400, and 503. `GET /short/{shortCode}` stays hidden. No ReDoc. No Bearer scheme. `DOCS_ENABLED` defaults to on in `dev` and `test`, off in `prod`, unless the variable is set. Compose sets it true. Does not change status codes or the schema.

**Consideration.** Runtime Swagger must not become a second contract. `openapi.yaml` remains the written one. Swashbuckle's route template must contain `{documentName}`, so `/openapi.json` is produced by `ISwaggerProvider` rather than `UseSwagger` alone.

#### `02-legal-paths.md`

Allowlist: `POST /api/v1/shorten`, `GET /short/{Base62 of length 1..10}`, and, only while docs are enabled, `GET /docs`, `GET /docs/…`, and `GET /openapi.json`. Everything else is the same HTML 404, including `GET /`, `GET /b9K2x1`, and `GET /api/v1/shorten`. No new dependency. `/metrics` and `/health` are not allowlisted. `LegalPathMiddleware` runs before endpoint routing and before the HTML check.

**Consideration.** Greenfield HTML 404 was only for a missing or expired code. The fence around `/`, old paths, and GET-on-create is this playbook, not the first build. `/docs` without a trailing slash must still load the UI assets. The page sets `<base href="/docs/">`.

#### `03-security-html.md`

Demo of a public API. No users, JWT, login page, or authentication package. AngleSharp 1.11.0 detects elements in `longUrl` on `POST /api/v1/shorten`. A finding throws `SanitizationException`. The existing handler returns 400 JSON whose message is `longUrl failed HTML sanitization`. A plain `https://` URL still returns 201. The middleware rewinds the body so the endpoint can read it. It runs after the allowlist, so an illegal URL stays HTML 404.

**Consideration.** Reject the value. Do not silently strip tags. Ignore the `html`, `head`, and `body` elements AngleSharp always wraps around a fragment, or every URL looks unsafe.

#### `04-refine.md`

Docs and measured lineage. `README.md` describes the .NET service and UI, including start and stop. `SDLC_METRICS.json` and both scenario Outputs sections were filled from the Gate 4 JSON and the Compose run. `click_count`, a stats API, and a metrics-exporter package stay halted.

**Consideration.** A docs pass still includes an honest container attempt. A failed image build is a result. This one was repaired with `.dockerignore` and then the stack answered.

### `specs/scenarios/`

Evaluation indexes. They do not generate code.

#### `01-greenfield.md`

The path from requirements to Gate 4: which spec, which test class, which command. Outputs list the API, the tests, the Razor projects, the coverlet file `b1234c6f-ed1b-415b-b868-7d8f3dc579c1`, 512/594, and the Compose result `3QkkP` / **302**.

**Consideration.** Leaving the earlier 307/375 run in this file fails Gate 6 after the playbooks added code.

#### `02-brownfield.md`

Table of the four playbooks, the modules they touch, and the API or data effect. Outputs name `ApiDocs.cs`, `LegalPaths.cs`, `LegalPathMiddleware.cs`, `HtmlSanitizer.cs`, and `SanitizeMiddleware.cs`, plus the live status codes from the container. No schema change. No metrics exporter.

**Consideration.** Do not add a fifth row here until a playbook file and a signature exist.

#### `03-ambiguous.md`

Decision log, not a backlog. Analytics pick C. Reliability is TTL, cleanup, 503, and SQLite versus MySQL, not multi-AZ. Orchestration is files and a Cursor agent, not a graph runtime inside ASP.NET Core. Create stays public. A click column was considered and halted. If playbook 03 is signed, the API stays public and AngleSharp runs at the edge.

**Consideration.** An option table without a v1 pick will be implemented as whichever option the agent likes. Write the pick.

### `specs/frontend/`

#### `PRD.md`

One screen. Paste an http(s) URL, optional lifetime, copy, open. Blank lifetime omits `ttlInDays`. Placeholder 365 is not submitted. 201 always shows "Short link ready," including when the API reused an active mapping. 400 and 503 show the JSON message. Network or HTML bodies use a fixed sentence, not a dump of HTML. Open is a browser navigation to the absolute short URL, not a proxied `GET /short`. Three steps teach the API. The note under them is: "Codes are plain Base62. Lifetime defaults to two years when omitted."

**Consideration.** The client must not add a stats call, an auth header, or a second error shape. An empty form field can bind as null. `ShortenClient` treats that as an empty string and returns the validation message.

#### `DESIGN.md`

Editorial layout, not a dashboard. Paper and ink tokens, Fraunces and Source Sans 3, brass as the only filled action color. Hero photo beside the form from 960px up, above the form below that. Result card hidden until the first 201. Four local WebP photographs with required alt text. Unknown client routes reuse the wordmark and one sentence with a link home. The unknown-route page does not say "Link not found" and does not show a photo. Expiry is rendered as an invariant UTC label plus a `<time>` element the page script can localize.

**Consideration.** Do not hotlink images or swap in icons. A broken image still leaves the step heading and sentence. Static files are served from `wwwroot` at `/assets`, `/fonts`, `/styles.css`, and `/app.js`.

#### `TECH_STACK.md`

The only frontend toolchain. Allow-list is the shared framework (`Microsoft.NET.Sdk.Web`) plus, in the test project, the test SDK, xUnit, the Visual Studio runner, and `Microsoft.AspNetCore.Mvc.Testing`. No component library, CSS framework, bundler, chart package, analytics SDK, or YARP. `wwwroot/app.js` is clipboard copy only. Fonts are woff2 files in `wwwroot/fonts/`. `API_ORIGIN` defaults to `http://localhost:8080`. Editing frontend files does not unlock `UrlShortener.Api.csproj`.

**Consideration.** A small extra library (a component kit, YARP, a second HTTP stack) is a spec change, not a convenience.

#### `TESTING_PLAN.md`

`dotnet test` from `frontend/` on `UrlShortener.Web.Tests`. The host swaps `HttpMessageHandler`. Do not start the API. Cases: omit ttl when blank, send 365 when typed, local validation with no HTTP call, 201 body, second 201 still "Short link ready," 400 message kept with the typed URL, 503 message, network failure, HTML body, first paint with the four alt strings, static files, and the quiet 404. Building `UrlShortener.Web` must succeed without calling the API. No coverage percentage.

**Consideration.** Do not invent a frontend coverage gate to mirror coverlet.

### `.cursor/rules/`

Markdown with YAML frontmatter. The extension is `.mdc`.

#### `00-lifecycle.mdc`

`alwaysApply`. Short form of `AGENTS.md` and `INSTRUCTIONS.md`: Gate 2, stage order, three retries, no invented coverage, no frontend source during the API stages.

**Consideration.** This file is in force on every chat. A playbook cannot quietly override it.

#### `10-backend-dotnet.mdc`

Applies only to `backend/**`. Restates .NET 10, EF Core 9.0.0, Pomelo 9.0.0, the signed Swashbuckle and AngleSharp packages, schema seed, 302, HTML 404, records for DTOs, and parameterized EF Core.

**Consideration.** Globs mean a frontend edit does not load this contract. Do not rely on it to block a root-level compose change; `AGENTS.md` still applies.

#### `20-frontend-dotnet.mdc`

Applies to Razor, CSS, and JS under `frontend/`. The client calls only `POST /api/v1/shorten`. Do not fetch the redirect. Do not add a CORS change to the API from this rule. Pictures and the success sentence match `DESIGN.md` and the frontend PRD.

**Consideration.** The rule is a pointer. The numbers and sentences live in the specs, not only here.

### Skill

#### `.cursor/skills/url-shortener-sdlc/SKILL.md`

Opt-in checklist (`disable-model-invocation`). When attached, the agent re-reads `AGENTS.md`, the greenfield instructions, the four generator specs, and the OpenAPI file, then obeys Gate 2 and the stage order. It does not create the Razor UI.

**Consideration.** The skill is not a second product spec. If it and `PRD.md` diverge, `PRD.md` wins and the skill should be corrected.

### Not markdown, but part of the same tree

#### `specs/contracts/openapi.yaml`

Machine-readable contract. SDD in this repo treats it as equal to the PRD for paths and status codes. Prose that disagrees with it is a defect. Interactive docs are a brownfield playbook. The YAML file stays the written contract after Swashbuckle is on.

#### `UrlShortener.sln`

Four projects: `UrlShortener.Api`, `UrlShortener.Api.Tests`, `UrlShortener.Web`, `UrlShortener.Web.Tests`.

## 3. Important considerations

1. Separate files that generate code from files that only judge it.
2. Put the human gate in a file the agent can read, with a fixed line format, before any functional source. The agent does not write that line.
3. One public contract. Swashbuckle follows it and hides the redirect.
4. Name dependencies. An unlisted library is a stop, not an install. EF Core 9 with Pomelo 9 on `net10.0` is the recorded pin, not a license to jump to the next EF major.
5. Record ambiguous phrases as a pick plus a risk. Do not emit tasks.
6. Change a running system one playbook at a time, after tests are green.
7. Copy measurements. Do not estimate coverage, latency, or a claim that the image built. `end_to_end_latency_ms` in the metrics file is the span between two audit timestamps.
8. Keep secrets in configuration and the environment. Lineage names `DB_PASSWORD`. The lab default `Tiger` stays in `appsettings.json`, `TECH_STACK.md`, and Compose.
9. Keep agent instructions shorter than the product spec, and point at it.
10. When a spec changes mid-run, go back to requirements. Do not patch around a new API inside the old design.

## 4. Naming conventions here, and how other projects name the same ideas

This repo uses role names in `ALL_CAPS` for the first build, and numbered kebab-case when order matters.

| File | What it holds |
| --- | --- |
| `PRD.md` | What the user and the API do |
| `SYSTEM_DESIGN.md` | Components, schema, encoding, errors |
| `TECH_STACK.md` | Versions and the dependency allow-list |
| `TESTING_PLAN.md` | Cases and the command |
| `INSTRUCTIONS.md` | How the agent logs and what it must not do |
| `ORCHESTRATION_MANIFEST.md` | Stages and gates |
| `DESIGN.md` | Visual spec (frontend only; there is no second `SYSTEM_DESIGN` for the Razor UI) |
| `glossary.md` | Shared language, lowercase because it is a reference, not a gate |
| `01-add-swagger.md` | Sequence plus the change |
| `03-security-html.md` | Public routes and HTML rejection. The name is not `03-security-jsoup.md` |
| `01-greenfield.md` | Sequence plus the scenario |
| `00-lifecycle.mdc` | Load order of agent rules |
| `AGENTS.md` | Entry point at the repo root |
| `SKILL.md` | Entry point inside one skill folder |
| `SDD-Summary-Report.md` | This evaluation. It does not generate code |

Variations used by other well-known documentation practices. These are naming habits, not a requirement to rename this repo.

### GitHub Spec Kit

`specs/<feature>/spec.md`, `plan.md`, `tasks.md`, sometimes `constitution.md`. "spec" is the product, "plan" is the design and stack, "tasks" is the ordered work. This repo splits that trio into `PRD`, `SYSTEM_DESIGN`, `TECH_STACK`, and the manifest instead of `tasks.md`. Playbooks are the closest thing to tasks, and they are written per change, not up front as a full task list.

### AWS Kiro-style specs

`.kiro/specs/<feature>/requirements.md`, `design.md`, `tasks.md`. `requirements.md` corresponds to `PRD.md`. `design.md` folds together what this repo keeps apart as `SYSTEM_DESIGN.md` and `TECH_STACK.md`. `tasks.md` is the piece this repo deliberately does not use for ambiguous work.

### BMAD and similar agile agent kits

`prd.md`, `architecture.md`, and one file per user story. Names are lowercase. Stories are the unit of work. This repo uses a playbook per change instead of a story file, and it keeps architecture in `SYSTEM_DESIGN.md` rather than `architecture.md`.

### arc42

Numbered sections in one book: `01_introduction_and_goals.md` through `12_glossary.md`. The numbers are the template, not the build order. This repo numbers only playbooks and scenarios. Glossary is a single unnumbered file. Quality goals and constraints live inside the PRD and the manifest instead of their own arc42 chapters.

### Architecture Decision Records (Nygard, MADR)

`docs/adr/0001-short-title.md` or `NNNN-title.md`. Each file is one decision, with context, choice, and consequences. This repo's `03-ambiguous.md` is one decision log for several phrases. A team that grows past a handful of decisions often switches to one ADR per decision. The approval line in `GATE2_APPROVAL.txt` is a signature, not an ADR.

### Diátaxis

Four folders: tutorials, how-to, reference, explanation. `README.md` here is the how-to. `TECH_STACK.md` and `openapi.yaml` are reference. `SYSTEM_DESIGN.md` is explanation plus reference. There is no tutorial folder. SDD projects often skip tutorials until a human audience exists outside the agent.

### C4

Context, container, component, code. Some repos use `c4-context.md`, `c4-container.md`, and so on. This system's container picture is the flow in `SYSTEM_DESIGN.md`. A larger system would outgrow that and split C4 levels into their own files.

### OpenAPI-first and AsyncAPI-first

The YAML file is the spec. Markdown is optional narrative. This repo is dual: `PRD.md` and `openapi.yaml` must match. Teams that trust only the YAML drop the PRD and generate docs from the contract. That loses the idempotency and TTL rules that do not fit a schema cleanly, which is why this project kept both.

### RFC-style

`rfcs/0000-template.md` with a number allocated before the work. Heavier than a playbook. Useful when many teams review one change. This repo's brownfield numbers are local order, not a global RFC id.

### One design doc

`docs/design/<feature>.md` holds problem, goals, API, and rollout. Fast for a single author. It is what this project moved away from: the agent then has to guess which section is binding.

### Agent entrypoints (2025–2026 practice)

`AGENTS.md` at the root, sometimes `CLAUDE.md` or a vendor skill file named `SKILL.md`. Cursor rules use `.mdc` and YAML frontmatter (`description`, `globs`, `alwaysApply`) instead of `.md`. The frontmatter is the difference: `.md` is for humans and generators, `.mdc` is for the editor to load on a glob.

### What to keep stable in this repo

Do not rename `PRD.md` to `spec.md` or `requirements.md` without a re-plan. The gates cite these paths. A new playbook should be the next number and a kebab-case verb phrase (`05-short-name.md`). A new decision that is not a task belongs in `specs/scenarios/`, not in a new `tasks.md`. Do not rename `03-security-html.md` to match the Java `03-security-jsoup.md`. The dependency here is AngleSharp.

## 5. Common issues and what to do

| Issue | What to do |
| --- | --- |
| The agent starts writing C# before anyone has approved the design. | Refuse until `GATE2_APPROVAL.txt` has a line `[APPROVED: ...]`. Specs, rules, Docker files, `global.json`, and the solution file may exist before that line. Functional `backend/**/*.cs`, `*.csproj`, and Razor sources may not. The agent must not write the approval line. |
| A new library is small and not on the `TECH_STACK` allow-list. | Stop. Write or open a playbook and wait for a new signature. Do not add the package first and document it later. Swashbuckle and AngleSharp waited for `[APPROVED: yitin] brownfield\*.md`. |
| NuGet has no Pomelo build for EF Core 10. | Keep `net10.0` with EF Core 9.0.0 and Pomelo.EntityFrameworkCore.MySql 9.0.0, as `TECH_STACK.md` records. Do not switch to an unlisted provider to chase a newer EF major. |
| A vague request such as "add analytics" has no API and no column. | Record options and one v1 pick in `specs/scenarios/03-ambiguous.md`. Do not add a task list. Schema and new public APIs stay halted until a signature. This project's pick was C: keep 302, no counter. |
| Scenario Outputs or the README quote the first coverlet ratio after later playbooks added code. | Re-read the newest `coverage.json` after the Gate 4 command. Divide covered lines by coverable lines. The current file is `b1234c6f-ed1b-415b-b868-7d8f3dc579c1` (512/594). Do not leave 307/375 in place. If the JSON is missing, run the tests. Do not invent the ratio. |
| `dotnet test` exits 0 while line coverage is under 80%. | coverlet.collector 6.0.4 does not apply `Threshold` to the process exit code. Keep `--collect:"XPlat Code Coverage"` and the `EnforceApiLineCoverage` target. Do not remove the threshold from `coverlet.runsettings`. |
| The audit log contains a database password or other secret. | Redact the value in place. Name `DB_PASSWORD` only. Append a compliance note that does not repeat the value. Lab defaults stay in `appsettings.json`, `TECH_STACK.md`, and `docker-compose.yml`. |
| Rewriting `SDLC_AUDIT_LOG.json` with a pretty-printer reorders keys and reformats history. | Append with a precise edit before the closing bracket. Do not round-trip the whole file through a JSON converter. |
| SQLite tests fail with `ON CONFLICT` on `sqlite_sequence`, or the first id is not 56800235. | `sqlite_sequence` has no primary key. Mark `Id` with `Sqlite:Autoincrement`. Delete the sequence row, then insert `seq` 56800234. Keep the in-memory connection open (`Mode=Memory;Cache=Shared`). Do not left-pad Base62. The public code is `Encode(id)`. |
| The hosted cleanup test fails only when coverlet is collecting. | Do not sleep a fixed 200 ms. Poll until the expired rows are gone or the deadline passes, then stop the service. |
| `dotnet run` of the API fails because MySQL refuses the connection. | The dev profile reads `DB_HOST`, `DB_PORT`, `DB_USER`, and `DB_PASSWORD` (lab default `Tiger`) and applies `schema.sql`. Compose does not publish MySQL on host port 3306. A local `dotnet run` needs a MySQL already listening on localhost. Do not put the password in the audit log. |
| Docker publish fails with `NETSDK1064` for AngleSharp or another package that restore just fetched. | The image `COPY . .` replaced `/src/obj` with the Windows `obj` folder. Keep `bin/` and `obj/` in `backend/UrlShortener.Api/.dockerignore`. Do not claim the image until `docker compose up --build` exits 0 and a request is answered. |
| Compose and `dotnet run` both need port 8080. | Run one API. Stop Compose with `docker compose stop`. Do not `Stop-Process` the listeners named `wslrelay` or `com.docker.backend` while Compose is the intended server. |
| `/docs` is 301 or the Swagger page has a title and a blank catalog. | Serve `/openapi.json` from `ISwaggerProvider`, because the Swashbuckle template requires `{documentName}`. Rewrite `GET /docs` to the UI index and set `<base href="/docs/">` so `swagger-ui-bundle.js` loads from `/docs/`. Legal paths must allow that prefix while docs are enabled. |
| Swagger, AngleSharp, or the allowlist changes a status code or the JSON shape. | The playbooks forbid that. Redirect stays 302 and hidden from the OpenAPI document. HTML in `longUrl` is still 400 JSON. Illegal paths stay HTML 404. `LegalPathMiddleware` runs before `SanitizeMiddleware`. |
| The Razor UI is generated during the API stages, or the client adds an endpoint. | `AGENTS.md` still forbids `frontend/**` during the API stages. Build the UI only when the operator asks, from `specs/frontend/`. The client calls `POST /api/v1/shorten` only. A blank lifetime omits `ttlInDays`. Open uses the absolute short URL. |
| An empty form post returns HTTP 500. | Razor can bind an empty text field as null. Validate `longUrl ?? ""` and return the field in the error outcome. Do not throw from `Trim`. |
| Two specs disagree (PRD says 302, a note says 301, Swagger shows the redirect path). | Re-plan to Stage 1 if `PRD.md` or `SYSTEM_DESIGN.md` changed. Otherwise treat `openapi.yaml` and the PRD as the contract and fix the drift before more code. Do not keep both behaviors. |
| Gate 4 is green and someone starts a click column, a stats API, and a metrics exporter in the same turn. | One brownfield playbook. Those three are still halted. Finish the signed playbook, run the Gate 4 command, append the log, then stop. |

## 6. Short reading order

| If you want | Read |
| --- | --- |
| A first look | `AGENTS.md`, then `README.md`, then this file |
| Why the API is shaped | `specs/greenfield/PRD.md` and `specs/contracts/openapi.yaml` |
| Why the table is shaped | `specs/greenfield/SYSTEM_DESIGN.md` |
| What may be installed | `specs/greenfield/TECH_STACK.md` and `specs/frontend/TECH_STACK.md` |
| What "done" means | The two `TESTING_PLAN.md` files and `ORCHESTRATION_MANIFEST.md` |
| What was refused | `specs/scenarios/03-ambiguous.md` |
| What changed later | `specs/brownfield/01` through `04` |
| What the agent must log | `specs/greenfield/INSTRUCTIONS.md` |
| How to start and stop | `README.md`, section "Start and stop" |
