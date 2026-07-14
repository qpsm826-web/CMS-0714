# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What this is

A full-stack admin CMS generated from an **existing** SQL Server database. The schema is the
source of truth — `database/*.sql` are scripted dumps of the live `CMS` database on
`.\SQLEXPRESS`, not migrations. Nothing in this repo creates or alters the database.

| Path | Contents |
|------|----------|
| `database/*.sql` | Scripted schema of the live DB (`auth`, `admin`, `course`, `promotion`) |
| `spec/code-gen.convention.md` | **The codegen convention. Read it before adding a feature.** |
| `spec/feature-spec.template.md`, `spec/sample*.spec.md` | Per-feature spec template and worked examples |
| `spec/ui-sample-*.png` | Visual reference for list / view / add / edit pages — **style only, not content** |
| `src/CMS.API` | .NET 9 Web API — Dapper, no EF |
| `src/CMS.API.Tests` | xUnit + Moq |
| `src/CMS.NG` | Angular 20 standalone + PrimeNG 20 |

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

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`. No service layer. Repositories
take `IDbConnectionFactory` (singleton) and open a connection per method; controllers are thin
and map repository results to status codes. Dapper only — do not introduce Entity Framework.
`DateOnly`/`TimeOnly` type handlers are registered in `Program.cs`.

**Frontend.** Standalone components, lazy-loaded per route in `app.routes.ts`. Data access lives
in `core/services/*.service.ts` and models in `core/models/*.model.ts`; feature pages live in
`features/{table-plural}/{table}-{list|detail|form}/`. Components hold state in signals and call
services directly — there is no store.

**API base URL** comes from `@env` (`src/environments/`), never a proxy:
`environment.development.ts` → `http://localhost:5000/api`, `environment.ts` → `/api`.

Path aliases (`tsconfig.json`): `@env`, `@app/*`, `@core/*`, `@features/*`.

## Adding a feature

Follow `spec/code-gen.convention.md` — it defines file layout, endpoint routes, PrimeNG control
choices, session-storage keys and special column-type handling. The AppRole feature is the
reference implementation of every rule in it; copy its shape.

Also do these, which the convention doesn't spell out:

- Register the repository in `Program.cs` and add the sidebar entry to `navGroups` in `app.ts`.
- Add the feature's routes to `app.routes.ts`. **Put the literal `new` route above `:id`**, or
  `/approles/new` binds `id = 'new'`.
- If the table is an FK/n-n target for another feature, add a slim lookup to `LookupsController`.
- Write tests on both sides: xUnit for the endpoints, Karma for the components and the service.

## Conventions worth restating

**Primary keys are not always `pkid`.** `AppRole` has an identity `pkid` column that is *not* the
PK — the PK is `RoleId` (nvarchar). Check the `CONSTRAINT ... PRIMARY KEY` clause in the SQL, not
the column list. For string PKs: route is `{id}` with no `:int` constraint, the Angular service
calls `encodeURIComponent`, and the edit form disables the PK input but still sends it via
`getRawValue()`.

**`PUT` takes the PK from the body, never a route param.**

**n-n links are delete-then-reinsert**, inside the same transaction as the parent write (see
`AppRoleRepository.ReplaceUsersAsync`). Read them back with a separate query on the same
connection. List pages show the relationship as a count column (`userCount`); detail pages show
chips; form pages use a `p-multiselect`.

**`DELETE` refuses to orphan rows**: return 409 with a `ProblemDetails` message when dependent
rows exist, rather than cascading. The frontend surfaces `error.error.detail` as a toast.

**Nullability comes from the schema, not the mockups.** `AppRole.Description` is `NULL`-able so
the form treats it as optional, even though `ui-sample-add.png` draws a red asterisk on it. The
PNGs are style references only.

**UI text is Traditional Chinese** (titles, labels, buttons, toasts, validation messages). Code,
identifiers and comments are English.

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
stopping at green tests: start the API, exercise the endpoints, then screenshot the page. Two
gotchas on this machine — PowerShell mangles non-ASCII request bodies unless you pass
`[System.Text.Encoding]::UTF8.GetBytes(...)`, and headless Chrome only writes a screenshot when
given its own `--user-data-dir`. Clean up any rows you create.
