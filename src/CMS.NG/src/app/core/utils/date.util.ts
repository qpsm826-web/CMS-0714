/**
 * Serializes a Date to a `date`-only ISO string ("yyyy-MM-dd") using local date components.
 * Never use `d.toISOString().split('T')[0]` — that converts to UTC first, causing an
 * off-by-one date for UTC+8 users.
 */
export function toIso(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

/** Parses a `date`-only ISO string ("yyyy-MM-dd") into a local Date (midnight, local time). */
export function fromIso(iso: string): Date {
  const [year, month, day] = iso.split('-').map(Number);
  return new Date(year, month - 1, day);
}
