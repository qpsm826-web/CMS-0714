# TODOS

Deferred work with context. Format: What / Why / Pros / Cons / Context / Effort / Priority /
Depends on.

## Course-list row 匯出 PDF action
- **What:** Add a per-row export action on the course list so admins can export without
  opening the detail page.
- **Why:** Saves a navigation step once PDF export is a routine workflow.
- **Pros:** Faster bulk-ish workflow; reuses the exact service method and confirm logic.
- **Cons:** Second entry point to maintain; clutters an already dense list page.
- **Context:** Deferred from the course-PDF review (E2, 2026-07-16) — deliberately not
  built until the requester validates the v1 template from the detail page.
- **Effort:** S (human) → S (CC). **Priority:** P3.
- **Depends on:** v1 template accepted by the requester.

## Export-time 備註 (remarks) parameter
- **What:** Optional free-text remarks accepted at export time and rendered in a dedicated
  PDF block; small pre-download dialog on the frontend.
- **Why:** Escape hatch if real course sheets turn out to vary per partner.
- **Pros:** Absorbs per-partner variation without template forks.
- **Cons:** Caller-controlled text in a partner-facing artifact (cap length, sanitize);
  invites scope creep toward a template editor.
- **Context:** Reserved by the design doc pending variance evidence; the diff-the-sheets
  assignment was skipped (premise gate 2026-07-16), so evidence now comes from requester
  iteration. Use a POST body, not a GET query string — long CJK text in URLs is a smell
  (CEO F9). Tripwire: if template churn persists past the budgeted 2–3 iteration cycles,
  evaluate .docx export instead (CEO F2/F6).
- **Effort:** S/M (human) → S (CC). **Priority:** P3.
- **Depends on:** evidence of per-partner variation from requester iteration.

## Batch / per-partner course-sheet export
- **What:** Export all courses of a partner (or a selected set) as one PDF or a zip.
- **Why:** Partner-catalogue use case; the natural platform step after single-course export.
- **Pros:** Builds on Documents/ + fonts + license wiring already shipped; high leverage
  for partner-facing teams.
- **Cons:** Long-running render needs progress UX; memory for large batches; product
  questions (one file vs zip, ordering, cover page).
- **Context:** Deferred from the course-PDF review (E6, 2026-07-16) as the platform phase.
- **Effort:** M (human) → S/M (CC). **Priority:** P3.
- **Depends on:** v1 shipped and adopted (see the day-30 adoption check).

## Upgrade published-status detection to a pkid constant
- **What:** Replace the interim `publishStatus.description === '已發布'` check (confirm
  dialog trigger) with a confirmed `publishStatusPkid` constant.
- **Why:** Description strings are data, not contract; a wording edit would silently change
  which courses get the safety confirm.
- **Pros:** Deterministic; survives description edits.
- **Cons:** Requires the requester/DBA to name the canonical pkid; constant needs a comment
  pointing at the PublishStatus table.
- **Context:** Open Question 5 of the design doc; interim heuristic fails safe (unknown
  status → confirm dialog shows). Eng review G8, 2026-07-16.
- **Effort:** S (human) → S (CC). **Priority:** P3.
- **Depends on:** requester confirms the production PublishStatus values.

## Security (deferred from /cso audit 2026-07-16)

Source reports: `.gstack/security-reports/2026-07-16-144043.json`, `.gstack/security-reports/2026-07-16-144705.json`

- [ ] **[security][MEDIUM] Unsalted single-round SHA-256 password hashing** — `src/CMS.API/Security/PasswordHasher.cs:14`.
  Migrate to PBKDF2 (`Rfc2898DeriveBytes`) or bcrypt. `AppUser.PasswordHash` is `nvarchar(800)` — room for an
  encoded KDF string, no schema change. Upgrade lazily on next login/change-password (verify old SHA-256, re-store
  as PBKDF2). Coordinate the format change with any other app that authenticates the same `AppUser` rows.
  Risk: any leak of `dbo.AppUser` (backup/dump/insider/SQLi) exposes trivially crackable hashes.

- [ ] **[security][advisory] Validate JWT signing-key strength** — confirm `SysConfig.appConfig.symmetricSecurityKey`
  is >=32 random bytes. A short/guessable key lets a token holder brute-force HS256 offline and forge an Admin token.

- [ ] **[security][advisory] Rate-limit `POST /api/auth/login`** — no per-endpoint throttling today; compounds the
  fast-hashing risk for online password guessing.

- [ ] **[security][advisory] Confirm the flat editor trust model** — content controllers (Courses / CourseGroups /
  Partners / FeaturedPromoItems) require authentication but no specific role, so every issued token can edit all
  content. Intended per CLAUDE.md; confirm it matches intent since there is no lower-privilege editor tier.

- [ ] **[chore] Add `.gstack/` to `.gitignore`** — keeps local security reports out of version control.
