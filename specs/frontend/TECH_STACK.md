# Frontend technology stack

This is the only allowed toolchain for `frontend/`. It is not a `ProjectReference` of `UrlShortener.Api.csproj`.

## 1. Versions

* **SDK:** .NET SDK 10.0.404
* **Target framework:** `net10.0`
* **UI:** ASP.NET Core Razor Pages
* **Server:** Kestrel, dev port **5173**
* **HTTP client:** `HttpClient`, used by the UI process to call the API
* **Tests:** xUnit and `WebApplicationFactory<Program>`

Project: `frontend/UrlShortener.Web/UrlShortener.Web.csproj`.

## 2. Dependency allow-list

Runtime:

* Framework reference `Microsoft.NET.Sdk.Web` (Razor Pages and `HttpClient` are in the shared framework)

Test project `frontend/UrlShortener.Web.Tests` only:

* `Microsoft.NET.Test.Sdk`
* `xunit`
* `xunit.runner.visualstudio`
* `Microsoft.AspNetCore.Mvc.Testing`

Do not add a component library, CSS framework, a JavaScript bundler, a chart package, an analytics SDK, YARP, or a second HTTP client. The browser does not run React. `wwwroot/app.js` is clipboard copy only.

Fonts are files in `wwwroot/fonts/` (Fraunces and Source Sans 3, woff2) so the page does not depend on a third-party stylesheet at runtime.

## 3. Dev server and the API

The browser talks to the UI origin on port **5173**. The UI process forwards `/api` to the API port so v1 does not need a CORS change in `backend/`.

* Dev server port **5173**.
* Forward `/api` → `http://localhost:8080` with `HttpClient`. No YARP package.
* Server-side calls use `API_ORIGIN`, default `http://localhost:8080`.

`UrlShortener.Web.ShortenClient` is the only type that knows the path, the JSON fields, and the status codes. Razor pages do not assemble the URL string themselves.

The short URL in the **201** body is absolute (`http://localhost:8080/short/...` by default). **Open short link** uses that absolute URL. Do not forward `GET /short/**` through the UI; the redirect must be served by the API.

Do not hardcode a production secret. There is no auth header.

## 4. Layout when the app is generated

```text
frontend/
├── UrlShortener.Web/
│   ├── UrlShortener.Web.csproj
│   ├── Program.cs
│   ├── ShortenClient.cs
│   ├── Pages/
│   │   ├── Index.cshtml
│   │   └── NotFound.cshtml
│   └── wwwroot/
│       ├── app.js
│       ├── styles.css
│       ├── fonts/
│       └── assets/
│           ├── hero-desk.webp
│           ├── step-paste.webp
│           ├── step-code.webp
│           └── step-open.webp
└── UrlShortener.Web.Tests/
    └── UrlShortener.Web.Tests.csproj
```

## 5. Backend gate

Editing these frontend files does not unlock `UrlShortener.Api.csproj` or `backend/**/*.cs`. Gate 2 in `AGENTS.md` still applies to the API.
