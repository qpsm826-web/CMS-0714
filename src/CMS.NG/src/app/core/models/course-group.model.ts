/** Response model — dbo.CourseGroup (PK = pkid, smallint IDENTITY). */
export interface CourseGroup {
  pkid: number;
  description: string;
}

/** Write DTO. Pkid is IDENTITY — ignored on create, immutable after. */
export interface CourseGroupRequest {
  pkid: number;
  description: string;
}

/** Search DTO. */
export interface CourseGroupQuery {
  keyword?: string | null;
}
