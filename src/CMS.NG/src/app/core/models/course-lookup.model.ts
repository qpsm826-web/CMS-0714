/** Slim lookup projection of dbo.Course, for future FK dropdowns. */
export interface CourseLookup {
  pkid: number;
  courseId: string;
  title: string;
}
