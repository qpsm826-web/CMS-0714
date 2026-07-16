# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` are dumps of the live
`CMS` schema, not migrations — it is the source of truth; **never create or alter the DB.**

**Read before building:**

- Setup, commands, test infra, machine gotchas → [docs/setup-notes.md](docs/setup-notes.md).
- Every Rule below in full (why/how + worked examples), the CRUD workflow, reference features to
  copy, and the omitted-step checklist → [docs/feature-conventions.md](docs/feature-conventions.md)
  + `spec/code-gen.convention.md`. `spec/ui-sample-*.png` are style only, not content.

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`; no service layer, thin controllers
mapping results to status codes. **Dapper only — never Entity Framework.** A global fallback policy
demands a valid bearer token on every endpoint; `AuthController` holds the non-CRUD auth actions.
Slim FK / n-n picker lists all live in the shared `LookupsController` (`GET /api/lookups/<plural>`,
one action + `<Entity>Lookup` per table), mirrored by `core/services/lookup.service.ts` — extend that
pair when a table becomes an FK target, never a per-feature endpoint.

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store; API
base URL from `@env`, never a proxy. Most features are a list/detail/form triad; an inline-editing
spec is a single-page **board** instead (`FeaturedPromoItem`).

## Rules

Cross-cutting invariants — the tripwires. Each links to its full section (mechanism, exact values,
worked examples) in [docs/feature-conventions.md](docs/feature-conventions.md); read it before
touching that area.

- **Read the `PRIMARY KEY`, not the column list** — string / non-IDENTITY-numeric / IDENTITY-numeric
  PKs each create & form differently, and `pkid` isn't always the PK. `PUT` takes the PK from the
  body, never a route param. → [Primary keys](docs/feature-conventions.md#primary-keys--the-full-taxonomy)
- **Backend-only columns never cross the API boundary** — out of every model, DTO, and SELECT; set
  server-side, keep out of `UpdateAsync`, mutate only via a dedicated side-effect endpoint (login is
  the sole server-side read of `PasswordHash`). → [Backend-only columns](docs/feature-conventions.md#backend-only-columns)
- **Auth** — global `RequireAuthenticatedUser` fallback; only `login` is `[AllowAnonymous]`, on the
  **action, not the controller** (a controller-level one exposes `PUT /profile`). Login returns **one
  generic 401** for every failure — never branch the message. Self-service change-password / profile
  take the caller's `UserId` from the **JWT, never the body**. Admin-only actions use
  `[Authorize(Roles = "Admin")]` server-side (the `isAdmin` button-gate is UX only). Frontend auth in
  **session storage**; `authInterceptor` attaches the bearer + routes `/login` on 401. →
  [Authentication](docs/feature-conventions.md#authentication-and-authorization)
- **Dapper multi-map SELECT: every root column precedes the first nav object's columns** (`splitOn`
  is positional); nullable FK → `LEFT JOIN`. → [SELECT ordering](docs/feature-conventions.md#dapper-multi-map-select-ordering)
- **n-n links are delete-then-reinsert** in the parent write's transaction; lists show a count, a
  single record reads the full list. → [n-n relations](docs/feature-conventions.md#n-n-relations)
- **`DELETE` refuses to orphan rows** — 409 + `ProblemDetails` when dependents exist, never cascade;
  the row's own junction rows are deleted alongside it, not counted. →
  [DELETE guard](docs/feature-conventions.md#delete-guard)
- **A secondary `UNIQUE` gets a pre-write 409 guard** (`…TakenAsync(…, excludePkid)`; `excludePkid`
  is `0` on create, the body's pkid on update). → [Secondary UNIQUE](docs/feature-conventions.md#secondary-unique-keys)
- **Inline-editing specs are a board, not a triad** (`FeaturedPromoItem`): one route, inline `*-form`
  child, slot-move/swap side-effect endpoint. → [Board features](docs/feature-conventions.md#board-style-features-custom-ui)
- **Dates never round-trip through UTC** — `date` columns are `DateOnly`; serialize client-side with
  `toIso()` (`core/utils/date.util.ts`). → [Dates](docs/feature-conventions.md#dates)
- **PDF/document exports** — one static, layout-only builder per document under `Documents/`;
  QuestPDF license + embedded fonts registered once; partner docs render a curated allowlist (no
  internal admin columns) with Taipei-timezone timestamps; client downloads the blob through the
  interceptor and try/catches the error-blob parse. → [PDF exports](docs/feature-conventions.md#pdf-document-exports)
- **Nullability comes from the schema, not the mockups.**
- **UI text is Traditional Chinese**; code and comments are English.
