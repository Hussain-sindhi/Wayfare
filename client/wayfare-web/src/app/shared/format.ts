const pad = (n: number) => String(n).padStart(2, '0');

/** "InApproval" -> "In approval", "PremiumEconomy" -> "Premium economy". */
export function humanize(value: string | null | undefined): string {
  if (!value) return '';
  const spaced = value.replace(/([a-z])([A-Z])/g, '$1 $2');
  return spaced.charAt(0).toUpperCase() + spaced.slice(1).toLowerCase();
}

/** A Date to "yyyy-MM-dd" using the LOCAL calendar day, so no timezone shift can move it to another day. */
export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** "2026-12-20" or "2026-12-20T00:00:00" to a local Date at midnight. */
export function fromIsoDate(value: string): Date {
  const [year, month, day] = value.slice(0, 10).split('-').map(Number);
  return new Date(year, month - 1, day);
}

/** The date part of an ISO string. */
export function dateOnly(value: string): string {
  return value.slice(0, 10);
}

/** The API sends UTC timestamps without a "Z". This adds it so the browser shows local time. */
export function asUtc(value: string | null | undefined): string | null {
  if (!value) return null;
  return /([zZ]|[+-]\d{2}:\d{2})$/.test(value) ? value : `${value}Z`;
}

export function startOfToday(): Date {
  const d = new Date();
  d.setHours(0, 0, 0, 0);
  return d;
}