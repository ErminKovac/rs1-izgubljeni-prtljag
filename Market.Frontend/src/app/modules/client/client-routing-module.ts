import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ClientLayoutComponent } from './client-layout/client-layout.component';
import { ClientHomeComponent } from './client-home/client-home.component';
import { MyProfileComponent } from '../account/my-profile/my-profile.component';
import { ReportLostBaggageComponent } from './report-lost-baggage/report-lost-baggage.component';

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
      // passenger reports lost baggage (#6); the list "My reports" comes with #7
      { path: 'lost-baggage/new', component: ReportLostBaggageComponent },
    ]
  }
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class ClientRoutingModule { }
