/** Helpers for the API's office-local date and time strings. No time zones are involved. */

const pad = (value: number): string => value.toString().padStart(2, '0');

/** A Date as "yyyy-MM-dd" in the browser's local time. */
export function toDateString(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function today(): string {
  return toDateString(new Date());
}

/** Combines "yyyy-MM-dd" and "HH:mm" into the "yyyy-MM-ddTHH:mm:00" form the API expects. */
export function toLocalDateTime(date: string, time: string): string {
  return `${date}T${time}:00`;
}

/** Minutes since midnight for an "HH:mm" value. */
export function toMinutes(time: string): number {
  const [hours, minutes] = time.split(':').map(Number);
  return hours * 60 + minutes;
}

/** Moves a "yyyy-MM-dd" date by a number of days (negative goes back). */
export function addDays(date: string, days: number): string {
  const result = new Date(`${date}T00:00:00`);
  result.setDate(result.getDate() + days);
  return toDateString(result);
}

/** True when a local date-time string from the API is at or before the current moment. */
export function isPast(localDateTime: string): boolean {
  return new Date(localDateTime).getTime() <= Date.now();
}
