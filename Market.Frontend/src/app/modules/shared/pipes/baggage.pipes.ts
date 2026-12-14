import { Pipe, PipeTransform } from '@angular/core';
import {
  LostBaggageStatus,
  lostBaggageStatusLabelKey,
  lostBaggageStatusTone,
  LostBaggageStatusTone
} from '../../../api-services/lost-baggage/lost-baggage-api.model';
import { BaggageType, baggageTypeLabelKey } from '../../../api-services/found-baggage/found-baggage-api.model';

/**
 * Status of a lost baggage report → translation key (#30). Chained with translate:
 *
 *   {{ r.status | baggageStatus | translate }}   → "U potrazi" / "Searching"
 *
 * Why a key and not the translated text? The pipe stays pure (same status → same key), and the translate pipe
 * already updates the text when the user switches the language. A pipe that translated by itself would have to be
 * impure (like MoneyPipe), because the language is global state.
 */
@Pipe({
  name: 'baggageStatus',
  standalone: false
})
export class BaggageStatusPipe implements PipeTransform {
  transform(status: LostBaggageStatus | null | undefined): string {
    return status ? lostBaggageStatusLabelKey(status) : '';
  }
}

/**
 * Status → colour group of the chip (new / progress / done / lost), used with the status-chip SCSS mixin:
 *
 *   <span class="status-chip" [attr.data-tone]="r.status | baggageStatusTone">…</span>
 */
@Pipe({
  name: 'baggageStatusTone',
  standalone: false
})
export class BaggageStatusTonePipe implements PipeTransform {
  transform(status: LostBaggageStatus | null | undefined): LostBaggageStatusTone | null {
    return status ? lostBaggageStatusTone(status) : null;
  }
}

/**
 * Baggage type → translation key:  {{ b.baggageType | baggageType | translate }} → "Kofer"
 */
@Pipe({
  name: 'baggageType',
  standalone: false
})
export class BaggageTypePipe implements PipeTransform {
  transform(type: BaggageType | null | undefined): string {
    return type ? baggageTypeLabelKey(type) : '';
  }
}
