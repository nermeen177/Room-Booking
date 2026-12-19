import { Routes } from '@angular/router';
import { RoomsPage } from './features/rooms/rooms-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'rooms' },
  { path: 'rooms', component: RoomsPage, title: 'Rooms · Room Booking' },
  { path: '**', redirectTo: 'rooms' },
];
