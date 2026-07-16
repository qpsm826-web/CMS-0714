# Build Spec for PublishStatus
- database schema: `.\database\admin.sql`

---

## Summary

`PublishStatus` is a small, admin-managed status lookup (草稿 / 已發布 / 已停用). Unlike every
other entity built so far, its `pkid` is a **manually assigned `tinyint`, not an IDENTITY column**
— the admin chooses the code when creating a row, and it becomes immutable afterwards, the same
way `AppRole.RoleId` is immutable, just numeric instead of string. `PublishStatus` has no FK
columns of its own and no N-N relationships. It is itself an FK target of `Course.PublishStatus_pkid`
(`database/course.sql`) and `Promotion2.PublishStatus_pkid` (`database/promotion.sql`) — real DB
`FOREIGN KEY` constraints — but neither `Course` nor `Promotion2` is built as a CMS feature yet.

| Item | Detail |
|------|--------|
| Primary Key | `pkid` **tinyint, NOT IDENTITY** — supplied by the admin on create, immutable after |
| Foreign Keys | None |
| Required Fields | `Pkid`, `Description`, `IsDraft`, `IsPublished`, `IsDiscontinued` (all NOT NULL) |
| N-N Relationships | N/A |
| Primary-Foreign Links | `Course.PublishStatus_pkid`, `Promotion2.PublishStatus_pkid` — FK constraints exist in the DB, but neither feature is built yet; see note below |
| Query Filters | keyword (Description); IsDraft, IsPublished, IsDiscontinued (tri-state bool) |
| Default Sort | `pkid ASC` |

---

## Localization

### Chinese Table Name

- PublishStatus: 發布狀態
- Description: 課程／活動可用的發布狀態代碼（草稿、已發布、已停用）

### Chinese Column Names

- pkid: 主代碼
- Description: 說明
- IsDraft: 草稿
- IsPublished: 已發布
- IsDiscontinued: 已停用

---

## Required Fields

Every column is `NOT NULL` — there are no optional fields.

Required (NOT NULL):
- `Pkid` (tinyint, manually assigned — see PK note below)
- `Description`
- `IsDraft`
- `IsPublished`
- `IsDiscontinued`

Optional (nullable): none.

---

## Foreign Keys

`PublishStatus` has no foreign key columns.

**N/A**

---

## Foreign-Primary Links

`PublishStatus` has no foreign key columns.

**N/A**

---

## Primary-Foreign Links

`Course.PublishStatus_pkid` and `Promotion2.PublishStatus_pkid` both carry a real `FOREIGN KEY`
constraint against `PublishStatus.pkid` (`FK_Course_PublishStatus`, `FK_Promotion2_PublishStatus`).
Neither `Course` nor `Promotion2` is a built CMS feature yet, so:

- No list/detail navigation buttons are added now (there is no `/courses` or `/promotions` route
  to link to).
- The DB-level FK constraints mean SQL Server will reject a `DELETE` of a referenced `PublishStatus`
  row regardless of app logic — the repository still checks dependents up front (see **DELETE**
  below) so the API returns a clean 409 instead of surfacing a raw SQL error.
- When `Course` / `Promotion2` are built later, add a `PublishStatus_pkid` FK dropdown to their
  forms (sourced from the new `GET /api/lookups/publish-statuses` endpoint below) and, optionally,
  count-based navigation links here at that time.

---

## N-N Relationships

`PublishStatus` has no junction tables.

**N/A**

---

## Query Filters

- **keyword**: string
  - LIKE on `Description` (the only string column)

- **IsDraft**: bool?
  - Exact match; tri-state (null = no filter)

- **IsPublished**: bool?
  - Exact match; tri-state (null = no filter)

- **IsDiscontinued**: bool?
  - Exact match; tri-state (null = no filter)

No FK filters (no FK columns) and no date-range filters (no date/datetime columns).

---

## Lookup Endpoints Required

| Route | Status | Returns |
|-------|--------|---------|
| `GET /api/lookups/publish-statuses` | **New** | Slim `{ pkid, description }` list, `pkid ASC` — for the future `Course`/`Promotion2` FK dropdowns |

---

## API Endpoints

| Method | Route | Notes |
|--------|-------|-------|
| `GET` | `/api/publishstatuses` | List all |
| `POST` | `/api/publishstatuses/query` | Filtered query (body: `PublishStatusQuery`) |
| `GET` | `/api/publishstatuses/{id}` | Get by pkid (`{id:int}` — numeric PK, no encoding needed) |
| `POST` | `/api/publishstatuses` | Create — body **includes** `Pkid` (not server-generated); 409 if it already exists |
| `PUT` | `/api/publishstatuses` | Update (pkid from body) |
| `DELETE` | `/api/publishstatuses/{id}` | 409 if `Course` or `Promotion2` rows reference this pkid |

No auth exceptions.

---

## Backend Notes

### Models

```csharp
public class PublishStatus
{
    public byte Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsDraft { get; set; }
    public bool IsPublished { get; set; }
    public bool IsDiscontinued { get; set; }
}

public class PublishStatusRequest
{
    [Required]
    public byte Pkid { get; set; }

    [Required]
    [StringLength(50)]
    public string Description { get; set; } = string.Empty;

    public bool IsDraft { get; set; }
    public bool IsPublished { get; set; }
    public bool IsDiscontinued { get; set; }
}

public class PublishStatusQuery
{
    /// <summary>LIKE match against Description.</summary>
    public string? Keyword { get; set; }

    public bool? IsDraft { get; set; }
    public bool? IsPublished { get; set; }
    public bool? IsDiscontinued { get; set; }
}
```

`PublishStatusRequest.Pkid` has no upper-range validation beyond the `byte` type itself
(0–255, matching `tinyint`).

### SQL — SELECT

```sql
SELECT  pkid,
        Description,
        IsDraft,
        IsPublished,
        IsDiscontinued
FROM    dbo.PublishStatus
```

No JOINs, no aliases, no `RTRIM()` (no `nchar` columns). `GetAllAsync`/`QueryAsync` append
`ORDER BY pkid ASC`; `GetByIdAsync` appends `WHERE pkid = @Pkid`.

### SQL — INSERT

```sql
INSERT INTO dbo.PublishStatus (pkid, Description, IsDraft, IsPublished, IsDiscontinued)
VALUES (@Pkid, @Description, @IsDraft, @IsPublished, @IsDiscontinued);
```

No `SELECT CAST(SCOPE_IDENTITY() AS int)` — `pkid` is not an IDENTITY column, it comes from the
request. Mirror `AppRoleRepository`'s pattern: check `ExistsAsync(request.Pkid)` in the controller
first and return 409 on a duplicate, exactly like the duplicate-`RoleId` check.

### SQL — UPDATE

```sql
UPDATE dbo.PublishStatus
SET    Description     = @Description,
       IsDraft         = @IsDraft,
       IsPublished     = @IsPublished,
       IsDiscontinued  = @IsDiscontinued
WHERE  pkid = @Pkid;
```

`pkid` is the PK and is immutable — same shape as `AppRoleRepository.UpdateAsync`.

### SQL — DELETE dependents check

```sql
SELECT
    (SELECT COUNT(1) FROM dbo.Course     WHERE PublishStatus_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.Promotion2 WHERE PublishStatus_pkid = @Pkid);
```

Exposed as `GetDependentCountAsync(byte pkid)`, checked by the controller before
`DeleteAsync` — same shape as `AppRoleRepository.GetUserCountAsync`. `Course` and `Promotion2`
tables exist in the live DB (per `database/course.sql`, `database/promotion.sql`) even though
their CMS features aren't built; the repository queries them directly by fully-qualified name.

### N-N Sync Pattern

N/A — no junction tables.

### Special Column Notes

- `pkid` is `tinyint`, **not IDENTITY** — supplied by the client on create, validated for
  uniqueness the same way `AppRole.RoleId` is, and disabled (but still submitted) on edit.
- No `nchar`, `DateOnly`/`TimeOnly`, or computed columns.

---

## Frontend Notes

### Models

```ts
export interface PublishStatus {
  pkid: number;
  description: string;
  isDraft: boolean;
  isPublished: boolean;
  isDiscontinued: boolean;
}

/** Pkid is required and immutable after create — same treatment as AppRole.roleId. */
export interface PublishStatusRequest {
  pkid: number;
  description: string;
  isDraft: boolean;
  isPublished: boolean;
  isDiscontinued: boolean;
}

export interface PublishStatusQuery {
  keyword?: string | null;
  isDraft?: boolean | null;
  isPublished?: boolean | null;
  isDiscontinued?: boolean | null;
}
```

### Delete Confirmation Message

No dedicated name field beyond `Description`, so:

```
確定要刪除主代碼 <b>${item.pkid}</b>「${item.description}」？
```

### Session Storage Keys

| Key | Contents |
|-----|----------|
| `publish-status-list-filters` | Last query filter values |
| `publish-status-list-sort` | `{ sortField, sortOrder }` |
| `publish-status-list-page` | `{ first, rows }` |

No incoming cross-entity query params (no built feature links into this list yet).

### Lookup Binding in List

N/A — `PublishStatus` has no FK columns to resolve into labels.

### Date Handling

N/A — no date/datetime columns.

### Special Form Behaviors

- **Pkid input**: a required numeric field (`p-inputnumber`, `min=0`, `max=255`, no grouping),
  shown and editable only on **add**. On **edit**, disable the control (like `roleId` in
  `AppRoleForm`) and submit it via `form.getRawValue()` so the immutable PK still reaches the
  request body.
- The three bit columns (`IsDraft`, `IsPublished`, `IsDiscontinued`) are independent checkboxes
  (`p-checkbox`) — the schema does not constrain them to be mutually exclusive, so the form
  doesn't enforce that either.

### Sub-panels (edit mode only)

N/A — no child entities to manage inline.
