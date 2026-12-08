import { NgModule } from '@angular/core';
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
import {UsersComponent} from './users/users.component';

const routes: Routes = [
  {
    path: '',
    component: AdminLayoutComponent,
    children: [
      // ŠIFARNICI
      {
        path: 'countries',
        component: CountriesComponent,
      },
      {
        path: 'cities',
        component: CitiesComponent,
      },
      {
        path: 'airports',
        component: AirportsComponent,
      },
      {
        path: 'airlines',
        component: AirlinesComponent,
      },

      // LETOVI
      {
        path: 'flights',
        component: FlightsComponent,
      },
      // PRONAĐENI PRTLJAG (backend: službenik ili admin; ekran je za sada u admin dijelu, vidi #5)
      {
        path: 'found-baggage',
        component: FoundBaggageComponent,
      },

      // KORISNICI I ULOGE (#5)
      {
        path: 'users',
        component: UsersComponent,
      },

      // FINANCE
      {
        path: 'exchange-rates',
        component: ExchangeRatesComponent,
      },

      // POSTAVKE APLIKACIJE (prazna stranica – ovdje idu postavke vaše aplikacije)
      {
        path: 'settings',
        component: AdminSettingsComponent,
      },

      // MOJ PROFIL (ista stranica kao /client/profile, deklarisana u AccountModule)
      {
        path: 'profile',
        component: MyProfileComponent,
      },

      // default admin route → /admin/settings
      {
        path: '',
        redirectTo: 'settings',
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
