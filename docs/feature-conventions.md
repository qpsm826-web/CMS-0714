# Feature conventions

Deep detail for adding or modifying a CRUD feature. `CLAUDE.md` carries the one-line invariants;
this file explains the _why_ and _how_ you need once you're actually building. Read it alongside
`spec/code-gen.convention.md` (the codegen convention) before scaffolding.

## Reference implementations — copy their shape

- **AppRole** implements every rule — the baseline; copy it.
- **Course** is the richest example (FK nav objects, two n-n relations, dates) — copy it when the
  table has any of those.
- **AppUser** is the reference for a **string PK beside a non-PK `pkid` IDENTITY** and for a
  **backend-only column** (`PasswordHash`) — copy it for either.
- **FeaturedPromoItem** is the reference for a **custom board UI** (inline edit / new / paste in a
  day × slot grid, one route, no detail page), a **secondary-`UNIQUE` 409 guard**, a **flat joined
  display column** in place of a nav object, and a **slot-move/swap side-effect endpoint** — copy it
  for any of those.
- **AuthController / AuthRepository** is the reference for **authentication** — a non-CRUD `POST`
  login that verifies credentials and issues a JWT; copy it for any token-issuing endpoint. See
  [Authentication](#authentication-and-authorization).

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
model, **and every SELECT** — it is never read back or echoed. (The one sanctioned server-side read
is login: `AuthRepository.GetCredentialAsync` selects `PasswordHash` into a repo-internal
`AppUserCredential` that the `AuthController` compares and discards — it still never reaches a
response model or Angular type. See [Authentication](#authentication-and-authorization).) Set it server-side in `CreateAsync`
(`AppUserRepository` hashes `SysConfig`'s `appConfig` JSON → `defaultPassword` with SHA-256, read via
the pure `Security/AppConfigReader.ReadDefaultPassword` so the extraction is unit-testable off the
DB), and **leave it out of the `UpdateAsync` column list** so edits can't touch it. The only
sanctioned mutation is a dedicated side-effect endpoint (`POST /api/appusers/{id}/reset-password`),
which is **Admin-only**: `[Authorize(Roles = "Admin")]` enforces the role from the JWT's
`ClaimTypes.Role` claims server-side (403 for a non-Admin, 401 unauthenticated), and the Angular
button is additionally gated on `AuthService.isAdmin` for UX — the client-side hide is never the
security boundary. A sibling audit column may be read-only-exposed (`PasswordUpdatedTime`,
`datetime` stored UTC, `+ 'Z'` on display) and is stamped on create/reset only, never on ordinary
update.

## Authentication and authorization

**Login.** `POST /api/auth/login` (`AuthController` + `AuthRepository`) is a non-CRUD,
`[AllowAnonymous]` endpoint: it takes `{ userId, password }` and returns
`{ userId, userName, accessToken }`, never `PasswordHash`. Unlike the CRUD features the credential
decision lives **in the controller**, so it is exercised by the mock-based endpoint tests (the
repository stays DB-backed and untested, per the DB-free test rule). `GetCredentialAsync` returns a
repo-internal `AppUserCredential` — the one sanctioned SELECT of `PasswordHash` (see
[Backend-only columns](#backend-only-columns)) — and the controller rejects unless the user exists,
`IsActive` is true, **and** `SHA256(password)` (lowercase hex, `Security/PasswordHasher`) equals the
stored hash. Every failing case returns the **same** generic 401 `ProblemDetails` (`帳號或密碼錯誤。`)
— unknown user, inactive account, and wrong password are indistinguishable to the caller; never
branch the message.

On success `Security/JwtTokenGenerator` signs a 24-hour HMAC-SHA256 token (`JwtTokenGenerator.Lifetime`)
carrying the UserId (`sub` + a `userId` claim), UserName, and one `ClaimTypes.Role` claim per
`AppUserRole.RoleId`. The signing secret is the `symmetricSecurityKey` property of `SysConfig`'s
`appConfig` JSON, read at runtime via `GetSigningSecretAsync` — **never hard-coded**. That same
`appConfig` row is the app's config store: it also holds `defaultPassword` (used by
`AppUserRepository` for new/reset passwords — see [Backend-only columns](#backend-only-columns)).
Register `IAuthRepository` in `Program.cs` and in `AppRoleApiFactory` like any other repository.

**Global authorization.** Every endpoint demands an authenticated user via a global fallback
`RequireAuthenticatedUser` policy; only `login` opts out, with `[AllowAnonymous]` **on the action,
not the controller** — a controller-level `[AllowAnonymous]` sits in endpoint metadata and overrides
any action `[Authorize]`, which would silently expose `PUT /profile`. Bearer validation resolves the
signing key from the same `SysConfig.appConfig.symmetricSecurityKey` at validation time
(`Security/JwtBearerConfiguration`) so it always matches issuance; missing/invalid token → 401.
Endpoint tests that aren't about auth null out the fallback policy in the test factory
(`AppRoleApiFactory`); tests that *are* about auth keep it and mint a token (`SecuredApiFactory`).

**Role-restricted actions.** Beyond mere authentication, an Admin-only surface carries
`[Authorize(Roles = "Admin")]`, matched against the JWT `ClaimTypes.Role` claims — a non-Admin caller
gets **403**, unauthenticated 401. The whole **系統管理 Admin** management surface is gated at
**controller level**: `AppUsersController`, `AppRolesController`, and `PublishStatusesController` each
carry the attribute on the class (all actions), and `POST /api/appusers/{id}/reset-password` carries it
on the action. This is safe because non-Admin features never hit those CRUD controllers for read data
— the dropdown/option data they need (publish statuses, roles, partners, …) comes from
`LookupsController` (`/api/lookups/*`), which stays authenticated-only and is **never** role-gated. So
gating the CRUD controllers never breaks non-Admin course/partner editing. The Angular
`AuthService.isAdmin` button-gate and the route `adminGuard` (`core/guards/admin.guard.ts` — bounces a
non-Admin to `/courses`) are UX / defense-in-depth only; the server attribute is the real boundary.
Endpoint tests prove the gate with real JWTs in `SecuredApiFactory` (non-Admin token → 403, Admin →
200); `AppRoleApiFactory` authenticates every request as an Admin (a test `AuthenticationHandler`) so
ordinary CRUD endpoint tests run the real authorization pipeline without minting a token each.

**Self-service (change-password / profile).** Two `[Authorize]` endpoints let the signed-in user act
on **their own** account — the target `UserId` always comes from the JWT `userId` claim, **never the
body**. `POST /api/auth/change-password` verifies `SHA256(currentPassword)` == stored `PasswordHash`
(else generic 400, change nothing), enforces `Security/PasswordPolicy` (≥ 8 chars **and** ≥ 3 of the
4 classes upper/lower/digit/symbol — reject with `PasswordPolicy.ComplexityMessage`), and requires
new == confirm; on success it writes `SHA256(newPassword)`, stamps `PasswordUpdatedTime`, and returns
**204 with no body** — no password or hash crosses the API either way. `PUT /api/auth/profile`
renames the caller only (`UserId`/roles immutable, `UserName` required + trimmed) and the client
refreshes the stored `UserName` in place, same token, so the shell updates without re-login. Both are
reached from the **個人資料 My Profile** page (top-bar user link) via `AuthService.updateProfile` /
`AuthService.changePassword`; the change-password form mirrors the policy client-side
(`core/utils/password.util.ts`). Admin create/reset set only `SHA256(defaultPassword)`, so this is
the sole path by which a user sets their own password.

**Frontend auth state.** Lives in **session storage** (`AuthService`, key `cms-auth-profile`), never
local storage. `authInterceptor` attaches `Authorization: Bearer <token>` to every request and, on
401, clears the session and routes to `/login`; `authGuard` blocks app routes without a token, and
`adminGuard` additionally blocks the AppRole / AppUser / PublishStatus routes for non-Admins (see
[Role-restricted actions](#authentication-and-authorization)). The **系統管理 Admin** menu shows only
when the token's role claims include `Admin` — read from the stored token (`extractRoles`), never a
separate API call.

## Exception handling

**Unhandled exceptions become one safe 500.** `Middleware/ExceptionHandlingMiddleware` is registered
**outermost** in the pipeline: it logs the full exception server-side and returns a generic
`ProblemDetails` (`發生未預期的錯誤，請稍後再試。`), **never** a stack trace, SQL text, or connection
detail. Don't wrap controller actions in `try/catch` for unexpected errors — let them bubble to the
middleware; keep explicit result codes (401/403/400/409 and validation problem details) exactly as
the action returns them. The middleware catches only thrown exceptions, so responses produced by
other middleware (401/403) or by model binding (400) pass through untouched. In endpoint tests it
needs a non-Development environment (`UseEnvironment("Production")`), or the framework's developer
exception page wins and the assertion on the generic body fails.

On the client, `authInterceptor` toasts the response body's safe message on any **5xx** (falling back
to a generic message), still clears the session and redirects to `/login` on **401**, and passes
400/403/… through untouched so the originating form can surface them.

## Dates

`date` columns are `DateOnly` end-to-end — the JSON/`TypeHandler` converters are registered in
`Program.cs`, so DTOs and Angular models use `DateOnly`, never `DateTime`. On the client, serialize
with `toIso()` from `core/utils/date.util.ts`; **never** `d.toISOString().split('T')[0]`, which
converts to UTC first and shifts the day back for UTC+8 users. (A genuine `datetime` audit column
such as `AppUser.PasswordUpdatedTime` is a separate case: stored UTC, displayed with a `+ 'Z'`
suffix — see [Backend-only columns](#backend-only-columns).)

## Dapper multi-map SELECT ordering

**In a Dapper multi-map SELECT, every root-entity column must precede the first nav object's
columns.** `splitOn` slices the row positionally, so anything listed after the last nav object
(a `COUNT(1)` subquery, say) is fed to _that_ nav object's type, silently comes back as the C#
default, and no test catches it — `CourseRepository.SelectList` puts the n-n counts above the
`p.`/`cg.`/`ps.` blocks for exactly this reason. Nullable FK → `LEFT JOIN`, and the nav object
arrives `null` because its `splitOn` key is `NULL`.

## n-n relations

**n-n links are delete-then-reinsert** in the parent write's transaction
(`AppRoleRepository.ReplaceUsersAsync`, `CourseRepository.ReplaceCertificationsAsync`), read back
on the same connection; lists show a count, single-record reads the full list.

## Secondary UNIQUE keys

When a table carries a `UNIQUE` constraint **beyond** its PK, treat it like the DELETE guard's
mirror image: a pre-write check in the controller, not a caught SQL exception.
`FeaturedPromoItemsController` calls `SlotTakenAsync(scheduleOn, trainingCenterPkid, slot, excludePkid)`
before both create and update — the parameters are the unique key's columns; `excludePkid` is `0` on
create and `request.Pkid` on update, so re-saving a row into its own cell is never a conflict. On a
hit it returns 409 + `ProblemDetails` and the frontend toasts `error.error.detail`, exactly like the
DELETE guard. This never relies on the DB raising a duplicate-key error.

## Board-style features (custom UI)

Not every spec is the list/detail/form triad. When the mockup shows **inline** editing — the form
opening in place of a row rather than on its own page — build a single-page **board** instead
(`FeaturedPromoItem`): one route (no `/new`, no `/:id`), a `*-list` board component holding the
tabs / week navigation / grid, and a `*-form` **child component** rendered inline in the cell being
edited, wired by `@Input`/`@Output` (existing row, empty cell, or Copy→Paste seed). The board owns
loading and reload; the child owns one cell's validation and save. A cell display value joined off a
NOT-NULL FK (`PromoCode`) is a **flat column**, not a nav object — no multi-map `splitOn`. A "move
within a group" gesture that would collide with a `UNIQUE` key is a dedicated side-effect endpoint
(`POST /{id}/move`) that **swaps** the two rows through a temporary slot value inside one
transaction, never a plain UPDATE that would trip the constraint mid-swap.

## Row audit

**Every repository write records one `dbo.RowAudit` row** through the cross-cutting
`Auditing/RowAuditWriter` (registered in `Program.cs` alongside `AddHttpContextAccessor()`; injected
into every repository). The writer is generic — it discovers the entity's shape by reflection, so one
instance serves all tables — and its `Build*`/static helpers are pure (unit-tested in
`RowAuditWriterTests` with no DB or request). Columns: `TableName` (the literal table name, e.g.
`"Course"`), `UserName` (the JWT `userName` claim via `IHttpContextAccessor`, else `"system"`),
`PrimaryKeyValues` (the entity's `pkid` property as a string), `ActionType`
(`Insert`/`Update`/`Delete`), `ActionDesc`, and `DateTime`. `ActionDesc` is the entity's **first
string property** for insert/delete, and for update a **comma-separated list of the columns that
changed**; it is truncated to the column's 1000 chars, and an update that changed nothing writes no
row at all.

Three things make it correct rather than merely present:

- **Same connection + transaction.** Repositories call the `LogInsertAsync(table, entity, conn, tx)`
  / `LogUpdateAsync(table, before, after, conn, tx)` / `LogDeleteAsync(table, entity, conn, tx)`
  overloads on the write's own connection and transaction, so the audit commits or rolls back
  atomically with the change — a failed or rolled-back write leaves no audit row. This is why the
  previously transaction-free repos (PublishStatus, Partner, CourseGroup, FeaturedPromoItem) now open
  a transaction for their writes.
- **Load `before` first.** Update loads the pre-update row, applies the change, then loads `after`,
  so the changed-column list is real. Delete loads the row before deleting so its first string column
  is still available. Both loads run on the write's `conn`/`tx` (a private `LoadOnAsync`/`LoadRowOnAsync`
  helper) so they see the in-flight transaction; the public `GetByIdAsync` delegates to the same
  helper on its own connection.
- **Compare real columns only.** `RowAuditWriter.ChangedProperties` skips reference-typed properties
  (nav objects, n-n lists) — reference-equality would flag them changed on every update. For entities
  that carry nav objects or n-n counts (AppRole, AppUser, Course), the before/after are loaded via a
  **root-columns-only `SelectRow`** (no joins, no count subqueries, no child lists), so replacing n-n
  membership never surfaces a phantom `UserCount`/`CertificationCount` change.

Scope is the CRUD triad. Side-effect endpoints — `FeaturedPromoItemRepository.MoveSlotAsync` and
`AppUserRepository.ResetPasswordAsync` — are deliberately **not** audited yet.

A retrofitted repository is proved end-to-end in `PublishStatusRepositoryAuditTests`, which runs the
real Dapper repository against an in-memory SQLite `dbo` schema (`SqliteAuditTestDb` attaches a
shared-cache in-memory database as `dbo` so the `dbo.*` SQL resolves). It is the one place a
repository runs against a database, justified by the audit behaviour being untestable through the
mock-only layers.

### Reading and showing the history

`GET /api/rowaudit?tableName=Course&pkid=123` (`RowAuditController` + `RowAuditRepository`) returns a
record's history newest first as `RowAuditEntry` rows (DateTime / UserName / ActionType / ActionDesc
only — the caller already knows the table + pkid). `pkid` binds as an `int` and is compared as its
string form against `PrimaryKeyValues`. Register `IRowAuditRepository` in `Program.cs` **and**
`AppRoleApiFactory` like any repository.

The frontend surfaces it through one reusable standalone component,
`shared/components/row-audit-badge` (`RowAuditBadge`), with `tableName` and `pkid` inputs. It fetches
on load, shows the latest change inline on a toolbar chip ("Update by alice · 2026-06-04 14:30"), and
opens a `p-dialog` with the full trail; with no pkid (add mode) or no history it shows a neutral empty
state and makes no request. **Every detail and form page** places it at the start of
`.page-header__actions`, passing the page's table name and the record's `pkid` — bound from the loaded
entity signal on detail pages (`course()?.pkid ?? null`) and from a `pkid` signal on forms (set in the
edit-load branch; the string-PK forms AppRole/AppUser gained one for their surrogate `pkid`). Because
the badge self-fetches, page specs that render it provide a `RowAuditService` stub. `FeaturedPromoItem`
is a board with no detail/form page, so it has no badge.

## DELETE guard

**`DELETE` refuses to orphan rows**: 409 + `ProblemDetails` when dependents exist, never cascade;
the frontend toasts `error.error.detail`. This holds even when the DB schema itself declares
`ON DELETE CASCADE` on the FK (e.g. `FK_Course_CourseGroup` — see `CourseGroupRepository`'s delete
guard) — the app never relies on that cascade; it always checks dependent tables first. The row's
**own** n-n junction rows are not dependents: delete them alongside it, in the same transaction
(`CourseRepository.DeleteAsync`), and leave them out of the guard's count.

The count must cover **every** table with an incoming FK to this table — cross-check
`REFERENCES [dbo].[<table>]` across `database/*.sql` before trusting `GetDependentCountAsync`. A
missed FK (as once happened for `Promotion2.RelatedPartner_pkid` → `Partner`) lets the delete slip
past the guard and then fail on the raw FK-violation 547 → generic **500** instead of a clean 409.
Read the actual column too: `Promotion2` references `Partner` via `RelatedPartner_pkid`, and has no
`Partner_pkid` column at all — a count against a non-existent column 500s every delete.

## PDF document exports

Worked example: the course sheet — `GET /api/courses/{id}/pdf` →
`Documents/CoursePdfDocument.Render(course)` → `File(bytes, "application/pdf", fileName)`.

**Backend.**
- One **static, layout-only** builder class per document under `Documents/` (no I/O — the
  controller fetches via the repository and passes the hydrated model). This keeps controllers
  thin without introducing a service layer.
- QuestPDF (pinned 2026.7.1 — yearly majors have changed API/licensing) needs
  `QuestPDF.Settings.License` **before the first render**: set it in `Program.cs` (visible) and
  in the builder's **static ctor** (unit tests render without hosting Program). Fonts are
  `<EmbeddedResource>` OTFs registered once in the same static ctor — loose files under
  `Sdk.Web` never reach publish output, and host-installed fonts are never a dependency
  (environment-font *fallback* for rare glyphs stays enabled, deliberately).
- Partner-facing documents render a **curated allowlist**, not the model: internal admin
  columns (pkid, 顯示順序, 科目代碼, 上架狀態, schedule dates, 友善網址, 備註, 允許重聽) stay
  out; empty optional sections collapse (never render 「—」); numbers/dates format explicitly
  (`NT$ #,##0` invariant, `yyyy/MM/dd`), and 產生日期 uses the **Taipei timezone** so the host
  TZ can't shift a partner artifact. Action carries `[Produces("application/pdf")]` so Swagger
  tells the truth, plus one structured log line (the adoption instrument).
- Tests (all DB-free): 200/404 via the mocked-repository factory, **401 via `SecuredApiFactory`
  only** (the CRUD factory nulls the fallback policy — a 401 test there is a no-op), a
  hostile-data render (all-null optionals, 10k text, unbreakable token, rare CJK, glyph check
  forced on, `%PDF-` magic), and a PdfPig text-extraction test asserting excluded fields are
  absent. Never snapshot PDF bytes (nondeterministic); note PdfPig extracts some digits/CJK
  from subset fonts as placeholders — assert on letter-based markers. A `[Fact(Skip=…)]` dev
  harness renders a sample to `%TEMP%` for ~10-second layout iteration.

**Frontend.**
- Download through `HttpClient` with `responseType: 'blob'` so the interceptor attaches the
  JWT (a plain `<a href>` arrives unauthenticated). Blob + programmatic anchor **ignores
  `Content-Disposition`**, so the client builds the filename (`課程簡介-{courseId}-{yyyyMMdd}.pdf`
  — mirrored in the controller; keep in sync) and calls `URL.revokeObjectURL` after the click.
- Error bodies arrive as a **Blob**; parse via `blob.text()` → `JSON.parse` inside try/catch
  with a generic fallback — 404/500 bodies can be empty. Skip the toast on 401 (the
  interceptor owns that redirect).
- An `exporting` signal drives `[loading]` and kills double-click double renders. Exporting a
  not-yet-published record shows a `ConfirmationService` dialog with **取消 default-focused**;
  the published check fails toward showing the dialog when the status is unrecognized.
