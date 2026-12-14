import { formatDate } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';

/**
 * Named date/time formats of the app (bs-BA), so every list and details page writes dates the same way (#30).
 * Change a format here and it changes everywhere.
 */
export const APP_DATE_FORMATS = {
  /** 14.12.2026. 09:05 */
  datetime: 'dd.MM.yyyy. HH:mm',
  /** 14.12.2026. */
  date: 'dd.MM.yyyy.',
  /** 09:05 */
  time: 'HH:mm',
  /** 14.12. 09:05 (this year, little space) */
  short: 'dd.MM. HH:mm'
} as const;

export type AppDateFormat = keyof typeof APP_DATE_FORMATS;

/** ISO text without a zone at the end ("2026-12-14T08:05:00"), e.g. a DateTime from the API */
const ISO_WITHOUT_ZONE = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d+)?)?$/;

/**
 * The API sends times in UTC. If the text has no zone (no "Z" or "+01:00"), the browser would read it
 * as LOCAL time and show it an hour off; so such text is read as UTC.
 */
export function parseApiDate(value: string | Date): Date {
  if (value instanceof Date) return value;
  return new Date(ISO_WITHOUT_ZONE.test(value) ? `${value}Z` : value);
}

/**
 * Date and time by the regional settings (bs-BA), in the user's local time zone.
 *
 *   {{ r.reportedAtUtc | appDate }}                → 14.12.2026. 09:05
 *   {{ r.flightDepartureTimeUtc | appDate: 'date' }} → 14.12.2026.
 *   {{ rate.validFromUtc | appDate: 'date' : 'UTC' }} → the UTC calendar day (for values that are a "day", not a moment)
 *
 * Pure pipe: the result depends only on the inputs, so Angular runs it again only when they change.
 * The locale (LOCALE_ID = bs-BA) is fixed for the whole app (core/locale/app-locale.ts).
 */
@Pipe({
  name: 'appDate',
  standalone: false
})
export class AppDatePipe implements PipeTransform {
  private locale = inject(LOCALE_ID);

  transform(value: string | Date | null | undefined, format: AppDateFormat = 'datetime', timezone?: string): string {
    if (value === null || value === undefined || value === '') return '';

    const date = parseApiDate(value);
    if (Number.isNaN(date.getTime())) return '';

    return formatDate(date, APP_DATE_FORMATS[format], this.locale, timezone);
  }
}
