# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` are dumps of the live
`CMS` schema, not migrations — it is the source of truth; never create or alter the DB.

**Reference docs — read when relevant:**

- Setup, commands, test infra, machine gotchas → [docs/setup-notes.md](docs/setup-notes.md).
- CRUD feature workflow, checklist, and the _why/how_ + examples behind every rule below →
  [docs/feature-conventions.md](docs/feature-conventions.md) + `spec/code-gen.convention.md`.

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`. No service layer; thin controllers
map results to status codes. **Dapper only — never Entity Framework.** Every endpoint requires a
valid bearer token via a global fallback authorization policy. `AuthController` holds the non-CRUD
endpoints — anonymous `login`, plus the authenticated self-service `profile` / `change-password`
pair; see the auth Rules below and [docs](docs/feature-conventions.md#authentication-and-authorization).

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store.
API base URL from `@env`, never a proxy. Auth state (userId/userName/accessToken) lives in
**session storage**; an HTTP interceptor attaches the bearer token and a route guard redirects to
`/login`. Most features are a list/detail/form triad; a spec with inline editing is instead a
single-page **board** (see `FeaturedPromoItem`; detail in the docs).

## Rules

Cross-cutting invariants — any change can trip one. These one-liners are the tripwire; the _why/how_
and worked examples for each live in [docs/feature-conventions.md](docs/feature-conventions.md).

- **Read the `PRIMARY KEY` constraint, not the column list.** PKs aren't always `pkid` or
  `IDENTITY`; string / non-IDENTITY-numeric / IDENTITY-numeric PKs each create & form differently.
- **`PUT` takes the PK from the body**, never a route param.
- **Backend-only columns never cross the API boundary** — out of every model, DTO, and SELECT; set
  server-side, keep out of `UpdateAsync`, mutate only via a dedicated side-effect endpoint. Login is
  the sole server-side read of `PasswordHash` — compared in the controller, never returned.
- **Login (`POST /api/auth/login`) is the only `[AllowAnonymous]` action** — checks UserId +
  `IsActive` + `SHA256(password)` = `PasswordHash`, one **generic 401** for every failure; issues a
  24 h JWT signed with `SysConfig.appConfig.symmetricSecurityKey` (runtime) carrying `ClaimTypes.Role`.
- **Self-service change-password / profile take the caller's `UserId` from the JWT, never the body** —
  `[Authorize]`. Change-password verifies current + `PasswordPolicy` (≥ 8 chars & ≥ 3 of 4 classes) +
  confirm-match → **204, no hash either way**; profile renames only. Reached from **個人資料 My Profile**.
- **Every endpoint demands an authenticated user** — global fallback policy; put `[AllowAnonymous]`
  on the **action, not the controller** (a controller-level one overrides action `[Authorize]` and
  would expose `PUT /profile`). Missing/invalid token → 401.
- **Admin-only actions are enforced server-side by role** — `[Authorize(Roles = "Admin")]` on the JWT
  `ClaimTypes.Role` (non-Admin → **403**); the `AuthService.isAdmin` button-gate is UX only, never the
  boundary. Reference: `POST /api/appusers/{id}/reset-password`.
- **Frontend auth lives in session storage** (`AuthService`, key `cms-auth-profile`), never local;
  `authInterceptor` attaches the bearer + on 401 clears & routes `/login`; `authGuard` blocks routes;
  **系統管理 Admin** menu shows only when token roles include `Admin` (`extractRoles`, no extra API call).
- **Dapper multi-map SELECT: every root column precedes the first nav object's columns** (`splitOn`
  is positional). Nullable FK → `LEFT JOIN`; a single display field off a NOT-NULL FK → flat column.
- **n-n links are delete-then-reinsert** in the parent write's transaction; lists show a count,
  single-record reads the full list.
- **`DELETE` refuses to orphan rows** — 409 + `ProblemDetails` when dependents exist, never cascade;
  the row's own junction rows are deleted alongside it, not counted. Frontend toasts
  `error.error.detail`.
- **A secondary `UNIQUE` constraint gets a pre-write 409 guard** (`…TakenAsync(…, excludePkid)` in
  the controller; `excludePkid` is `0` on create, the body's pkid on update).
- **Nullability comes from the schema, not the mockups.**
- **Dates never round-trip through UTC** — `date` columns are `DateOnly`; on the client serialize
  with `toIso()` from `core/utils/date.util.ts`.
- **UI text is Traditional Chinese**; code and comments are English.
