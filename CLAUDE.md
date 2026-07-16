# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` are dumps of the live `CMS`
schema, not migrations — the source of truth; never create or alter the DB.

**Read before building:** [docs/setup-notes.md](docs/setup-notes.md) (setup, commands, test infra,
gotchas). Every Rule below maps 1:1 to a heading in
[docs/feature-conventions.md](docs/feature-conventions.md) — the _why/how_, worked example, and
reference impl, plus the CRUD workflow + checklist and `spec/code-gen.convention.md`. **Read the
matching heading before touching an area.**

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`; no service layer, thin controllers,
**Dapper only, never EF**. A global fallback policy requires a bearer token on every endpoint;
`AuthController` holds the non-CRUD auth actions. Cross-cutting: `Auditing/RowAuditWriter` (row audit
inside each write's transaction) and `Middleware/ExceptionHandlingMiddleware` (outermost → one generic
500).

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store; API
base from `@env`, never a proxy. Auth in **session storage**; interceptor attaches the bearer, guard
redirects to `/login`. Features are a list/detail/form triad — except an inline-edit spec, which is a
single-page **board** (`FeaturedPromoItem`).

## Rules

Tripwires only; the matching [feature-conventions.md](docs/feature-conventions.md) heading has the
rest. **Read it first.**

- **PKs** — read the `PRIMARY KEY` constraint, not the columns (string / non-IDENTITY / IDENTITY differ); `PUT` takes the PK from the **body**.
- **Backend-only columns** (`PasswordHash`) — never in any model / DTO / SELECT / `UpdateAsync`; set server-side, mutate only via a side-effect endpoint; login is the sole read.
- **Auth** — token on every endpoint; `[AllowAnonymous]` on the `login` **action** only; one generic 401 for all login failures; 24 h JWT, key = `SysConfig.appConfig.symmetricSecurityKey`, roles as `ClaimTypes.Role`.
- **Self-service** (change-password / profile) — `UserId` from the JWT, never the body; change-password enforces `PasswordPolicy` → 204.
- **Admin-only** — `AppUsers` / `AppRoles` / `PublishStatuses` + `reset-password` = `[Authorize(Roles="Admin")]`; non-Admin dropdowns via `LookupsController`; `isAdmin` / `adminGuard` are UX only.
- **Frontend auth** — **session storage** only (`AuthService`, `cms-auth-profile`); `authInterceptor` = bearer + 401→`/login` + safe-5xx toast.
- **Exceptions** — outermost `ExceptionHandlingMiddleware` → one generic 500, never leak stack/SQL, no per-controller try/catch; 401/403/400/409 pass through.
- **Dapper multi-map** — every root column precedes the first nav object's columns (`splitOn` is positional); nullable FK → `LEFT JOIN`, single display field off a NOT-NULL FK → flat column.
- **n-n links** — delete-then-reinsert in the parent write's transaction; list shows a count, single-record reads the full list.
- **`DELETE` refuses to orphan** — 409 on dependents, never cascade; the count must cover **every** incoming FK (`REFERENCES [dbo].[T]` in `database/*.sql`); own junction rows deleted alongside, not counted.
- **Secondary `UNIQUE`** — pre-write 409 guard (`…TakenAsync(…, excludePkid)`; `excludePkid` = `0` create / body pkid update).
- **Every write audits** — one `dbo.RowAudit` row on the write's own transaction (rollback drops it); side-effect endpoints aren't audited; detail/form pages show `<app-row-audit-badge [tableName] [pkid]>`.
- **Dates** — `date` columns are `DateOnly`; serialize with `toIso()` (`core/utils/date.util.ts`), never through UTC.
- **PDF/document exports** — one static, layout-only builder per document under `Documents/`; QuestPDF license + embedded fonts registered once (`Program.cs` + builder static ctor); partner docs render a curated allowlist (no internal admin columns), Taipei-timezone timestamps; client downloads the blob via the interceptor (`responseType: 'blob'`) and try/catches the error-blob parse.
- **Misc** — nullability from the schema, not the mockups; UI text is Traditional Chinese, code and comments English.

## gstack

Use **`/browse`** for **all** web browsing — never `mcp__claude-in-chrome__*`. The full skill set is
listed each session; `/review` before landing, `/ship` to land.
