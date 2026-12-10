import { AbstractControl, ValidationErrors } from '@angular/forms';

/**
 * Baggage tag rules, shared by found baggage (#8) and lost baggage reports (#6).
 * Same as BaggageTag.cs on the backend: both sides must store a tag the same way,
 * otherwise matching by tag (#9) would miss "TK 123 456" vs "tk123456".
 */
export const TAG_NUMBER_PATTERN = /^[A-Z0-9]{6,10}$/;

/** "tk 123 456" → "TK123456" */
export function normalizeTagNumber(value: string | null | undefined): string {
  return (value ?? '').replace(/\s+/g, '').toUpperCase();
}

/** Field validator: the tag is optional, but if typed it must have 6-10 letters/digits (spaces are ignored). */
export function tagNumberFormat(control: AbstractControl): ValidationErrors | null {
  const value = normalizeTagNumber(control.value);
  if (!value) {
    return null;
  }
  return TAG_NUMBER_PATTERN.test(value) ? null : { tagNumberFormat: true };
}
