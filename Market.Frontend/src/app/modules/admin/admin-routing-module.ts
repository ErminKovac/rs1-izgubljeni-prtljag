import { inject, NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { AdminLayoutComponent } from './admin-layout/admin-layout.component';
import {MyProfileComponent} from '../account/my-profile/my-profile.component';
import {AdminSettingsComponent} from './admin-settings/admin-settings.component';
import {ExchangeRatesComponent} from './finance/exchange-rates/exchange-rates.component';
import {CountriesComponent} from './locations/countries/countries.component';
import {CitiesComponent} from './locations/cities/cities.component';
import {AirportsComponent} from './locations/airports/airports.component';
import {AirlinesComponent} from './airlines/airlines.component';
import {FlightsComponent} from './flights/flights.component';
import {FoundBaggageComponent} from './found-baggage/found-baggage.component';
import {MatchSuggestionsComponent} from './match-suggestions/match-suggestions.component';
import {UsersComponent} from './users/users.component';
import {myAuthData, myAuthGuard} from '../../core/guards/my-auth-guard';
import {CurrentUserService} from '../../core/services/auth/current-user.service';

/**
 * Pages only for the admin (issue #26). The whole /admin panel is open to admin and employee
 * (app-routing-module.ts); these routes narrow it down. An employee who types such an address
 * is sent to their first page by the guard.
 */
const adminOnly = {
  canActivate: [myAuthGuard],
  data: myAuthData({ roles: 'admin' }),
};

const routes: Routes = [
  {
    path: '',
    component: AdminLayoutComponent,
    children: [
      // ŠIFARNICI
      {
        path: 'countries',
        ...adminOnly,
        component: CountriesComponent,
      },
      {
        path: 'cities',
        ...adminOnly,
        component: CitiesComponent,
      },
      {
        path: 'airports',
        ...adminOnly,
        component: AirportsComponent,
      },
      {
        path: 'airlines',
        ...adminOnly,
        component: AirlinesComponent,
      },

      // LETOVI (employee: read only, buttons are hidden with *appHasRole)
      {
        path: 'flights',
        component: FlightsComponent,
      },
      // PRONAĐENI PRTLJAG (backend: službenik ili admin)
      {
        path: 'found-baggage',
        component: FoundBaggageComponent,
      },
      // PRIJEDLOZI POKLAPANJA (#9, backend: službenik ili admin)
      {
        path: 'match-suggestions',
        component: MatchSuggestionsComponent,
      },

      // KORISNICI I ULOGE (#5)
      {
        path: 'users',
        ...adminOnly,
        component: UsersComponent,
      },

      // FINANCE
      {
        path: 'exchange-rates',
        ...adminOnly,
        component: ExchangeRatesComponent,
      },

      // POSTAVKE APLIKACIJE (prazna stranica – ovdje idu postavke vaše aplikacije)
      {
        path: 'settings',
        ...adminOnly,
        component: AdminSettingsComponent,
      },

      // MOJ PROFIL (ista stranica kao /client/profile, deklarisana u AccountModule)
      {
        path: 'profile',
        component: MyProfileComponent,
      },

      // default page depends on the role: admin → settings, employee → found baggage
      {
        path: '',
        redirectTo: () => inject(CurrentUserService).getPanelHomeRoute(),
        pathMatch: 'full',
      },
    ],
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class AdminRoutingModule {}
