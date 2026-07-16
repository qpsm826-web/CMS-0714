/** One entry in a record's Row Audit history, from `GET /api/rowaudit`. */
export interface RowAuditEntry {
  /** When the change happened (server local time; no timezone suffix). */
  dateTime: string;
  /** The user who made the change, or "system". */
  userName: string;
  /** "Insert" | "Update" | "Delete". */
  actionType: string;
  /** First string column (insert/delete) or the changed-column list (update). */
  actionDesc: string | null;
}
