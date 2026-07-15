# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` are dumps of the live
`CMS` schema, not migrations — it is the source of truth; never create or alter the DB.

**Reference docs (read when relevant):**
- Setup, commands, test infra, machine gotchas: [docs/setup-notes.md](docs/setup-notes.md).
- Adding/modifying a CRUD feature — workflow, checklist, and the full detail behind the rules
  below: [docs/feature-conventions.md](docs/feature-conventions.md) +
  `spec/code-gen.convention.md`.

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`. No service layer; thin controllers
map results to status codes. **Dapper only — never Entity Framework.**

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store.
API base URL from `@env`, never a proxy.

## Rules

Cross-cutting invariants — any change can trip these. Detail for each is in
[docs/feature-conventions.md](docs/feature-conventions.md).

- **Read the `PRIMARY KEY` constraint, not the column list** — PKs are not always `pkid` and not
  always `IDENTITY`, and a present `pkid` may be a non-PK surrogate. String / non-IDENTITY numeric /
  IDENTITY numeric PKs each have distinct create + form handling.
- **`PUT` takes the PK from the body**, never a route param.
- **Backend-only columns never cross the API boundary** — a secret/server-derived column is out of
  the response model, Request DTO, every Angular model, and every SELECT; set it server-side, keep
  it out of `UpdateAsync`, mutate it only via a dedicated side-effect endpoint.
- **In a Dapper multi-map SELECT, every root column must precede the first nav object's columns** —
  `splitOn` is positional; trailing columns get fed to the wrong type and default silently. Nullable
  FK → `LEFT JOIN` (nav arrives `null`).
- **n-n links are delete-then-reinsert** in the parent write's transaction, read back on the same
  connection; lists show a count, single-record reads the full list.
- **`DELETE` refuses to orphan rows**: 409 + `ProblemDetails` when dependents exist, never cascade
  (even when the schema declares `ON DELETE CASCADE`); frontend toasts `error.error.detail`. The
  row's own n-n junction rows are deleted alongside it, not counted as dependents.
- **Nullability comes from the schema, not the mockups.**
- **Dates never round-trip through UTC.** `date` columns are `DateOnly` (handlers registered in
  `Program.cs`); on the client serialize with `toIso()` from `core/utils/date.util.ts`.
  `d.toISOString().split('T')[0]` shifts the day for UTC+8 users.
- **UI text is Traditional Chinese**; code and comments are English.
