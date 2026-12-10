import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ClientLayoutComponent } from './client-layout/client-layout.component';
import { ClientHomeComponent } from './client-home/client-home.component';
import { MyProfileComponent } from '../account/my-profile/my-profile.component';
import { ReportLostBaggageComponent } from './report-lost-baggage/report-lost-baggage.component';
import { MyLostBaggageComponent } from './my-lost-baggage/my-lost-baggage.component';
import { LostBaggageDetailsComponent } from './lost-baggage-details/lost-baggage-details.component';

// Rute ispod /client (guard u app-routing-module.ts: bilo koji prijavljeni korisnik)
const routes: Routes = [
  {
    path: '',
    component: ClientLayoutComponent,
    children: [
      // default → /client
      { path: '', component: ClientHomeComponent, pathMatch: 'full' },
      // ista stranica kao /admin/profile (deklarisana u AccountModule)
      { path: 'profile', component: MyProfileComponent },
      // passenger reports lost baggage (#6)
      { path: 'lost-baggage/new', component: ReportLostBaggageComponent },
      // my reports and their details (#7); 'new' is above, so it is not read as an :id
      { path: 'lost-baggage', component: MyLostBaggageComponent },
      { path: 'lost-baggage/:id', component: LostBaggageDetailsComponent },
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class ClientRoutingModule { }
