# Feature conventions

Deep detail for adding or modifying a CRUD feature. `CLAUDE.md` carries the one-line invariants;
this file explains the *why* and *how* you need once you're actually building. Read it alongside
`spec/code-gen.convention.md` (the codegen convention) before scaffolding.

## Reference implementations — copy their shape

- **AppRole** implements every rule — the baseline; copy it.
- **Course** is the richest example (FK nav objects, two n-n relations, dates) — copy it when the
  table has any of those.
- **AppUser** is the reference for a **string PK beside a non-PK `pkid` IDENTITY** and for a
  **backend-only column** (`PasswordHash`) — copy it for either.

`spec/ui-sample-*.png` are **style only, not content**.

## Checklist the convention omits

- Register the repository in `Program.cs` **and in `CMS.API.Tests/Endpoints/AppRoleApiFactory.cs`**
  (`RemoveAll` + `AddScoped` + a `Mock<>` property), or every endpoint test 500s on a real DB call.
- Add the sidebar entry to `navGroups` in `app.ts`.
- In `app.routes.ts`, **put `new` above `:id`** or `/approles/new` binds `id = 'new'`.
- If the table is an FK/n-n target, add a slim lookup to `LookupsController`.
- Test both sides: xUnit endpoints, Karma components/services.

## Primary keys — the full taxonomy

**PKs are not always `pkid`, and not always `IDENTITY`.** Read the `PRIMARY KEY` constraint, not the
column list — `AppRole`'s PK is `RoleId` (nvarchar). And when `pkid` **is** present it is not
necessarily the PK: `AppUser.pkid` is a non-PK `IDENTITY` surrogate sitting beside the string PK
`UserId` — omit it on INSERT, but the value you route on and read back is the real PK, not `pkid`.

- **String PK** — route `{id}` with no `:int`, service calls `encodeURIComponent`, edit form
  disables the PK input but sends it via `getRawValue()`.
- **Non-`IDENTITY` numeric PK** (e.g. `PublishStatus.pkid`, tinyint) — supplied by the client on
  create; same immutable-after-create treatment (disabled input, `getRawValue()`, 409 on
  duplicate), just numeric instead of string, so no `encodeURIComponent` needed.
- **True `IDENTITY` numeric PK** (e.g. `Partner.pkid`, smallint IDENTITY) — never client-supplied.
  The Request DTO still carries a `Pkid` property (so `PUT` can send it in the body), but
  `CreateAsync` ignores whatever's in it and inserts without the column, reading the new row back
  via `SCOPE_IDENTITY()`. The form has **no `pkid` form control** — it's tracked in a plain signal
  set from the loaded entity in edit mode, spliced into the save payload, and shown as a read-only
  label (not rendered at all in add mode). No duplicate-PK 409 on create, since the server always
  generates a unique value.

**`PUT` takes the PK from the body**, never a route param.

## Backend-only columns

**Backend-only columns never cross the API boundary.** A secret or server-derived column (e.g.
`AppUser.PasswordHash`) is excluded from the response model, the Request DTO, **every** Angular
model, **and every SELECT** — it is never read back or echoed. Set it server-side in `CreateAsync`
(`AppUserRepository` hashes `SysConfig`'s `appConfig` JSON → `defaultPassword` with SHA-256), and
**leave it out of the `UpdateAsync` column list** so edits can't touch it. The only sanctioned
mutation is a dedicated side-effect endpoint (`POST /api/appusers/{id}/reset-password`). A sibling
audit column may be read-only-exposed (`PasswordUpdatedTime`, `datetime` stored UTC, `+ 'Z'` on
display) and is stamped on create/reset only, never on ordinary update.

## Dapper multi-map SELECT ordering

**In a Dapper multi-map SELECT, every root-entity column must precede the first nav object's
columns.** `splitOn` slices the row positionally, so anything listed after the last nav object
(a `COUNT(1)` subquery, say) is fed to *that* nav object's type, silently comes back as the C#
default, and no test catches it — `CourseRepository.SelectList` puts the n-n counts above the
`p.`/`cg.`/`ps.` blocks for exactly this reason. Nullable FK → `LEFT JOIN`, and the nav object
arrives `null` because its `splitOn` key is `NULL`.

## n-n relations

**n-n links are delete-then-reinsert** in the parent write's transaction
(`AppRoleRepository.ReplaceUsersAsync`, `CourseRepository.ReplaceCertificationsAsync`), read back
on the same connection; lists show a count, single-record reads the full list.

## DELETE guard

**`DELETE` refuses to orphan rows**: 409 + `ProblemDetails` when dependents exist, never cascade;
the frontend toasts `error.error.detail`. This holds even when the DB schema itself declares
`ON DELETE CASCADE` on the FK (e.g. `FK_Course_CourseGroup` — see `CourseGroupRepository`'s delete
guard) — the app never relies on that cascade; it always checks dependent tables first. The row's
**own** n-n junction rows are not dependents: delete them alongside it, in the same transaction
(`CourseRepository.DeleteAsync`), and leave them out of the guard's count.
