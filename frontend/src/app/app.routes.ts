import { Routes } from '@angular/router';
import { FreeRoomsPage } from './features/free-rooms/free-rooms-page';
import { RoomSchedulePage } from './features/room-schedule/room-schedule-page';
import { RoomsPage } from './features/rooms/rooms-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'rooms' },
  { path: 'rooms', component: RoomsPage, title: 'Rooms · Room Booking' },
  { path: 'rooms/:id', component: RoomSchedulePage, title: 'Schedule · Room Booking' },
  { path: 'free-rooms', component: FreeRoomsPage, title: 'Find a free room · Room Booking' },
  { path: '**', redirectTo: 'rooms' },
];
