# Setup notes

Setup, commands, test infrastructure and machine-specific gotchas. `CLAUDE.md` holds the rules
that apply to every change; this file holds the context you need once.

## Repo layout

| Path | Contents |
|------|----------|
| `database/*.sql` | Scripted schema of the live DB (`auth`, `admin`, `course`, `promotion`) |
| `spec/code-gen.convention.md` | **The codegen convention. Read it before adding a feature.** |
| `spec/feature-spec.template.md`, `spec/sample*.spec.md` | Per-feature spec template and worked examples |
| `spec/ui-sample-*.png` | Visual reference for list / view / add / edit pages — **style only, not content** |
| `src/CMS.API` | .NET 9 Web API — Dapper, no EF |
| `src/CMS.API.Tests` | xUnit + Moq |
| `src/CMS.NG` | Angular 20 standalone + PrimeNG 20 |

The schema is the source of truth: `database/*.sql` are scripted dumps of the live `CMS` database
on `.\SQLEXPRESS`, not migrations. Nothing in this repo creates or alters the database.

`global.json` pins the .NET SDK to 9.x (10.x is also installed on this machine).

## Commands

```powershell
# API — http://localhost:5000, Swagger UI at /swagger
cd src\CMS.API ; dotnet run

# Frontend — http://localhost:4200 (calls the API directly; there is no dev-server proxy)
cd src\CMS.NG ; npm start

# Tests (neither suite needs a database)
cd src ; dotnet test
cd src\CMS.NG ; npm test
```

`npm test` runs Karma + Jasmine (the Angular default). Keep it that way.

PDF export needs no extra setup: the Noto Sans TC fonts are committed as embedded resources
and the QuestPDF Community license is set in code (`Program.cs`). For layout iteration, use
the skipped dev-harness fact in `CMS.API.Tests/Documents/CoursePdfDocumentTests.cs` — it
renders a sample sheet to `%TEMP%` in seconds, no login required.

The API base URL comes from `@env` (`src/environments/`), never a proxy:
`environment.development.ts` → `http://localhost:5000/api`, `environment.ts` → `/api`.
Path aliases (`tsconfig.json`): `@env`, `@app/*`, `@core/*`, `@features/*`.

## Testing patterns

Backend tests come in two layers, both database-free: unit tests that mock `IAppRoleRepository`
and drive the controller directly, and endpoint tests that run the real pipeline (routing, model
binding, JSON, status codes) via `WebApplicationFactory` with the repositories swapped for mocks
(`CMS.API.Tests/Endpoints/AppRoleApiFactory.cs`). `Program.cs` ends with `public partial class
Program;` so the factory can reach it.

Frontend tests mock the data services with `jasmine.createSpyObj` and provide
`provideNoopAnimations()` (PrimeNG needs it). Service tests use `HttpTestingController`. List-page
tests must `sessionStorage.clear()` in `beforeEach` — the component reads persisted filters in its
field initializers, so leftover state leaks between specs.

## Verifying a change for real

Both servers run locally and the `CMS` database has live data, so verify against it rather than
stopping at green tests: start the API, exercise the endpoints, then screenshot the page. Clean up
any rows you create.

Two gotchas on this machine:

- PowerShell mangles non-ASCII request bodies unless you pass
  `[System.Text.Encoding]::UTF8.GetBytes(...)`.
- Headless Chrome only writes a screenshot when given its own `--user-data-dir`.
