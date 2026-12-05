# Brownfield scenario

**Intent:** change the running API after Gate 4 without skipping the dependency allow-list, tests, or error pages. This file is an evaluation index. The playbooks generate the changes.

**Decomposition:** one playbook → impact → code and tests → the Gate 4 `dotnet test` command from `backend/`. A new `UrlShortener.Api.csproj` dependency or a table change waits for a human signature.

| Order | Change | Playbook | Modules | API / data |
|:------|:-------|:---------|:--------|:-----------|
| 1 | OpenAPI UI | `01-add-swagger.md` | Swashbuckle, records already on the endpoint | `/docs`, `/openapi.json` |
| 2 | Allowlist and HTML 404 for illegal paths | `02-legal-paths.md` | legal-path middleware, `LegalPaths`, error page | Fence around the greenfield routes. Redirect stays `GET /short/{code}` |
| 3 | Public routes + HTML rejection | `03-security-html.md` | `HtmlSanitizer`, `SanitizeMiddleware` | 400 JSON if `longUrl` contains HTML. Routes stay public; no auth package |
| 4 | Docs and measured metrics | `04-refine.md` | README, audit log, scenario outputs | No schema |

**Orchestration path:** post–Gate 4, one playbook at a time. Greenfield already specifies `GET /short/{shortCode}`. Do not reopen that path as a second design.

**Validation:** after each playbook, the greenfield API tests still pass, plus the cases named in that playbook. Command remains the Gate 4 `dotnet test` command.

**Outputs:**

- Docs: `backend/UrlShortener.Api/Web/ApiDocs.cs`, Swashbuckle.AspNetCore 11.0.1, `/docs` and `/openapi.json`. A live `GET /docs` returned **200** HTML titled URL Shortener API 0.1.0. The catalog lists `POST /api/v1/shorten` and omits `GET /short/{shortCode}`. Try-it-out with `https://example.com/from-docs` returned **201** and short code `3QkkQ`.
- Allowlist: `Web/LegalPaths.cs` and `Web/LegalPathMiddleware.cs`. A live `GET /` and `GET /nope` returned HTML **404**. `GET /short/3QkkP` returned **302**.
- HTML rejection: AngleSharp 1.11.0, `Web/HtmlSanitizer.cs`, `Web/SanitizeMiddleware.cs`. A `longUrl` containing `<b>` returned **400** JSON whose message is `longUrl failed HTML sanitization`. No auth package.
- Docs pass: `README.md`, `SDLC_AUDIT_LOG.json`, `SDLC_METRICS.json`. Coverage after the brownfield Gate 4 run is 512/594.
