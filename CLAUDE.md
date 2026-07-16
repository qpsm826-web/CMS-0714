# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` dump the live `CMS`
schema — it is the source of truth; **never create or alter the DB.**

**Read before building** (this file is the index, not the manual):

- Setup, commands, test infra, machine gotchas → [docs/setup-notes.md](docs/setup-notes.md).
- Each Rule in full + CRUD workflow, features to copy, omitted-step checklist →
  [docs/feature-conventions.md](docs/feature-conventions.md) + `spec/code-gen.convention.md`
  (`spec/ui-sample-*.png` = style only, not content).

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`; no service layer, thin controllers
mapping results to status codes. **Dapper only — never EF.** A global fallback policy requires a
bearer token on every endpoint; `AuthController` holds the non-CRUD auth actions. Slim FK / n-n
picker lists live in the shared `LookupsController` (`GET /api/lookups/<plural>`), mirrored by
`core/services/lookup.service.ts` — extend that pair for a new FK target, never a per-feature endpoint.

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store; API
base URL from `@env`, never a proxy. Features are a list/detail/form triad, except inline-editing
specs, which are a single-page **board** (`FeaturedPromoItem`).

## Rules

Cross-cutting tripwires, terse by design. Read the linked section in
[docs/feature-conventions.md](docs/feature-conventions.md) (mechanism, exact values, worked
examples) before touching that area.

- **Read the `PRIMARY KEY`, not the column list** — PK type drives create + form, `pkid` isn't
  always the PK, and `PUT` takes the PK from the body. → [Primary keys](docs/feature-conventions.md#primary-keys--the-full-taxonomy)
- **Backend-only columns never cross the API boundary** — out of every model/DTO/SELECT; mutate
  only via a dedicated side-effect endpoint. → [Backend-only columns](docs/feature-conventions.md#backend-only-columns)
- **Auth** — global auth fallback; only `login` is `[AllowAnonymous]` on the **action**; one generic
  401 for every login failure; self-service reads `UserId` from the **JWT, not the body**; admin
  actions gated `[Authorize(Roles = "Admin")]` server-side; frontend auth in session storage via
  `authInterceptor`. → [Authentication](docs/feature-conventions.md#authentication-and-authorization)
- **Dapper multi-map SELECT: every root column precedes the first nav object's** (`splitOn` is
  positional); nullable FK → `LEFT JOIN`. → [SELECT ordering](docs/feature-conventions.md#dapper-multi-map-select-ordering)
- **n-n links are delete-then-reinsert** in the parent write's transaction; list shows a count, a
  single record reads the full list. → [n-n relations](docs/feature-conventions.md#n-n-relations)
- **`DELETE` refuses to orphan rows** — 409 + `ProblemDetails` when dependents exist, never cascade.
  → [DELETE guard](docs/feature-conventions.md#delete-guard)
- **A secondary `UNIQUE` gets a pre-write 409 guard** (`…TakenAsync(…, excludePkid)`). →
  [Secondary UNIQUE](docs/feature-conventions.md#secondary-unique-keys)
- **Inline-editing specs are a board, not a triad** (`FeaturedPromoItem`). →
  [Board features](docs/feature-conventions.md#board-style-features-custom-ui)
- **Dates never round-trip through UTC** — `date` columns are `DateOnly`, serialize client-side with
  `toIso()` (`core/utils/date.util.ts`). → [Dates](docs/feature-conventions.md#dates)
- **PDF/document exports** — one static, layout-only builder under `Documents/`; license + embedded
  fonts registered once; curated allowlist (no internal admin columns), Taipei-TZ timestamps; client
  downloads the blob through the interceptor and try/catches the error-blob parse. →
  [PDF exports](docs/feature-conventions.md#pdf-document-exports)
- **Nullability comes from the schema, not the mockups.**
- **UI text is Traditional Chinese**; code and comments are English.
