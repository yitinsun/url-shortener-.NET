# Greenfield scenario

**Intent:** build the URL shortener API from specs. This file is an evaluation index. It does not generate code.

**Decomposition**

1. Requirements → `specs/greenfield/PRD.md` and `specs/contracts/openapi.yaml` (Gate 1: named APIs, .NET 10, MySQL 8, Base62).
2. Architecture → `SYSTEM_DESIGN.md`, `TECH_STACK.md` (Gate 2: a human line `[APPROVED: …]` in `GATE2_APPROVAL.txt`).
3. Implementation in parallel, after approval (Gate 3 sync):
   - **3A** `backend/UrlShortener.Api/Data/schema.sql`
   - **3B** `UrlShortener.Api.Encoding.Base62` + unit tests
   - **3C** `UrlShortener.Api.csproj`, EF Core, endpoints, exception handlers
4. Tests / compliance (Gate 4): the `dotnet test` command in `TESTING_PLAN.md`, from `backend/`, line coverage ≥ 80%, bound parameters, no skipped tests.

**Orchestration path:** Stages 1→2→HITL→3A/3B/3C→4, as in `specs/greenfield/ORCHESTRATION_MANIFEST.md`.

**Validation (when Stage 4 runs):** `Base62Tests`, `UrlShortenerServiceTests`, `ExpiredMappingCleanupTests`, `UrlShortenerApiTests`. Command: the Gate 4 `dotnet test` command on .NET 10 from `backend/`.

**Outputs present in the workspace:**

- `backend/UrlShortener.Api` (schema, Base62, EF Core, endpoints) and `backend/UrlShortener.Api.Tests`.
- `frontend/UrlShortener.Web` and `frontend/UrlShortener.Web.Tests` (22 tests passed in the earlier UI run).
- Gate 4 on 2026-12-05: 57 passed, 0 failed. Coverlet file `backend/TestResults/b1234c6f-ed1b-415b-b868-7d8f3dc579c1/coverage.json` reports 512 covered lines of 594 (`coverage_line_ratio` 0.861952861952862).
- Image `url-shortener-net-application:latest` from `docker compose up --build`. On that container, `POST /api/v1/shorten` returned **201** with short code `3QkkP`, and `GET /short/3QkkP` returned **302**.

Policy: `specs/greenfield/ORCHESTRATION_MANIFEST.md`.
