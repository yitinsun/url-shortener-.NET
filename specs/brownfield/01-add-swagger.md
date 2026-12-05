# 01 — OpenAPI docs (Swashbuckle)

Brownfield playbook. Run only after Gate 4 is green. This playbook turns on documentation routes that greenfield left off. It does not change status codes, the schema, or redirect behavior. The written contract stays `specs/contracts/openapi.yaml`.

`Swashbuckle.AspNetCore` is outside `TECH_STACK.md`. Wait for a new human signature before editing `UrlShortener.Api.csproj`. Do not add a second OpenAPI UI package.

Paths are `/docs` and `/openapi.json` (not the Swashbuckle defaults `/swagger` and `/swagger/v1/swagger.json`).

| Item | Value |
|:-----|:------|
| Project | `backend/UrlShortener.Api` |
| Runtime | .NET 10, ASP.NET Core |
| Namespace | `UrlShortener.Api` |
| JSON API | `POST /api/v1/shorten` |
| Redirect | `GET /short/{shortCode}` → **302** (hide from the schema) |

After enablement: `http://localhost:8080/docs` and `http://localhost:8080/openapi.json`.

## 1. App flags

In `dev` and `test`, map:

* Swagger UI at `/docs`
* OpenAPI JSON at `/openapi.json`
* No ReDoc route

Both doc routes honor `DOCS_ENABLED` (default `true` in dev, `false` in prod). When the flag is false, leave both routes unmapped.

Document title **URL Shortener API**, version `0.1.0`, and a server URL from `APP_BASE_URL`. That setup is documentation only.

Do not add a Bearer or JWT security scheme. The create API stays public.

## 2. Schema contents

`POST /api/v1/shorten` is in the schema with **201**, **400**, and **503**, matching `openapi.yaml`. The response models are the records in `Web/ShortenDtos.cs` (`ShortenRequest`, `ShortenResponse`, `ErrorResponse`).

`GET /short/{shortCode}` is excluded from the document.

## 3. What this playbook does not do

- No authentication library in this change (`03-security-html.md` is separate).
- No schema change.
- No replacement for `Web/UrlShortenerApiTests.cs`.

## 4. Smoke check

1. Start the API on port 8080 with docs enabled.
2. `GET /docs` shows **URL Shortener API** `0.1.0`.
3. The catalog lists `POST /api/v1/shorten` and omits `GET /short/{shortCode}`.
4. Try-it-out with a valid `https://…` URL returns **201**.
5. `GET /openapi.json` is OpenAPI 3 JSON.
6. The `dotnet test` command from `TESTING_PLAN.md`, run in `backend/`, stays green.
