/**
 * Datum + vrijeme (lokalno vrijeme korisnika) između forme i API-ja.
 *
 * Forma ima dva polja: datum iz mat-datepickera (Date u lokalnoj ponoći) i vrijeme iz
 * <input type="time"> ("HH:mm"). API radi sa UTC trenutkom ("...Z"). Primjer (Sarajevo, zima):
 *
 *   20.12.2026. + "10:30" → combineDateAndTime(...) → Date 10:30 lokalno → toISOString()
 *   → "2026-12-20T09:30:00.000Z"
 *
 * Obrnuto (uređivanje): new Date("2026-12-20T09:30:00Z") → toDateOnly(...) i toTimeString(...).
 * Za kalendarski datum BEZ vremena (npr. kurs važi od) koristi utc-date.ts.
 */

/** datum (lokalna ponoć) + "HH:mm" → Date u lokalnom vremenu; null ako nešto fali */
export function combineDateAndTime(date: Date | null | undefined, time: string | null | undefined): Date | null {
  const match = /^(\d{1,2}):(\d{2})$/.exec(time ?? '');
  if (!date || !match) {
    return null;
  }
  return new Date(date.getFullYear(), date.getMonth(), date.getDate(), +match[1], +match[2]);
}

/** Date → "HH:mm" za <input type="time"> */
export function toTimeString(date: Date): string {
  return `${String(date.getHours()).padStart(2, '0')}:${String(date.getMinutes()).padStart(2, '0')}`;
}

/** Date → kalendarski dan (lokalna ponoć) za datepicker */
export function toDateOnly(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

/**
 * Jedan kalendarski dan korisnika kao period u UTC-u, za filtere "od-do" na backendu:
 * od lokalne ponoći tog dana (uključivo) do lokalne ponoći sljedećeg dana (isključivo).
 * Npr. 15.12. u Sarajevu → { from: "2026-12-14T23:00:00.000Z", to: "2026-12-15T23:00:00.000Z" }
 */
export function localDayToUtcRange(date: Date): { from: string; to: string } {
  const start = new Date(date.getFullYear(), date.getMonth(), date.getDate());
  const end = new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);
  return { from: start.toISOString(), to: end.toISOString() };
}
