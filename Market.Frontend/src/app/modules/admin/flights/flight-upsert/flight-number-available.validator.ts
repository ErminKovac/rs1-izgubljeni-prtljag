import { AbstractControl, AsyncValidatorFn, ValidationErrors } from '@angular/forms';
import { catchError, map, Observable, of, switchMap, timer } from 'rxjs';
import { FlightsApiService } from '../../../../api-services/flights/flights-api.service';

/** koliko ms se čeka da korisnik prestane kucati prije poziva servera */
export const FLIGHT_NUMBER_CHECK_DEBOUNCE_MS = 400;

/**
 * Issue #27: ASINHRONI validator polja "Broj leta".
 * Pita server (GET /Flights/check-number) da li isti broj leta tog dana već postoji.
 *
 * Kako radi (od osnova):
 *  - Angular ga pokreće tek kad SINHRONI validatori polja prođu (required, format), pa se server
 *    ne pita za "TK" ili "T-10".
 *  - Dok čeka odgovor, polje je u stanju PENDING (form.pending === true) → dugme Sačuvaj je onemogućeno.
 *  - Kad korisnik otkuca novi znak, Angular ODJAVI (unsubscribe) prethodni Observable. Zato timer(400)
 *    radi kao debounce: ako korisnik kuca brzo, timer se prekine prije nego što se server pozove.
 *  - Rezultat: null = ispravno, { flightNumberTaken: {...} } = greška (prikazuje je mat-error).
 *
 * Datum nije dio ovog polja, pa ga validator dobija kroz funkciju (getDepartureUtc). Kad se datum ili
 * vrijeme polaska promijeni, forma ručno ponovo pokrene validaciju broja leta (vidi FlightUpsertComponent).
 *
 * Ista provjera postoji i na serveru (CreateFlightCommandValidator, MustAsync): ovo je samo brža
 * povratna informacija korisniku, server je i dalje "sudija".
 */
export function flightNumberAvailableValidator(
  api: FlightsApiService,
  normalize: (value: string) => string,
  getDepartureUtc: () => Date | null,
  excludeFlightId?: number
): AsyncValidatorFn {
  return (control: AbstractControl): Observable<ValidationErrors | null> => {
    const flightNumber = normalize(control.value ?? '');
    const departure = getDepartureUtc();

    // bez datuma/vremena polaska ne znamo koji dan provjeravamo
    if (!flightNumber || !departure) {
      return of(null);
    }

    return timer(FLIGHT_NUMBER_CHECK_DEBOUNCE_MS).pipe(
      switchMap(() =>
        api.checkNumber({
          flightNumber,
          departureTimeUtc: departure.toISOString(),
          excludeFlightId: excludeFlightId ?? null
        })
      ),
      map((result) => (result.isTaken ? { flightNumberTaken: { flightNumber: result.flightNumber } } : null)),
      // ako provjera ne uspije (npr. mreža), ne blokiramo formu: server će svejedno provjeriti pri spremanju
      catchError(() => of(null))
    );
  };
}
