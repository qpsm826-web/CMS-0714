# Build Spec for Course
- database schema: `.\database\course.sql`

---

## Summary

`Course` is the central entity of the `course` sub-system, representing a training course offered
by a partner. It carries full descriptive content (objective, outline, prerequisites), scheduling
dates, pricing, and display metadata. It has three outbound FKs (`Partner`, `CourseGroup` nullable,
`PublishStatus` — all three already scaffolded features in this app) and two N-N relationships
(`Certification` via `CourseInCertification`, `JobCategory` via `CourseJobCategories` — neither
`Certification` nor `JobCategory` is a scaffolded feature yet, so they are consumed purely as
lookup lists for multiselect pickers, same situation as `AppUser` inside `AppRole`). Five other
tables (`CourseFAQ`, `CourseInCertification`, `CourseJobCategories`, `CourseRelatedLink`,
`HotCourse`) carry a real FK against `Course.pkid`; none of them are scaffolded features, so
(other than the two N-N tables, which are actively managed) no child-list nav buttons are wired up
yet — same deferred treatment `CourseGroup.md`/`Partner.md` used for their own dependents.

| Item | Detail |
|------|--------|
| Primary Key | `pkid` int **IDENTITY** — server-generated, never client-supplied |
| Foreign Keys | `Partner_pkid` → `Partner.pkid`; `CourseGroup_pkid` → `CourseGroup.pkid` (nullable); `PublishStatus_pkid` → `PublishStatus.pkid` |
| Required Fields | `Title`, `CourseId`, `ProdCourseId`, `FriendlyUrl`, `DisplayOrder`, `Partner_pkid`, `PublishStatus_pkid`, `ScheduleOn`, `ScheduleOff`, `Hour`, `ListPrice`, `LearningCredit`, `CanRepeat` |
| N-N Relationships | `CourseInCertification` (Course ↔ Certification); `CourseJobCategories` (Course ↔ JobCategory) |
| Primary-Foreign Links | `CourseFAQ`, `CourseRelatedLink`, `HotCourse` reference `Course_pkid` (no child UI yet — see note above) |
| Query Filters | keyword (Title, OfficialTitle, CourseId, ProdCourseId, FriendlyUrl), Partner_pkid, CourseGroup_pkid, PublishStatus_pkid, ScheduleOn range, ScheduleOff range, CanRepeat |
| Default Sort | `DisplayOrder ASC, pkid ASC` |

---

## Localization

### Chinese Table Name

- Course: 課程
- Description: 訓練課程主資料

### Chinese Column Names

- pkid: 主代碼
- DisplayOrder: 顯示順序
- CourseId: 簡介代碼
- ProdCourseId: 科目代碼
- Title: 課程名稱
- OfficialTitle: 官方名稱
- FriendlyUrl: 友善網址
- Partner_pkid: 原廠
- CourseGroup_pkid: 課程群組
- PublishStatus_pkid: 上架狀態
- ScheduleOn: 上架日期
- ScheduleOff: 下架日期
- Hour: 時數
- ListPrice: 定價
- LearningCredit: 點數
- Material: 教材
- Objective: 課程目標
- Target: 適合對象
- Prerequisites: 先備知識
- Outline: 課程大綱
- TowardCertOrExam: 考證資訊
- Note: 備註
- OtherInfo: 其他資訊
- CanRepeat: 允許重聽
- Certifications (n-n): 相關認證
- JobCategories (n-n): 相關職務類別

---

## Required Fields

Required (NOT NULL):
- `Title` (nvarchar(200))
- `CourseId` (varchar(50))
- `ProdCourseId` (varchar(50))
- `FriendlyUrl` (nvarchar(100))
- `DisplayOrder` (int)
- `Partner_pkid` (smallint)
- `PublishStatus_pkid` (tinyint)
- `ScheduleOn` (date)
- `ScheduleOff` (date)
- `Hour` (smallint — default 0)
- `ListPrice` (decimal(9,0) — default 0)
- `LearningCredit` (decimal(9,1) — default 0)
- `CanRepeat` (bit — default 0)

Optional (nullable):
- `OfficialTitle` (nvarchar(300))
- `CourseGroup_pkid` (smallint)
- `Material` (nvarchar(500))
- `Objective` (nvarchar(4000))
- `Target` (nvarchar(500))
- `Prerequisites` (nvarchar(4000))
- `Outline` (nvarchar(max))
- `TowardCertOrExam` (nvarchar(max))
- `Note` (nvarchar(4000))
- `OtherInfo` (nvarchar(4000))

`pkid` is IDENTITY — excluded from Required/Optional since it is never user-entered.

---

## Foreign Keys

- **Partner_pkid** → `Partner.pkid`
  - Not nullable.
  - Option label = `Name`
  - Order by `DisplayOrder ASC`
  - Lookup: `GET /api/lookups/partners` (exists)

- **CourseGroup_pkid** → `CourseGroup.pkid` (nullable — allow null / "無" option)
  - Option label = `Description`
  - Order by `pkid ASC`
  - Lookup: `GET /api/lookups/course-groups` (exists)

- **PublishStatus_pkid** → `PublishStatus.pkid`
  - Not nullable.
  - Option label = `Description`
  - Order by `pkid ASC`
  - Lookup: `GET /api/lookups/publish-statuses` (exists)

---

## Foreign-Primary Links

`Partner`, `CourseGroup`, and `PublishStatus` are all already-scaffolded features, so real
navigation links are shown (unlike `CourseGroup.md`/`Partner.md`, which had to defer this):

- **Partner_pkid**: link to `/partners/{partnerPkid}` (detail page) — shown in list, detail, and
  form pages.
- **CourseGroup_pkid**: link to `/course-groups/{courseGroupPkid}` — only when not null.
- **PublishStatus_pkid**: link to `/publish-statuses/{publishStatusPkid}`.

---

## Primary-Foreign Links

The following tables carry a real FK constraint against `Course.pkid`:

- **CourseFAQ** (`Course_pkid`)
- **CourseRelatedLink** (`Course_pkid`)
- **HotCourse** (`Course_pkid`)

(`CourseInCertification` and `CourseJobCategories` also FK to `Course.pkid`, but they are pure N-N
junction tables — see N-N Relationships below, not listed again here.)

None of `CourseFAQ`, `CourseRelatedLink`, `HotCourse` have a scaffolded feature (list/detail pages)
in this app yet, so no "查看關聯資料" navigation buttons are added to the Course list/detail pages
for them, matching the deferred treatment in `CourseGroup.md`/`Partner.md`. Add the nav buttons
once those features exist.

---

## N-N Relationships

### CourseInCertification — Course ↔ Certification

Junction table: `CourseInCertification` (`Course_pkid`, `Certification_pkid`) — composite PK, no
extra columns.

- **Form (edit + new)**: `p-multiselect` to pick Certifications. Option label = `Title` (RTRIM'd —
  `Certification.Title` is `nchar(100)`), ordered by `Partner_pkid ASC, Title ASC`.
- Load options via `GET /api/lookups/certifications` (**new**).
- **Detail view**: display the associated Certification titles as a chip/tag list (or comma list).
- Sync pattern on save: `DELETE FROM CourseInCertification WHERE Course_pkid = @Pkid` then bulk
  `INSERT` from the submitted list — same delete-then-reinsert shape as
  `AppRoleRepository.ReplaceUsersAsync`.
- `CertificationPkids` (`List<int>`) carried in `CourseRequest`; `Certifications`
  (`List<CertificationLookup>`) and `CertificationCount` (`int`) populated on `GetById` only
  (mirrors `AppRole.Users`/`UserCount`).

### CourseJobCategories — Course ↔ JobCategory

Junction table: `CourseJobCategories` (`Course_pkid`, `JobCategory_pkid`) — composite PK, no extra
columns.

- **Form (edit + new)**: `p-multiselect` to pick JobCategories. Option label = `Description`,
  ordered by `pkid ASC`.
- Load options via `GET /api/lookups/job-categories` (**new**).
- **Detail view**: display the associated JobCategory descriptions as a chip/tag list.
- Sync pattern on save: `DELETE FROM CourseJobCategories WHERE Course_pkid = @Pkid` then bulk
  `INSERT` from the submitted list.
- `JobCategoryPkids` (`List<short>`) carried in `CourseRequest`; `JobCategories`
  (`List<JobCategoryLookup>`) and `JobCategoryCount` (`int`) populated on `GetById` only.

---

## Query Filters

- **keyword**: string
  - LIKE on `Title`, `OfficialTitle`, `CourseId`, `ProdCourseId`, `FriendlyUrl`

- **Partner_pkid**: `short?`
  - Exact match on `Partner_pkid`
  - Lookup: `GET /api/lookups/partners`, option label = `Name`, order by `DisplayOrder ASC`

- **CourseGroup_pkid**: `short?`
  - Exact match on `CourseGroup_pkid`
  - Lookup: `GET /api/lookups/course-groups`, option label = `Description`, order by `pkid ASC`

- **PublishStatus_pkid**: `byte?`
  - Exact match on `PublishStatus_pkid`
  - Lookup: `GET /api/lookups/publish-statuses`, option label = `Description`, order by `pkid ASC`

- **ScheduleOn**: date range
  - `ScheduleOn` BETWEEN `ScheduleOnFrom` and `ScheduleOnTo` (both inclusive, both optional)

- **ScheduleOff**: date range
  - `ScheduleOff` BETWEEN `ScheduleOffFrom` and `ScheduleOffTo` (both inclusive, both optional)

- **CanRepeat**: `bool?`
  - Exact match, tri-state (null = no filter)

---

## Lookup Endpoints Required

| Route | Status | Returns |
|-------|--------|---------|
| `GET /api/lookups/partners` | Exists | `PartnerLookup[]` |
| `GET /api/lookups/course-groups` | Exists | `CourseGroupLookup[]` |
| `GET /api/lookups/publish-statuses` | Exists | `PublishStatusLookup[]` |
| `GET /api/lookups/certifications` | **New** | `CertificationLookup[]` — `Pkid`, `Title` (RTRIM'd), `PartnerPkid`, ordered by `Partner_pkid ASC, Title ASC` |
| `GET /api/lookups/job-categories` | **New** | `JobCategoryLookup[]` — `Pkid`, `Description`, ordered by `pkid ASC` |
| `GET /api/lookups/courses` | **New** | `CourseLookup[]` — `Pkid`, `CourseId`, `Title`, ordered by `CourseId ASC` (added proactively per convention — `Course` will be an FK target for `CourseFAQ`/`CourseRelatedLink`/`HotCourse` once those are scaffolded) |

---

## API Endpoints

| Method | Route | Notes |
|--------|-------|-------|
| `GET` | `/api/courses` | List all |
| `POST` | `/api/courses/query` | Filtered query (body: `CourseQuery`) |
| `GET` | `/api/courses/{id}` | Get by pkid (`id` is `int`) — includes N-N lists/counts and nav objects |
| `POST` | `/api/courses` | Create — `Pkid` in the request body is ignored; server generates it via `SCOPE_IDENTITY()` |
| `PUT` | `/api/courses` | Update (pkid from body, not route) |
| `DELETE` | `/api/courses/{id}` | 409 if any `CourseFAQ`/`CourseRelatedLink`/`HotCourse` rows still reference this course (n-n junction rows `CourseInCertification`/`CourseJobCategories` are simply deleted, not counted as blocking dependents, since they belong to Course itself) |

No auth exceptions — same anonymous access as `AppRole`/`Partner`/`CourseGroup`/`PublishStatus`.

---

## Backend Notes

### Models

```csharp
public class Course
{
    public int Pkid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? OfficialTitle { get; set; }
    public string CourseId { get; set; } = string.Empty;
    public string ProdCourseId { get; set; } = string.Empty;
    public string FriendlyUrl { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public short PartnerPkid { get; set; }
    public short? CourseGroupPkid { get; set; }
    public byte PublishStatusPkid { get; set; }
    public DateOnly ScheduleOn { get; set; }
    public DateOnly ScheduleOff { get; set; }
    public short Hour { get; set; }
    public decimal ListPrice { get; set; }
    public decimal LearningCredit { get; set; }
    public string? Material { get; set; }
    public string? Objective { get; set; }
    public string? Target { get; set; }
    public string? Prerequisites { get; set; }
    public string? Outline { get; set; }
    public string? TowardCertOrExam { get; set; }
    public string? Note { get; set; }
    public string? OtherInfo { get; set; }
    public bool CanRepeat { get; set; }

    // Nav objects — multi-mapped from JOINs, populated on every read.
    public PartnerLookup? Partner { get; set; }
    public CourseGroupLookup? CourseGroup { get; set; }
    public PublishStatusLookup? PublishStatus { get; set; }

    // N-N — counts populated on every read; full lists only on GetById.
    public int CertificationCount { get; set; }
    public int JobCategoryCount { get; set; }
    public List<CertificationLookup> Certifications { get; set; } = [];
    public List<JobCategoryLookup> JobCategories { get; set; } = [];
}

public class CourseRequest
{
    // IDENTITY PK: ignored on Create (server-generated via SCOPE_IDENTITY()).
    // Still present so PUT can carry the pkid in the body per the PUT-takes-PK-from-body rule.
    public int Pkid { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(300)]
    public string? OfficialTitle { get; set; }

    [Required, StringLength(50)]
    public string CourseId { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string ProdCourseId { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FriendlyUrl { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public short PartnerPkid { get; set; }
    public short? CourseGroupPkid { get; set; }
    public byte PublishStatusPkid { get; set; }

    public DateOnly ScheduleOn { get; set; }
    public DateOnly ScheduleOff { get; set; }

    public short Hour { get; set; }
    public decimal ListPrice { get; set; }
    public decimal LearningCredit { get; set; }

    [StringLength(500)]
    public string? Material { get; set; }
    [StringLength(4000)]
    public string? Objective { get; set; }
    [StringLength(500)]
    public string? Target { get; set; }
    [StringLength(4000)]
    public string? Prerequisites { get; set; }
    public string? Outline { get; set; }
    public string? TowardCertOrExam { get; set; }
    [StringLength(4000)]
    public string? Note { get; set; }
    [StringLength(4000)]
    public string? OtherInfo { get; set; }

    public bool CanRepeat { get; set; }

    public List<int> CertificationPkids { get; set; } = [];
    public List<short> JobCategoryPkids { get; set; } = [];
}

public class CourseQuery
{
    /// <summary>LIKE match against Title, OfficialTitle, CourseId, ProdCourseId, FriendlyUrl.</summary>
    public string? Keyword { get; set; }
    public short? PartnerPkid { get; set; }
    public short? CourseGroupPkid { get; set; }
    public byte? PublishStatusPkid { get; set; }
    public DateOnly? ScheduleOnFrom { get; set; }
    public DateOnly? ScheduleOnTo { get; set; }
    public DateOnly? ScheduleOffFrom { get; set; }
    public DateOnly? ScheduleOffTo { get; set; }
    public bool? CanRepeat { get; set; }
}

public class CertificationLookup
{
    public int Pkid { get; set; }
    public string Title { get; set; } = string.Empty;
    public short PartnerPkid { get; set; }
}

public class JobCategoryLookup
{
    public short Pkid { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class CourseLookup
{
    public int Pkid { get; set; }
    public string CourseId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}
```

### SQL — SELECT

Multi-map JOIN against `Partner`, `CourseGroup` (LEFT — nullable FK), `PublishStatus`, plus
correlated subqueries for the N-N counts:

```sql
SELECT  c.pkid                    AS Pkid,
        c.Title                  AS Title,
        c.OfficialTitle          AS OfficialTitle,
        c.CourseId               AS CourseId,
        c.ProdCourseId           AS ProdCourseId,
        c.FriendlyUrl            AS FriendlyUrl,
        c.DisplayOrder           AS DisplayOrder,
        c.Partner_pkid           AS PartnerPkid,
        c.CourseGroup_pkid       AS CourseGroupPkid,
        c.PublishStatus_pkid     AS PublishStatusPkid,
        c.ScheduleOn             AS ScheduleOn,
        c.ScheduleOff            AS ScheduleOff,
        c.Hour                   AS Hour,
        c.ListPrice              AS ListPrice,
        c.LearningCredit         AS LearningCredit,
        c.Material               AS Material,
        c.Objective              AS Objective,
        c.Target                 AS Target,
        c.Prerequisites          AS Prerequisites,
        c.Outline                AS Outline,
        c.TowardCertOrExam       AS TowardCertOrExam,
        c.Note                   AS Note,
        c.OtherInfo              AS OtherInfo,
        c.CanRepeat              AS CanRepeat,
        p.pkid                   AS Pkid,   p.Name        AS Name,
        cg.pkid                  AS Pkid,   cg.Description AS Description,
        ps.pkid                  AS Pkid,   ps.Description AS Description,
        (SELECT COUNT(1) FROM dbo.CourseInCertification ic WHERE ic.Course_pkid = c.pkid) AS CertificationCount,
        (SELECT COUNT(1) FROM dbo.CourseJobCategories jc WHERE jc.Course_pkid = c.pkid) AS JobCategoryCount
FROM    dbo.Course c
JOIN    dbo.Partner p ON p.pkid = c.Partner_pkid
LEFT JOIN dbo.CourseGroup cg ON cg.pkid = c.CourseGroup_pkid
JOIN    dbo.PublishStatus ps ON ps.pkid = c.PublishStatus_pkid
```

Multi-map with Dapper's `QueryAsync<Course, PartnerLookup, CourseGroupLookup, PublishStatusLookup,
Course>(..., splitOn: "Pkid,Pkid,Pkid")` — `CourseGroup` param comes back `null` when
`CourseGroup_pkid` is null (map to `null` explicitly, Dapper won't do it automatically for a LEFT
JOIN row of all-NULL unless the splitOn column itself is NULL, which `cg.pkid` will be).

Order by `DisplayOrder ASC, c.pkid ASC` for both `GetAllAsync` and `QueryAsync`.

### SQL — INSERT

```sql
INSERT INTO dbo.Course
    (Title, OfficialTitle, CourseId, ProdCourseId, FriendlyUrl, DisplayOrder,
     Partner_pkid, CourseGroup_pkid, PublishStatus_pkid, ScheduleOn, ScheduleOff,
     Hour, ListPrice, LearningCredit, Material, Objective, Target, Prerequisites,
     Outline, TowardCertOrExam, Note, OtherInfo, CanRepeat)
VALUES
    (@Title, @OfficialTitle, @CourseId, @ProdCourseId, @FriendlyUrl, @DisplayOrder,
     @PartnerPkid, @CourseGroupPkid, @PublishStatusPkid, @ScheduleOn, @ScheduleOff,
     @Hour, @ListPrice, @LearningCredit, @Material, @Objective, @Target, @Prerequisites,
     @Outline, @TowardCertOrExam, @Note, @OtherInfo, @CanRepeat);
SELECT CAST(SCOPE_IDENTITY() AS int);
```
`pkid` is excluded — IDENTITY.

### SQL — UPDATE

Same column list as INSERT (minus `pkid`), `WHERE pkid = @Pkid`.

### N-N Sync Pattern

Inside the same transaction as the INSERT/UPDATE (mirrors `AppRoleRepository.ReplaceUsersAsync`):

```sql
DELETE FROM dbo.CourseInCertification WHERE Course_pkid = @Pkid;
-- bulk INSERT (Course_pkid, Certification_pkid) for each id in CertificationPkids

DELETE FROM dbo.CourseJobCategories WHERE Course_pkid = @Pkid;
-- bulk INSERT (Course_pkid, JobCategory_pkid) for each id in JobCategoryPkids
```

### Special Column Notes

- `Certification.Title` is `nchar(100)` — always `RTRIM()` in the `certifications` lookup SELECT.
- `DateOnly` columns `ScheduleOn`/`ScheduleOff` — type handlers already registered in `Program.cs`
  (`DateOnlyTypeHandler`), no new registration needed.
- No computed columns.
- `Pkid` is IDENTITY: `CreateAsync` ignores `request.Pkid`, inserts without it, reads back via
  `SCOPE_IDENTITY()` (same shape as `PartnerRepository.CreateAsync`).
- `Hour`, `ListPrice`, `LearningCredit`, `CanRepeat` all have DB-level default constraints (`0` /
  `0` / `0` / `false`) — the C# model defaults already match, no special handling needed since the
  form always sends an explicit value.

### Delete Guard

```sql
SELECT
    (SELECT COUNT(1) FROM dbo.CourseFAQ         WHERE Course_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.CourseRelatedLink WHERE Course_pkid = @Pkid) +
    (SELECT COUNT(1) FROM dbo.HotCourse         WHERE Course_pkid = @Pkid)
```
Mirrors `PartnerRepository.GetDependentCountAsync`. `CourseInCertification`/`CourseJobCategories`
rows are not counted — they belong to Course's own N-N relationships and are deleted along with the
course (`DELETE FROM CourseInCertification/CourseJobCategories WHERE Course_pkid = @Pkid` runs
immediately before the `DELETE FROM Course` in `DeleteAsync`).

---

## Frontend Notes

### Delete Confirmation Message

```
確定要刪除主代碼 <b>${item.pkid}</b>「${item.courseId} ${item.title}」？
```

### Session Storage Keys

| Key | Contents |
|-----|----------|
| `course-list-filters` | Last query filter values |
| `course-list-sort` | `{ sortField, sortOrder }` |
| `course-list-page` | `{ first, rows }` |

No incoming cross-entity query params yet (no child feature exists yet to navigate from — see
Primary-Foreign Links above).

### Lookup Binding in List

List table shows `partner.name`, `courseGroup.description`, `publishStatus.description` directly
from the nav objects already embedded in the `Course` response — no separate `forkJoin` needed for
those three (unlike a plain FK-pkid design). The filter drawer's three FK dropdowns still need
their own `forkJoin` of `getPartners()` / `getCourseGroups()` / `getPublishStatuses()` on init to
populate `p-select` options.

### Date Handling

- `ScheduleOn` / `ScheduleOff`: `p-datepicker`, convert ISO string ↔ `Date` on load/save using
  `core/utils/date.util.ts`'s `toIso()` (local date components, never `toISOString()`).
- Query filter drawer: two `p-datepicker` range pairs (`scheduleOnFrom`/`scheduleOnTo`,
  `scheduleOffFrom`/`scheduleOffTo`).

### Special Form Behaviors

- **No `pkid` form control.** True IDENTITY column — loaded into a component signal in edit mode,
  spliced into the save payload, shown as a read-only label (not rendered in add mode). Same
  treatment as `Partner.pkid`/`CourseGroup.pkid`.
- `partnerPkid` / `courseGroupPkid` / `publishStatusPkid`: `p-select` controls, options loaded via
  `forkJoin` of the three lookup endpoints on init (same shape as `AppRoleForm`'s
  `lookupService.getAppUsers()` call, extended to three parallel lookups plus the record fetch).
  `courseGroupPkid` allows a null/"無" option; the other two are required.
  `[filter]="true"` on all three (all comfortably under 100 options, so no `virtualScroll`).
- `certificationPkids` / `jobCategoryPkids`: `p-multiselect` controls, options loaded in the same
  `forkJoin`. `[maxSelectedLabels]="9999"`, chips wrapped via `::ng-deep` per convention.
- `outline` / `towardCertOrExam`: `textarea` (`nvarchar(max)`, no `maxlength` attribute since the
  column is unbounded); `material` / `objective` / `target` / `prerequisites` / `note` /
  `otherInfo`: `textarea` with `maxlength` matching the column size.
- `canRepeat`: `p-checkbox` / `p-toggleswitch`.

### Sub-panels (edit mode only)

N/A — `CourseFAQ` and `CourseRelatedLink` are not scaffolded features yet (see Primary-Foreign
Links above); no inline sub-panels are added in this pass.
