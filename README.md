# CMS

Full-stack admin CMS generated from the SQL Server schema in `database/`, following
`spec/code-gen.convention.md`.

| Part | Stack | Local URL |
|------|-------|-----------|
| `src/CMS.API` | .NET 9 Web API, Dapper (no EF), Swashbuckle 7.2.0 | http://localhost:5000 (Swagger at `/swagger`) |
| `src/CMS.API.Tests` | xUnit + Moq + `WebApplicationFactory` | — |
| `src/CMS.NG` | Angular 20 (standalone) + PrimeNG 20 | http://localhost:4200 |

The database is **not** created by this repo — it expects the existing `CMS` database on
`.\SQLEXPRESS` (see `database/*.sql`).

## Run

```powershell
# API — http://localhost:5000, Swagger UI at /swagger
cd src\CMS.API
dotnet run

# Frontend — http://localhost:4200 (calls the API directly; no dev-server proxy)
cd src\CMS.NG
npm start
```

## Test

```powershell
cd src ; dotnet test          # 27 xUnit tests
cd src\CMS.NG ; npm test      # 37 Karma/Jasmine tests
```

Both suites run without a database: the backend tests mock `IAppRoleRepository`, and the
frontend tests mock the data services.

## First feature — AppRole (系統管理 Admin › 角色 AppRole)

`AppRole` has a **string primary key** (`RoleId`), an identity `pkid` column that is not the
PK, and an n-n link to `AppUser` through `AppUserRole`.

### API

| Method | Route | Notes |
|--------|-------|-------|
| GET | `/api/approles` | All roles, each with a `userCount` subquery |
| POST | `/api/approles/query` | Filter by `keyword` (RoleId / RoleName / Description) and `permissionLevel` range |
| GET | `/api/approles/{id}` | Single role + its assigned users. `{id}` is the RoleId, URL-encoded |
| POST | `/api/approles` | Create — 409 if the RoleId already exists |
| PUT | `/api/approles` | Update — the PK travels in the body, not the route. RoleId is immutable |
| DELETE | `/api/approles/{id}` | 409 while users are still assigned, so roles can't be deleted out from under them |
| GET | `/api/lookups/appusers` | Slim AppUser list for the n-n multiselect |

Assigned users are written with the delete-then-reinsert pattern on `AppUserRole`, inside the
same transaction as the role insert/update.

### Frontend

- `features/approles/approle-list` — sortable, paginated `p-table` with a `p-drawer` filter
  panel. Filters, sort and page persist in session storage under `approle-list-filters`,
  `approle-list-sort`, `approle-list-page`.
- `features/approles/approle-detail` — read-only view with the assigned users as chips.
- `features/approles/approle-form` — reactive form for add and edit; `forkJoin` loads the role
  and the user lookup in parallel. On edit, the RoleId input is disabled (it's the PK) but is
  still sent in the payload via `getRawValue()`.

## Configuration

The API connection string lives in `src/CMS.API/appsettings.json` (`ConnectionStrings:CMS`).

The frontend has no proxy: `ng serve` uses `src/environments/environment.development.ts`
(`apiBaseUrl: http://localhost:5000/api`) and production builds use `environment.ts`
(`apiBaseUrl: /api`). Path aliases are declared in `tsconfig.json`:

| Alias | Path |
|-------|------|
| `@env` | `src/environments/environment` |
| `@app/*` | `src/app/*` |
| `@core/*` | `src/app/core/*` |
| `@features/*` | `src/app/features/*` |

CORS is open to any loopback origin, so any localhost port can call the API.
