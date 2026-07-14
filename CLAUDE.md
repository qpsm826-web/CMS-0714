# CLAUDE.md

Admin CMS over an **existing** SQL Server DB: `src/CMS.API` (.NET 9, Dapper), `src/CMS.NG`
(Angular 20 + PrimeNG 20), `src/CMS.API.Tests` (xUnit). `database/*.sql` are dumps of the live
`CMS` schema, not migrations — it is the source of truth; never create or alter the DB.

Setup, commands, gotchas: [docs/setup-notes.md](docs/setup-notes.md).

## Architecture

**Backend.** Controller → repository → `IDbConnectionFactory`. No service layer; thin controllers
map results to status codes. **Dapper only — never Entity Framework.**

**Frontend.** Standalone components lazy-loaded in `app.routes.ts`; state in signals, no store.
API base URL from `@env`, never a proxy.

## Adding a feature

Follow `spec/code-gen.convention.md`; AppRole implements every rule — copy its shape.
`spec/ui-sample-*.png` are **style only, not content**. The convention omits:

- Register the repository in `Program.cs`; add the sidebar entry to `navGroups` in `app.ts`.
- In `app.routes.ts`, **put `new` above `:id`** or `/approles/new` binds `id = 'new'`.
- If the table is an FK/n-n target, add a slim lookup to `LookupsController`.
- Test both sides: xUnit endpoints, Karma components/services.

## Rules

- **PKs are not always `pkid`.** Read the `PRIMARY KEY` constraint, not the column list — `AppRole`'s
  PK is `RoleId` (nvarchar). String PKs: route `{id}` with no `:int`, service calls
  `encodeURIComponent`, edit form disables the PK input but sends it via `getRawValue()`.
- **`PUT` takes the PK from the body**, never a route param.
- **n-n links are delete-then-reinsert** in the parent write's transaction
  (`AppRoleRepository.ReplaceUsersAsync`), read back on the same connection; lists show a count.
- **`DELETE` refuses to orphan rows**: 409 + `ProblemDetails` when dependents exist, never cascade;
  the frontend toasts `error.error.detail`.
- **Nullability comes from the schema, not the mockups.**
- **UI text is Traditional Chinese**; code and comments are English.
