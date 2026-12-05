# 03 — Public routes and HTML rejection

Brownfield playbook. Run after `02-legal-paths.md`. This is a **demo of a public API**, not product login. No users, JWT, or login page.

`AngleSharp` is outside `TECH_STACK.md`. Wait for a new human signature before editing `UrlShortener.Api.csproj`. Use AngleSharp only to detect tags. Do not add a second HTML parser.

The Java playbook this replaces added Spring Security (`permitAll`, CSRF off) and jsoup. The Python playbook used Beautiful Soup. Here the API already has no auth and no CSRF middleware. Keep it that way, and add the HTML check.

What it adds:

1. Confirmation that no authentication package is installed, so `POST /api/v1/shorten` needs no token and unknown paths still reach the legal-path middleware (HTML 404, not 401).
2. `SanitizeMiddleware` — AngleSharp rejects HTML or script in `longUrl`.
3. On a finding, throw `SanitizationException` and let the existing exception handler return the existing **400** JSON. Do not invent a second error shape.

The legal-path middleware stays the allowlist and runs **first**. This middleware runs after it, so illegal URLs still get HTML 404.

## Package

```xml
<PackageReference Include="AngleSharp" />
```

Do not add an auth library, OAuth client, or JWT library.

## Public access

`UrlShortener.Api` has no authentication middleware and no session cookie:

- `POST /api/v1/shorten` from `/docs` and from curl stays a plain JSON request.
- There is no form login, HTTP basic, or logout route.
- Documented routes and unknown paths are reachable without credentials.
- Unknown paths still hit the legal-path middleware.

Requiring a logged-in user is a later re-plan, not this demo.

## HTML detection

Buffer `POST` JSON so the endpoint can still read the body. Treat markup as unsafe. A plain `https://example.com/path` must pass.

Reject rather than silently clean. Apply only to `longUrl` on `POST /api/v1/shorten`.

Unsafe when AngleSharp finds any element in the value, including `script` and `img`.

## Tests

- Existing API tests still pass (nothing challenges POST for a token).
- `longUrl` containing HTML or `<script>` → **400** JSON whose message mentions sanitization or HTML.
- `HtmlSanitizer` unit tests: clean URL vs `<script>` / `<img>`.

## Files

| File | Role |
|:-----|:-----|
| `backend/UrlShortener.Api/UrlShortener.Api.csproj` | `AngleSharp` |
| `Web/HtmlSanitizer.cs` | `LooksUnsafe` |
| `Web/ApiErrors.cs` | `SanitizationException` mapped to 400 JSON |
| `Web/SanitizeMiddleware.cs` | middleware after the allowlist |
