import { Routes } from '@angular/router';
import { RoomSchedulePage } from './features/room-schedule/room-schedule-page';
import { RoomsPage } from './features/rooms/rooms-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'rooms' },
  { path: 'rooms', component: RoomsPage, title: 'Rooms · Room Booking' },
  { path: 'rooms/:id', component: RoomSchedulePage, title: 'Schedule · Room Booking' },
  { path: '**', redirectTo: 'rooms' },
];
