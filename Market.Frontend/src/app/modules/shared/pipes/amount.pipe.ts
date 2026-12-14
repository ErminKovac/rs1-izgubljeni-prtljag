import { formatCurrency, getCurrencySymbol, getNumberOfCurrencyDigits } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';

/**
 * An amount IN A GIVEN CURRENCY, by the regional settings (#30):
 *
 *   {{ 1234.5 | amount }}          → 1.234,50 KM   (BAM is the default)
 *   {{ 1234.5 | amount: 'EUR' }}   → 1.234,50 €
 *   {{ 12 | amount: 'EUR' : 0 }}   → 12 €
 *
 * Difference from the "money" pipe: money takes an amount in KM and CONVERTS it into the currency chosen in the
 * header (shop prices). amount does not convert anything: compensation is paid in KM or EUR (#17) and must be shown
 * in exactly that currency.
 */
@Pipe({
  name: 'amount',
  standalone: false
})
export class AmountPipe implements PipeTransform {
  private locale = inject(LOCALE_ID);

  transform(value: number | null | undefined, currencyCode: string = 'BAM', decimals?: number): string {
    if (value === null || value === undefined || Number.isNaN(value)) return '';

    const code = currencyCode.toUpperCase();
    // decimals of the currency from Angular's data (BAM 2, EUR 2, JPY 0) unless given
    const digits = decimals ?? getNumberOfCurrencyDigits(code);
    // "narrow": KM for BAM in bs-BA, € for EUR
    const symbol = getCurrencySymbol(code, 'narrow', this.locale);

    return formatCurrency(value, this.locale, symbol, code, `1.${digits}-${digits}`);
  }
}
