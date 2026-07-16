# Build Spec for CourseGroup
- database schema: `.\database\course.sql`

---

## Summary

`CourseGroup` is a simple top-level grouping entity used to categorize `Course` records (e.g.
"認證班", "養成班" style groupings) and is also referenced by `PartnerCourseGroup`. It carries a
single descriptive field. It has no outbound foreign keys of its own, but `Course.CourseGroup_pkid`
(nullable) and `PartnerCourseGroup.CourseGroup_pkid` (required) both carry a real FK constraint
against `CourseGroup.pkid`, so deletes must be blocked while any of those rows still reference the
group — even though the DB-level `FK_Course_CourseGroup` constraint is declared `ON DELETE CASCADE`,
the app never relies on that; it always checks dependents first and returns 409 (per the
never-cascade rule). Neither `Course` nor `PartnerCourseGroup` exist as scaffolded features yet, so
no cross-navigation buttons are wired up for them (same situation as `Partner.md`) — this can be
revisited once they are scaffolded.

| Item | Detail |
|------|--------|
| Primary Key | `pkid` smallint **IDENTITY** — server-generated, never client-supplied |
| Foreign Keys | None |
| Required Fields | `Description` |
| N-N Relationships | N/A |
| Primary-Foreign Links | `Course` (`CourseGroup_pkid`, nullable), `PartnerCourseGroup` (`CourseGroup_pkid`) both FK to `CourseGroup.pkid` (no child UI yet — see note above) |
| Query Filters | keyword (Description) |
| Default Sort | `pkid ASC` |

---

## Localization

### Chinese Table Name

- CourseGroup: 課程群組
- Description: 課程群組分類主資料

### Chinese Column Names

- pkid: 主代碼
- Description: 群組名稱

---

## Required Fields

Required (NOT NULL):
- `Description` (nvarchar(100))

Optional (nullable): none.

`pkid` is IDENTITY — excluded from Required/Optional since it is never user-entered.

---

## Foreign Keys

`CourseGroup` has no foreign key columns.

N/A

---

## Foreign-Primary Links

`CourseGroup` has no foreign key columns.

N/A

---

## Primary-Foreign Links

The following tables carry a real FK constraint against `CourseGroup.pkid`:

- **Course** (`CourseGroup_pkid`, nullable — DB declares `ON DELETE CASCADE`, but the app's delete
  guard still blocks with 409 rather than letting rows cascade-delete)
- **PartnerCourseGroup** (`CourseGroup_pkid`, required)

Neither table has a scaffolded feature (list/detail pages) in this app yet, so no "查看關聯資料"
navigation buttons are added to the CourseGroup list/detail pages for them. The relationship is
enforced purely at the delete-guard level (see Delete Guard below). Add the nav buttons once those
features exist, following the `Course.md` pattern (`Link to /{child-route}?courseGroupPkid={pkid}`).

---

## N-N Relationships

`CourseGroup` has no N-N junction tables of its own.

N/A

---

## Query Filters

- **keyword**: string
  - LIKE on `Description`

No FK, bool, or date columns exist on `CourseGroup`, so no other filters apply.

---

## Lookup Endpoints Required

`CourseGroup` is an FK target for `Course` and `PartnerCourseGroup` (both not yet built) — add the
slim lookup now per convention so those features can consume it later.

| Route | Status | Returns |
|-------|--------|---------|
| `GET /api/lookups/course-groups` | New | `CourseGroupLookup[]` — `Pkid`, `Description`, ordered by `pkid ASC` |

---

## API Endpoints

| Method | Route | Notes |
|--------|-------|-------|
| `GET` | `/api/course-groups` | List all |
| `POST` | `/api/course-groups/query` | Filtered query (body: `CourseGroupQuery`) |
| `GET` | `/api/course-groups/{id}` | Get by pkid (`id` is `short`) |
| `POST` | `/api/course-groups` | Create — `Pkid` in the request body is ignored; server generates it via `SCOPE_IDENTITY()` |
| `PUT` | `/api/course-groups` | Update (pkid from body, not route) |
| `DELETE` | `/api/course-groups/{id}` | 409 if any `Course`/`PartnerCourseGroup` rows still reference this group |

No auth exceptions — same anonymous access as `AppRole`/`Partner`/`PublishStatus`.

---

## Backend Notes

### Models

```csharp
public class CourseGroup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class CourseGroupRequest
{
    // IDENTITY PK: ignored on Create (server-generated via SCOPE_IDENTITY()).
    // Still present so PUT can carry the pkid in the body per the PUT-takes-PK-from-body rule.
    public short Pkid { get; set; }

    [Required]
    [StringLength(100)]
    public string Description { get; set; } = string.Empty;
}

public class CourseGroupQuery
{
    /// <summary>LIKE match against Description.</summary>
    public string? Keyword { get; set; }
}

public class CourseGroupLookup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}
```

### SQL — SELECT

```sql
SELECT  pkid        AS Pkid,
        Description AS Description
FROM    dbo.CourseGroup
```
Order by `pkid ASC` for both `GetAllAsync` and `QueryAsync`.

### SQL — INSERT

```sql
INSERT INTO dbo.CourseGroup (Description)
VALUES (@Description);
SELECT CAST(SCOPE_IDENTITY() AS smallint);
```
`pkid` is excluded — IDENTITY.

### SQL — UPDATE

```sql
UPDATE dbo.CourseGroup
SET    Description = @Description
WHERE  pkid = @Pkid
```

### N-N Sync Pattern

N/A — no N-N relationships.

### Special Column Notes

- No `nchar` columns — no `RTRIM()` needed.
- No `DateOnly`/`TimeOnly` columns.
- No computed columns.
- `Pkid` is IDENTITY: `CreateAsync` ignores `request.Pkid`, inserts without it, and reads back the
  new row via `SCOPE_IDENTITY()` (same shape as `PartnerRepository.CreateAsync`).

### Delete Guard

```sql
SELECT
    (SELECT COUNT(1) FROM dbo.Course             WHERE CourseGroup_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.PartnerCourseGroup WHERE CourseGroup_pkid = @Pkid)
```
Mirrors `PartnerRepository.GetDependentCountAsync`.

---

## Frontend Notes

### Delete Confirmation Message

```
確定要刪除主代碼 <b>${item.pkid}</b>「${item.description}」？
```

### Session Storage Keys

| Key | Contents |
|-----|----------|
| `course-group-list-filters` | Last query filter values |
| `course-group-list-sort` | `{ sortField, sortOrder }` |
| `course-group-list-page` | `{ first, rows }` |

No incoming cross-entity query params (no child feature exists yet to navigate from).

### Lookup Binding in List

N/A — `CourseGroup` has no FK columns of its own to resolve to labels.

### Date Handling

N/A — no date/datetime columns.

### Special Form Behaviors

- **No `pkid` form control.** Because `pkid` is a true IDENTITY column, the form never lets the
  user type it — same treatment as `Partner.pkid`. In edit mode the loaded `pkid` is kept in a
  component signal (not a form control) and spliced into the request payload on save; the
  detail/edit page displays it as a read-only label only.
- The only other field, `description`, is a plain reactive-form control.

### Sub-panels (edit mode only)

N/A.
