import {NgModule} from '@angular/core';

import {ClientRoutingModule} from './client-routing-module';
import {SharedModule} from '../shared/shared-module';
import {ClientLayoutComponent} from './client-layout/client-layout.component';
import {ClientHomeComponent} from './client-home/client-home.component';
import {AccountModule} from '../account/account-module';
import {ReportLostBaggageComponent} from './report-lost-baggage/report-lost-baggage.component';
import {MyLostBaggageComponent} from './my-lost-baggage/my-lost-baggage.component';
import {LostBaggageDetailsComponent} from './lost-baggage-details/lost-baggage-details.component';


@NgModule({
  declarations: [
    ClientLayoutComponent,
    ClientHomeComponent,
    ReportLostBaggageComponent,
    MyLostBaggageComponent,
    LostBaggageDetailsComponent
  ],
  imports: [
    SharedModule,
    ClientRoutingModule,
    // "Moj profil" (/client/profile) – ista stranica kao /admin/profile
    AccountModule
  ]
})
export class ClientModule { }
