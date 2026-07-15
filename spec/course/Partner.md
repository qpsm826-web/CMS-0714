# Build Spec for Partner
- database schema: `.\database\course.sql`

---

## Summary

`Partner` is a top-level reference entity representing a training partner/vendor whose courses
are offered through the system (e.g. an external certification vendor). It has no outbound
foreign keys. `Certification`, `Course`, and `PartnerCourseGroup` all carry a real FK constraint
against `Partner.pkid`, so deletes must be blocked while any of those rows still reference the
partner. None of those three child features exist yet in this app, so no cross-navigation buttons
are wired up for them (see Primary-Foreign Links below) — this can be revisited once they are
scaffolded.

| Item | Detail |
|------|--------|
| Primary Key | `pkid` smallint **IDENTITY** — server-generated, never client-supplied |
| Foreign Keys | None |
| Required Fields | `Name`, `AppKey`, `NameOnPartnerMenu`, `NameOnCourseDetailPage`, `DisplayOrder` |
| N-N Relationships | N/A |
| Primary-Foreign Links | `Certification`, `Course`, `PartnerCourseGroup` all FK to `Partner.pkid` (no child UI yet — see note above) |
| Query Filters | keyword (Name, AppKey, NameOnPartnerMenu, NameOnCourseDetailPage) |
| Default Sort | `DisplayOrder ASC, pkid ASC` |

---

## Localization

### Chinese Table Name

- Partner: 合作廠商
- Description: 課程合作廠商主資料

### Chinese Column Names

- pkid: 主代碼
- Name: 廠商名稱
- AppKey: 關鍵字代碼
- NameOnPartnerMenu: 選單顯示名稱
- NameOnCourseDetailPage: 課程詳情頁顯示名稱
- DisplayOrder: 顯示順序
- ImageFilename: 圖片檔名

---

## Required Fields

Required (NOT NULL):
- `Name` (nvarchar(50))
- `AppKey` (varchar(10))
- `NameOnPartnerMenu` (nvarchar(200))
- `NameOnCourseDetailPage` (nvarchar(50))
- `DisplayOrder` (int)

Optional (nullable):
- `ImageFilename` (varchar(50))

`pkid` is IDENTITY — excluded from Required/Optional since it is never user-entered.

---

## Foreign Keys

`Partner` has no foreign key columns.

N/A

---

## Foreign-Primary Links

`Partner` has no foreign key columns.

N/A

---

## Primary-Foreign Links

The following tables carry a real FK constraint against `Partner.pkid`:

- **Certification** (`Partner_pkid`)
- **Course** (`Partner_pkid`)
- **PartnerCourseGroup** (`Partner_pkid`)

None of these three tables have a scaffolded feature (list/detail pages) in this app yet, so no
"查看關聯資料" navigation buttons are added to the Partner list/detail pages for them. The
relationship is enforced purely at the delete-guard level (see Delete below). Add the nav buttons
once those features exist, following the `Course.md` pattern (`Link to /{child-route}?partnerPkid={pkid}`).

---

## N-N Relationships

`Partner` has no N-N junction tables of its own (`PartnerCourseGroup` is a full entity — own
IDENTITY pkid, `DisplayOrder`, `Description` — not a pure junction table).

N/A

---

## Query Filters

- **keyword**: string
  - LIKE on `Name`, `AppKey`, `NameOnPartnerMenu`, `NameOnCourseDetailPage`

No FK, bool, or date columns exist on `Partner`, so no other filters apply.

---

## Lookup Endpoints Required

`Partner` is an FK target for `Certification`, `Course`, and `PartnerCourseGroup` (all not yet
built) — add the slim lookup now per convention so those features can consume it later.

| Route | Status | Returns |
|-------|--------|---------|
| `GET /api/lookups/partners` | New | `PartnerLookup[]` — `Pkid`, `Name`, ordered by `DisplayOrder ASC` |

---

## API Endpoints

| Method | Route | Notes |
|--------|-------|-------|
| `GET` | `/api/partners` | List all |
| `POST` | `/api/partners/query` | Filtered query (body: `PartnerQuery`) |
| `GET` | `/api/partners/{id}` | Get by pkid (`id` is `short`) |
| `POST` | `/api/partners` | Create — `Pkid` in the request body is ignored; server generates it via `SCOPE_IDENTITY()` |
| `PUT` | `/api/partners` | Update (pkid from body, not route) |
| `DELETE` | `/api/partners/{id}` | 409 if any `Certification`/`Course`/`PartnerCourseGroup` rows still reference this partner |

No auth exceptions — same anonymous access as `AppRole`/`PublishStatus`.

---

## Backend Notes

### Models

```csharp
public class Partner
{
    public short Pkid { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AppKey { get; set; } = string.Empty;
    public string NameOnPartnerMenu { get; set; } = string.Empty;
    public string NameOnCourseDetailPage { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public string? ImageFilename { get; set; }
}

public class PartnerRequest
{
    // IDENTITY PK: ignored on Create (server-generated via SCOPE_IDENTITY()).
    // Still present so PUT can carry the pkid in the body per the PUT-takes-PK-from-body rule.
    public short Pkid { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string AppKey { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string NameOnPartnerMenu { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string NameOnCourseDetailPage { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    [StringLength(50)]
    public string? ImageFilename { get; set; }
}

public class PartnerQuery
{
    /// <summary>LIKE match against Name, AppKey, NameOnPartnerMenu, NameOnCourseDetailPage.</summary>
    public string? Keyword { get; set; }
}

public class PartnerLookup
{
    public short Pkid { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

### SQL — SELECT

```sql
SELECT  pkid                    AS Pkid,
        Name                    AS Name,
        AppKey                  AS AppKey,
        NameOnPartnerMenu       AS NameOnPartnerMenu,
        NameOnCourseDetailPage  AS NameOnCourseDetailPage,
        DisplayOrder            AS DisplayOrder,
        ImageFilename           AS ImageFilename
FROM    dbo.Partner
```
Order by `DisplayOrder ASC, pkid ASC` for both `GetAllAsync` and `QueryAsync`.

### SQL — INSERT

```sql
INSERT INTO dbo.Partner (Name, AppKey, NameOnPartnerMenu, NameOnCourseDetailPage, DisplayOrder, ImageFilename)
VALUES (@Name, @AppKey, @NameOnPartnerMenu, @NameOnCourseDetailPage, @DisplayOrder, @ImageFilename);
SELECT CAST(SCOPE_IDENTITY() AS smallint);
```
`pkid` is excluded — IDENTITY.

### SQL — UPDATE

```sql
UPDATE dbo.Partner
SET    Name                   = @Name,
       AppKey                 = @AppKey,
       NameOnPartnerMenu      = @NameOnPartnerMenu,
       NameOnCourseDetailPage = @NameOnCourseDetailPage,
       DisplayOrder           = @DisplayOrder,
       ImageFilename          = @ImageFilename
WHERE  pkid = @Pkid
```

### N-N Sync Pattern

N/A — no N-N relationships.

### Special Column Notes

- No `nchar` columns — no `RTRIM()` needed.
- No `DateOnly`/`TimeOnly` columns.
- No computed columns.
- `Pkid` is IDENTITY: `CreateAsync` ignores `request.Pkid`, inserts without it, and reads back the
  new row via `SCOPE_IDENTITY()` (same shape as `AppRoleRepository.CreateAsync`'s
  read-back-after-insert, but via generated id instead of the client-supplied PK).

### Delete Guard

```sql
SELECT
    (SELECT COUNT(1) FROM dbo.Certification      WHERE Partner_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.Course              WHERE Partner_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.PartnerCourseGroup  WHERE Partner_pkid = @Pkid)
```
Mirrors `PublishStatusRepository.GetDependentCountAsync`.

---

## Frontend Notes

### Delete Confirmation Message

```
確定要刪除主代碼 <b>${item.pkid}</b>「${item.name}」？
```

### Session Storage Keys

| Key | Contents |
|-----|----------|
| `partner-list-filters` | Last query filter values |
| `partner-list-sort` | `{ sortField, sortOrder }` |
| `partner-list-page` | `{ first, rows }` |

No incoming cross-entity query params (no child feature exists yet to navigate from).

### Lookup Binding in List

N/A — `Partner` has no FK columns of its own to resolve to labels.

### Date Handling

N/A — no date/datetime columns.

### Special Form Behaviors

- **No `pkid` form control.** Because `pkid` is a true IDENTITY column, the form never lets the
  user type it — unlike `AppRole.roleId` (string PK) or `PublishStatus.pkid` (client-supplied
  numeric PK), there is no disabled-input-plus-`getRawValue()` step. In edit mode the loaded
  `pkid` is kept in a component signal (not a form control) and spliced into the request payload
  on save; the detail/edit page displays it as a read-only label only.
- All other fields are plain reactive-form controls (`name`, `appKey`, `nameOnPartnerMenu`,
  `nameOnCourseDetailPage`, `displayOrder`, `imageFilename`).

### Sub-panels (edit mode only)

N/A.
